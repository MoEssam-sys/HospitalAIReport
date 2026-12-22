using System.Data;
using System.Globalization;
using HospitalAIReport.Models;
using Microsoft.Data.SqlClient;

namespace HospitalAIReport.Services;

public class ReportExecutionService
{
    private readonly string _connectionString;

    private readonly SQLValidationService _validationService;

    private readonly SchemaCatalogService _schemaCatalogService;

    private readonly DatabaseSchemaService _databaseSchemaService;

    private const int MaxRows = 1000;

    public ReportExecutionService(
        IConfiguration configuration,
        SQLValidationService validationService,
        SchemaCatalogService schemaCatalogService,
        DatabaseSchemaService databaseSchemaService)
    {
        _validationService = validationService;
        _schemaCatalogService = schemaCatalogService;
        _databaseSchemaService = databaseSchemaService;

        _connectionString =
            configuration.GetConnectionString("HospitalReportDB")
            ?? throw new InvalidOperationException(
                "Report connection string is missing.");

        var settings =
            new SqlConnectionStringBuilder(_connectionString);

        if (settings.IntegratedSecurity)
        {
            throw new InvalidOperationException(
                "Windows Authentication is not allowed for reports.");
        }

        if (!settings.UserID.Equals(
            "HospitalAIReader",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Invalid SQL User: {settings.UserID}");
        }

        if (!settings.InitialCatalog.Equals(
            "HospitalAI_Demo",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Invalid Database: {settings.InitialCatalog}");
        }
    }

    public async Task<ReportResult> ExecuteAsync(
        ReportDefinition report)
    {
        var approvedTables =
            await _schemaCatalogService.GetApprovedTableNamesAsync();
        var approvedColumns =
            await _schemaCatalogService.GetApprovedColumnRulesAsync();
        var approvedRelationships =
            await _schemaCatalogService.GetApprovedRelationshipRulesAsync();
        var databaseRelationships =
            await _databaseSchemaService.GetForeignKeyRulesAsync();
        var allKnownRelationships = approvedRelationships
            .Concat(databaseRelationships)
            .ToArray();
        report = _validationService.Validate(
            report,
            approvedTables,
            allKnownRelationships,
            approvedColumns);

        if (report.Status != "report")
        {
            throw new InvalidOperationException(
                "Report is not ready for execution.");
        }

        var result = new ReportResult
        {
            Title = report.Title,
            Columns = report.Columns
        };

        await using var connection =
            new SqlConnection(_connectionString);

        await connection.OpenAsync();

        await using var command =
            new SqlCommand(report.Sql, connection);

        command.CommandType = CommandType.Text;
        command.CommandTimeout = 15;

        foreach (var parameter in report.Parameters)
        {
            command.Parameters.Add(
                CreateSqlParameter(parameter)
            );
        }

        await using var reader =
            await command.ExecuteReaderAsync();

        // Validate returned columns.
        if (reader.FieldCount != report.Columns.Count)
        {
            throw new InvalidOperationException(
                "Unexpected report column count.");
        }

        for (int i = 0; i < reader.FieldCount; i++)
        {
            if (!reader.GetName(i).Equals(
                report.Columns[i].Name,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Report columns do not match SQL results.");
            }
        }

        // Read report rows.
        while (await reader.ReadAsync())
        {
            if (result.Rows.Count >= MaxRows)
            {
                result.IsTruncated = true;

                command.Cancel();

                break;
            }

            var row = new ReportRow();

            for (int i = 0; i < reader.FieldCount; i++)
            {
                row.Values.Add(
                    reader.IsDBNull(i)
                        ? null
                        : reader.GetValue(i)
                );
            }

            result.Rows.Add(row);
        }

        return result;
    }

    private static SqlParameter CreateSqlParameter(
        ReportParameter parameter)
    {
        var value = parameter.Value;

        var culture = CultureInfo.InvariantCulture;

        if (value.Length > 4000)
        {
            throw new InvalidOperationException(
                "Parameter value is too long.");
        }

        return parameter.SqlType.ToLowerInvariant() switch
        {
            "nvarchar" => new SqlParameter(
                parameter.Name,
                SqlDbType.NVarChar,
                4000)
            {
                Value = value
            },

            "varchar" => new SqlParameter(
                parameter.Name,
                SqlDbType.VarChar,
                4000)
            {
                Value = value
            },

            "int" => new SqlParameter(
                parameter.Name,
                SqlDbType.Int)
            {
                Value = int.Parse(value, culture)
            },

            "bigint" => new SqlParameter(
                parameter.Name,
                SqlDbType.BigInt)
            {
                Value = long.Parse(value, culture)
            },

            "decimal" => new SqlParameter(
                parameter.Name,
                SqlDbType.Decimal)
            {
                Value = decimal.Parse(
                    value,
                    NumberStyles.AllowLeadingSign |
                    NumberStyles.AllowDecimalPoint,
                    culture)
            },

            "date" => new SqlParameter(
                parameter.Name,
                SqlDbType.Date)
            {
                Value = DateTime.ParseExact(
                    value,
                    "yyyy-MM-dd",
                    culture)
            },

            "datetime2" => new SqlParameter(
                parameter.Name,
                SqlDbType.DateTime2)
            {
                Value = DateTime.Parse(value, culture)
            },

            "bit" => new SqlParameter(
                parameter.Name,
                SqlDbType.Bit)
            {
                Value = value.ToLowerInvariant() switch
                {
                    "1" or "true" => true,
                    "0" or "false" => false,

                    _ => throw new InvalidOperationException(
                        "Invalid bit parameter.")
                }
            },

            _ => throw new InvalidOperationException(
                $"Unsupported parameter type: {parameter.SqlType}")
        };
    }
}
