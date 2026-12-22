using Microsoft.Data.SqlClient;
using System.Text;

namespace HospitalAIReport.Services;

public class DatabaseSchemaService
{
    private readonly string _connectionString;

    public DatabaseSchemaService(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("HospitalDB")
            ?? throw new InvalidOperationException(
                "Connection string is missing.");
    }

    public async Task<string> GetSchemaAsync()
    {
        var schema = new StringBuilder();

        await using var connection =
            new SqlConnection(_connectionString);

        await connection.OpenAsync();

        var sql = """
            SELECT
                s.name + '.' + t.name AS TableName,
                c.name AS ColumnName,
                TYPE_NAME(c.user_type_id) AS DataType,
                c.is_nullable AS IsNullable,
                CAST(
                    CASE WHEN EXISTS (
                        SELECT 1
                        FROM sys.indexes i
                        INNER JOIN sys.index_columns ic
                            ON i.object_id = ic.object_id
                            AND i.index_id = ic.index_id
                        WHERE i.object_id = t.object_id
                          AND ic.column_id = c.column_id
                          AND i.is_primary_key = 1
                          AND ic.key_ordinal > 0
                    )
                    THEN 1 ELSE 0 END
                AS bit) AS IsPrimaryKey
            FROM sys.tables t
            INNER JOIN sys.schemas s
                ON t.schema_id = s.schema_id
            INNER JOIN sys.columns c
                ON t.object_id = c.object_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name, c.column_id;


             SELECT
                fk.object_id AS ForeignKeyId,
                fk.name AS ForeignKeyName,

                OBJECT_SCHEMA_NAME(fkc.parent_object_id)
                + '.' +
                OBJECT_NAME(fkc.parent_object_id)
                    AS ParentTable,

                COL_NAME(
                    fkc.parent_object_id,
                    fkc.parent_column_id
                ) AS ParentColumn,

                OBJECT_SCHEMA_NAME(fkc.referenced_object_id)
                + '.' +
                OBJECT_NAME(fkc.referenced_object_id)
                    AS ReferencedTable,

                COL_NAME(
                    fkc.referenced_object_id,
                    fkc.referenced_column_id
                ) AS ReferencedColumn

            FROM sys.foreign_keys fk

            INNER JOIN sys.foreign_key_columns fkc
                ON fk.object_id = fkc.constraint_object_id

            ORDER BY
                fk.object_id,
                fkc.constraint_column_id;
            """;

        await using var command =
            new SqlCommand(sql, connection);

        await using var reader =
            await command.ExecuteReaderAsync();

        string currentTable = string.Empty;

        while (await reader.ReadAsync())
        {
            string tableName = reader.GetString(0);
            string columnName = reader.GetString(1);
            string dataType = reader.GetString(2);
            bool isNullable = reader.GetBoolean(3);
            bool isPrimaryKey = reader.GetBoolean(4);

            if (currentTable != tableName)
            {
                schema.AppendLine();
                schema.AppendLine($"Table: {tableName}");

                currentTable = tableName;
            }

            schema.AppendLine(
                $"- {columnName} ({dataType}) " +
                $"{(isPrimaryKey ? "[PK]" : "")} " +
                $"{(isNullable ? "NULL" : "NOT NULL")}"
            );
        }

        schema.AppendLine();
        schema.AppendLine("Relationships:");

        if (await reader.NextResultAsync())
        {
            int? currentForeignKeyId = null;

            while (await reader.ReadAsync())
            {
                int foreignKeyId = reader.GetInt32(0);

                string foreignKeyName = reader.GetString(1);

                string parentTable = reader.GetString(2);
                string parentColumn = reader.GetString(3);

                string referencedTable = reader.GetString(4);
                string referencedColumn = reader.GetString(5);

                string condition =
                    $"{parentTable}.{parentColumn} = " +
                    $"{referencedTable}.{referencedColumn}";

                if (currentForeignKeyId != foreignKeyId)
                {
                    schema.AppendLine();
                    schema.AppendLine($"FK: {foreignKeyName}");
                    schema.AppendLine($"  {condition}");

                    currentForeignKeyId = foreignKeyId;
                }
                else
                {
                    schema.AppendLine($"  AND {condition}");
                }
            }
        }

        return schema.ToString();
    }

    public async Task<IReadOnlyList<ApprovedRelationshipRule>>
        GetForeignKeyRulesAsync(CancellationToken cancellationToken = default)
    {
        var rules = new Dictionary<int, (
            string FromTable,
            string ToTable,
            List<(string FromColumn, string ToColumn)> Conditions)>();

        const string sql = """
            SELECT
                fk.object_id,
                OBJECT_SCHEMA_NAME(fk.parent_object_id) + '.' +
                    OBJECT_NAME(fk.parent_object_id) AS FromTable,
                OBJECT_SCHEMA_NAME(fk.referenced_object_id) + '.' +
                    OBJECT_NAME(fk.referenced_object_id) AS ToTable,
                COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS FromColumn,
                COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS ToColumn
            FROM sys.foreign_keys AS fk
            INNER JOIN sys.foreign_key_columns AS fkc
                ON fk.object_id = fkc.constraint_object_id
            ORDER BY fk.object_id, fkc.constraint_column_id;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetInt32(0);
            if (!rules.TryGetValue(id, out var rule))
            {
                rule = (
                    reader.GetString(1),
                    reader.GetString(2),
                    []);
                rules.Add(id, rule);
            }

            rule.Conditions.Add((reader.GetString(3), reader.GetString(4)));
        }

        return rules.Values
            .Select(rule => new ApprovedRelationshipRule(
                rule.FromTable,
                rule.ToTable,
                rule.Conditions))
            .ToArray();
    }
}
