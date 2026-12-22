using HospitalAIReport.Data;
using HospitalAIReport.Data.Entities.Core;
using HospitalAIReport.Data.Entities.Knowledge;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HospitalAIReport.Services;

public sealed record ApprovedRelationshipRule(
    string FromTable,
    string ToTable,
    IReadOnlyList<(string FromColumn, string ToColumn)> Conditions);

public sealed record ApprovedColumnRule(
    string TableName,
    string ColumnName,
    string? DisplayNameAr,
    string? Description,
    bool AllowSelect,
    bool AllowFilter,
    bool AllowAggregate,
    bool AllowJoin);

public sealed class SchemaCatalogService(
    IDbContextFactory<HospitalAIReportDbContext> dbContextFactory,
    IConfiguration configuration)
{
    public async Task<(int Tables, int Columns, int Keys)> ImportAsync(
        CancellationToken cancellationToken = default)
    {
        var connectionString =
            configuration.GetConnectionString("HospitalDB")
            ?? throw new InvalidOperationException(
                "اتصال HospitalDB غير موجود في الإعدادات.");

        var sourceInfo = new SqlConnectionStringBuilder(connectionString);
        var metadata = await ReadMetadataAsync(connectionString, cancellationToken);

        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var source = await db.DataSources.SingleOrDefaultAsync(
            item => item.Code == "HIS_DEFAULT"
                    || (item.ServerName == sourceInfo.DataSource
                        && item.DatabaseName == sourceInfo.InitialCatalog),
            cancellationToken);

        if (source is null)
        {
            source = new DataSource
            {
                Code = "HIS_DEFAULT",
                Name = "مصدر HIS الحالي",
                ProviderType = "SqlServer",
                ServerName = sourceInfo.DataSource,
                DatabaseName = sourceInfo.InitialCatalog,
                AuthenticationType = sourceInfo.IntegratedSecurity
                    ? "Windows"
                    : "SqlLogin",
                IsDefault = true,
                Description = "Imported schema for the local demo database."
            };
            db.DataSources.Add(source);
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            source.Code = "HIS_DEFAULT";
            source.Name = "مصدر HIS الحالي";
            source.ServerName = sourceInfo.DataSource;
            source.DatabaseName = sourceInfo.InitialCatalog;
            source.ProviderType = "SqlServer";
            source.AuthenticationType = sourceInfo.IntegratedSecurity ? "Windows" : "SqlLogin";
        }

        var existingTables = await db.DatabaseTables
            .Include(table => table.Columns)
            .Include(table => table.Keys)
                .ThenInclude(key => key.Columns)
                    .ThenInclude(column => column.Column)
            .Where(table => table.DataSourceId == source.DataSourceId)
            .ToListAsync(cancellationToken);

        var seenAt = DateTime.UtcNow;
        var importedTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var importedColumns = 0;

        foreach (var tableInfo in metadata)
        {
            var key = $"{tableInfo.SchemaName}.{tableInfo.TableName}";
            importedTables.Add(key);

            var table = existingTables.SingleOrDefault(item =>
                item.SchemaName == tableInfo.SchemaName
                && item.TableName == tableInfo.TableName);

            if (table is null)
            {
                table = new DatabaseTable
                {
                    DataSourceId = source.DataSourceId,
                    SchemaName = tableInfo.SchemaName,
                    TableName = tableInfo.TableName,
                    ObjectType = "Table",
                    IsAllowedForAI = false,
                    ApprovalStatus = "Pending"
                };
                db.DatabaseTables.Add(table);
                existingTables.Add(table);
                await db.SaveChangesAsync(cancellationToken);
            }

            table.IsPresent = true;
            table.LastSeenAt = seenAt;

            var currentColumnNames = new HashSet<string>(
                tableInfo.Columns.Select(column => column.ColumnName),
                StringComparer.OrdinalIgnoreCase);

            foreach (var columnInfo in tableInfo.Columns)
            {
                importedColumns++;
                var column = table.Columns.SingleOrDefault(item =>
                    item.ColumnName == columnInfo.ColumnName);

                if (column is null)
                {
                    table.Columns.Add(new DatabaseColumn
                    {
                        ColumnName = columnInfo.ColumnName,
                        DataType = columnInfo.DataType,
                        MaxLength = columnInfo.MaxLength,
                        Precision = columnInfo.Precision,
                        Scale = columnInfo.Scale,
                        IsNullable = columnInfo.IsNullable,
                        IsIdentity = columnInfo.IsIdentity,
                        IsComputed = columnInfo.IsComputed,
                        OrdinalPosition = columnInfo.OrdinalPosition,
                        AllowSelect = false,
                        AllowFilter = false,
                        AllowAggregate = false,
                        AllowJoin = false,
                        ApprovalStatus = "Pending",
                        LastSeenAt = seenAt
                    });
                    continue;
                }

                column.DataType = columnInfo.DataType;
                column.MaxLength = columnInfo.MaxLength;
                column.Precision = columnInfo.Precision;
                column.Scale = columnInfo.Scale;
                column.IsNullable = columnInfo.IsNullable;
                column.IsIdentity = columnInfo.IsIdentity;
                column.IsComputed = columnInfo.IsComputed;
                column.OrdinalPosition = columnInfo.OrdinalPosition;
                column.IsPresent = true;
                column.LastSeenAt = seenAt;
            }

            foreach (var column in table.Columns.Where(column =>
                         !currentColumnNames.Contains(column.ColumnName)))
            {
                column.IsPresent = false;
            }
        }

        foreach (var table in existingTables.Where(table =>
                     !importedTables.Contains($"{table.SchemaName}.{table.TableName}")))
        {
            table.IsPresent = false;
            foreach (var key in table.Keys)
            {
                key.IsPresent = false;
            }
        }

        // Persist newly discovered tables and columns first so each key column
        // can reference its generated product-catalog ColumnId.
        await db.SaveChangesAsync(cancellationToken);

        var importedKeys = 0;
        foreach (var tableInfo in metadata)
        {
            var table = existingTables.Single(item =>
                item.SchemaName == tableInfo.SchemaName
                && item.TableName == tableInfo.TableName);
            var importedKeyNames = new HashSet<string>(
                tableInfo.Keys.Select(key => key.KeyName),
                StringComparer.OrdinalIgnoreCase);

            foreach (var keyInfo in tableInfo.Keys)
            {
                importedKeys++;
                var databaseKey = table.Keys.SingleOrDefault(item =>
                    item.KeyName.Equals(keyInfo.KeyName, StringComparison.OrdinalIgnoreCase));

                if (databaseKey is null)
                {
                    databaseKey = new DatabaseKey
                    {
                        TableId = table.TableId,
                        KeyName = keyInfo.KeyName,
                        KeyType = keyInfo.KeyType,
                        Columns = []
                    };
                    table.Keys.Add(databaseKey);
                }

                databaseKey.KeyType = keyInfo.KeyType;
                databaseKey.IsPresent = true;
                databaseKey.LastSeenAt = seenAt;

                var existingColumnNames = databaseKey.Columns
                    .OrderBy(item => item.OrdinalPosition)
                    .Select(item => item.Column.ColumnName)
                    .ToArray();
                var importedColumnNames = keyInfo.Columns
                    .OrderBy(item => item.OrdinalPosition)
                    .Select(item => item.ColumnName)
                    .ToArray();

                if (!existingColumnNames.SequenceEqual(
                        importedColumnNames,
                        StringComparer.OrdinalIgnoreCase))
                {
                    db.DatabaseKeyColumns.RemoveRange(databaseKey.Columns);
                    databaseKey.Columns.Clear();

                    foreach (var keyColumnInfo in keyInfo.Columns
                                 .OrderBy(item => item.OrdinalPosition))
                    {
                        var column = table.Columns.Single(item =>
                            item.ColumnName.Equals(
                                keyColumnInfo.ColumnName,
                                StringComparison.OrdinalIgnoreCase));
                        databaseKey.Columns.Add(new DatabaseKeyColumn
                        {
                            Column = column,
                            OrdinalPosition = keyColumnInfo.OrdinalPosition
                        });
                    }
                }
            }

            foreach (var key in table.Keys.Where(key =>
                         !importedKeyNames.Contains(key.KeyName)))
            {
                key.IsPresent = false;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return (metadata.Count, importedColumns, importedKeys);
    }

    public async Task<List<DatabaseTable>> GetTablesAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await db.DatabaseTables
            .AsNoTracking()
            .Include(table => table.Columns)
            .Include(table => table.Keys.Where(key => key.IsPresent))
                .ThenInclude(key => key.Columns)
                    .ThenInclude(column => column.Column)
            .OrderBy(table => table.SchemaName)
            .ThenBy(table => table.TableName)
            .ToListAsync(cancellationToken);
    }

    public async Task<string> GetPromptSchemaAsync(
        string liveSchema,
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var importedTables = await db.DatabaseTables
            .AsNoTracking()
            .Include(table => table.Columns)
            .Where(table => table.IsPresent)
            .OrderBy(table => table.SchemaName)
            .ThenBy(table => table.TableName)
            .ToListAsync(cancellationToken);

        if (importedTables.Count == 0)
        {
            return liveSchema;
        }

        var allowedNames = importedTables
            .Where(table => table.IsAllowedForAI
                            && table.ApprovalStatus == "Approved")
            .Select(table => $"{table.SchemaName}.{table.TableName}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (allowedNames.Count == 0)
        {
            return "No database tables have been approved for AI reporting.";
        }

        var approvedColumnsByTable = importedTables
            .Where(table => allowedNames.Contains(
                $"{table.SchemaName}.{table.TableName}"))
            .ToDictionary(
                table => $"{table.SchemaName}.{table.TableName}",
                table => table.Columns
                    .Where(IsUsableApprovedColumn)
                    .ToArray(),
                StringComparer.OrdinalIgnoreCase);

        var allowedJoinColumns = importedTables
            .Where(table => allowedNames.Contains(
                $"{table.SchemaName}.{table.TableName}"))
            .SelectMany(table => table.Columns
                .Where(column => IsUsableApprovedColumn(column) && column.AllowJoin)
                .Select(column => QualifiedColumnName(
                    $"{table.SchemaName}.{table.TableName}",
                    column.ColumnName)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var schemaParts = liveSchema.Split(
            "Relationships:",
            2,
            StringSplitOptions.None);
        var output = new System.Text.StringBuilder();

        foreach (var block in schemaParts[0]
                     .Split("Table:", StringSplitOptions.RemoveEmptyEntries))
        {
            var lines = block.Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length == 0)
            {
                continue;
            }

            var tableName = lines[0].Trim();
            if (allowedNames.Contains(tableName))
            {
                output.AppendLine($"Table: {tableName}");
                if (!approvedColumnsByTable.TryGetValue(tableName, out var columns))
                {
                    continue;
                }

                foreach (var line in lines.Skip(1))
                {
                    var column = columns.FirstOrDefault(item =>
                        line.StartsWith(
                            $"- {item.ColumnName} (",
                            StringComparison.OrdinalIgnoreCase));
                    if (column is null)
                    {
                        continue;
                    }

                    output.AppendLine(line);
                    if (!string.IsNullOrWhiteSpace(column.DisplayNameAr))
                    {
                        output.AppendLine($"  Arabic business name: {column.DisplayNameAr}");
                    }
                    if (!string.IsNullOrWhiteSpace(column.DisplayNameEn))
                    {
                        output.AppendLine($"  English business name: {column.DisplayNameEn}");
                    }
                    if (!string.IsNullOrWhiteSpace(column.Description))
                    {
                        output.AppendLine($"  Meaning: {column.Description}");
                    }

                    var uses = new List<string>();
                    if (column.AllowSelect) uses.Add("SELECT");
                    if (column.AllowFilter) uses.Add("FILTER");
                    if (column.AllowAggregate) uses.Add("AGGREGATE");
                    if (column.AllowJoin) uses.Add("JOIN");
                    output.AppendLine($"  Allowed uses: {string.Join(", ", uses)}");
                }
            }
        }

        output.AppendLine();
        output.AppendLine("Relationships:");
        if (schemaParts.Length > 1)
        {
            AppendApprovedRelationships(
                output,
                schemaParts[1],
                allowedNames,
                allowedJoinColumns);
        }

        var manualRelationships =
            await GetApprovedRelationshipsAsync(allowedNames, cancellationToken);
        foreach (var relationship in manualRelationships)
        {
            if (relationship.Columns.Count == 0
                || relationship.Columns.Any(column =>
                    !IsUsableApprovedColumn(column.FromColumn)
                    || !column.FromColumn.AllowJoin
                    || !IsUsableApprovedColumn(column.ToColumn)
                    || !column.ToColumn.AllowJoin))
            {
                continue;
            }

            output.AppendLine();
            output.AppendLine(
                $"Manual relationship: {relationship.RelationshipName}");
            foreach (var column in relationship.Columns
                         .OrderBy(column => column.OrdinalPosition))
            {
                output.AppendLine(
                    $"  {relationship.FromTable.SchemaName}.{relationship.FromTable.TableName}.{column.FromColumn.ColumnName} = " +
                    $"{relationship.ToTable.SchemaName}.{relationship.ToTable.TableName}.{column.ToColumn.ColumnName}");
            }
        }

        return output.ToString();
    }

    public async Task<IReadOnlyList<ApprovedColumnRule>?>
        GetApprovedColumnRulesAsync(
            CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var tables = await db.DatabaseTables
            .AsNoTracking()
            .Include(table => table.Columns)
            .Where(table => table.IsPresent)
            .ToListAsync(cancellationToken);

        if (tables.Count == 0)
        {
            return null;
        }

        return tables
            .Where(table => table.IsAllowedForAI && table.ApprovalStatus == "Approved")
            .SelectMany(table => table.Columns
                .Where(IsUsableApprovedColumn)
                .Select(column => new ApprovedColumnRule(
                    $"{table.SchemaName}.{table.TableName}",
                    column.ColumnName,
                    column.DisplayNameAr,
                    column.Description,
                    column.AllowSelect,
                    column.AllowFilter,
                    column.AllowAggregate,
                    column.AllowJoin)))
            .ToArray();
    }

    public async Task UpdateColumnSettingsAsync(
        int columnId,
        string? displayNameAr,
        string? displayNameEn,
        string? description,
        bool allowSelect,
        bool allowFilter,
        bool allowAggregate,
        bool allowJoin,
        CancellationToken cancellationToken = default)
    {
        if (displayNameAr?.Length > 200 || displayNameEn?.Length > 200
            || description?.Length > 1000)
        {
            throw new InvalidOperationException(
                "تجاوز اسم العمود أو وصفه الحد المسموح.");
        }

        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var column = await db.DatabaseColumns.SingleAsync(
            item => item.ColumnId == columnId,
            cancellationToken);

        column.DisplayNameAr = TrimToNull(displayNameAr);
        column.DisplayNameEn = TrimToNull(displayNameEn);
        column.Description = TrimToNull(description);
        column.AllowSelect = allowSelect;
        column.AllowFilter = allowFilter;
        column.AllowAggregate = allowAggregate;
        column.AllowJoin = allowJoin;
        // Any configuration edit returns the column to draft status. It must
        // be explicitly approved again after the new settings are reviewed.
        column.ApprovalStatus = "Pending";

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetColumnApprovalAsync(
        int columnId,
        bool isApproved,
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var column = await db.DatabaseColumns
            .Include(item => item.Table)
            .SingleAsync(item => item.ColumnId == columnId, cancellationToken);

        if (!isApproved)
        {
            column.ApprovalStatus = "Pending";
            await db.SaveChangesAsync(cancellationToken);
            return;
        }

        if (!column.IsPresent || !column.IsActive)
        {
            throw new InvalidOperationException(
                "لا يمكن اعتماد عمود غير موجود حاليًا في قاعدة بيانات المستشفى.");
        }

        if (!column.Table.IsPresent
            || !column.Table.IsAllowedForAI
            || column.Table.ApprovalStatus != "Approved")
        {
            throw new InvalidOperationException(
                "اعتمد الجدول أولًا من صفحة مخطط قاعدة البيانات.");
        }

        if (!column.AllowSelect && !column.AllowFilter
            && !column.AllowAggregate && !column.AllowJoin)
        {
            throw new InvalidOperationException(
                "اختر استخدامًا واحدًا على الأقل قبل اعتماد العمود.");
        }

        column.ApprovalStatus = "Approved";
        await db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsUsableApprovedColumn(DatabaseColumn column) =>
        column.IsPresent
        && column.IsActive
        && column.ApprovalStatus == "Approved"
        && (column.AllowSelect
            || column.AllowFilter
            || column.AllowAggregate
            || column.AllowJoin);

    private static string QualifiedColumnName(string tableName, string columnName) =>
        $"{tableName}.{columnName}";

    private static string? TrimToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<IReadOnlySet<string>?> GetApprovedTableNamesAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var importedTables = await db.DatabaseTables
            .AsNoTracking()
            .Where(table => table.IsPresent)
            .ToListAsync(cancellationToken);

        if (importedTables.Count == 0)
        {
            return null;
        }

        return importedTables
            .Where(table => table.IsAllowedForAI
                            && table.ApprovalStatus == "Approved")
            .Select(table => $"{table.SchemaName}.{table.TableName}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public async Task<List<DatabaseRelationship>> GetApprovedRelationshipsAsync(
        IReadOnlySet<string> allowedTables,
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var relationships = await db.DatabaseRelationships
            .AsNoTracking()
            .Include(relationship => relationship.FromTable)
            .Include(relationship => relationship.ToTable)
            .Include(relationship => relationship.Columns)
                .ThenInclude(column => column.FromColumn)
            .Include(relationship => relationship.Columns)
                .ThenInclude(column => column.ToColumn)
            .Where(relationship => relationship.IsActive
                                   && relationship.ApprovalStatus == "Approved")
            .OrderBy(relationship => relationship.RelationshipName)
            .ToListAsync(cancellationToken);

        return relationships.Where(relationship =>
                allowedTables.Contains(
                    $"{relationship.FromTable.SchemaName}.{relationship.FromTable.TableName}")
                && allowedTables.Contains(
                    $"{relationship.ToTable.SchemaName}.{relationship.ToTable.TableName}"))
            .ToList();
    }

    public async Task<List<DatabaseRelationship>> GetRelationshipsAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await db.DatabaseRelationships
            .AsNoTracking()
            .Include(relationship => relationship.FromTable)
            .Include(relationship => relationship.ToTable)
            .Include(relationship => relationship.Columns)
                .ThenInclude(column => column.FromColumn)
            .Include(relationship => relationship.Columns)
                .ThenInclude(column => column.ToColumn)
            .OrderBy(relationship => relationship.RelationshipName)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApprovedRelationshipRule>>
        GetApprovedRelationshipRulesAsync(
            CancellationToken cancellationToken = default)
    {
        var allowedTables = await GetApprovedTableNamesAsync(cancellationToken);
        if (allowedTables is null || allowedTables.Count == 0)
        {
            return [];
        }

        var relationships =
            await GetApprovedRelationshipsAsync(allowedTables, cancellationToken);

        return relationships
            .Where(relationship => relationship.Columns.Count > 0
                && relationship.Columns.All(column =>
                    IsUsableApprovedColumn(column.FromColumn)
                    && column.FromColumn.AllowJoin
                    && IsUsableApprovedColumn(column.ToColumn)
                    && column.ToColumn.AllowJoin))
            .Select(relationship => new ApprovedRelationshipRule(
                $"{relationship.FromTable.SchemaName}.{relationship.FromTable.TableName}",
                $"{relationship.ToTable.SchemaName}.{relationship.ToTable.TableName}",
                relationship.Columns
                    .OrderBy(column => column.OrdinalPosition)
                    .Select(column =>
                        (column.FromColumn.ColumnName, column.ToColumn.ColumnName))
                    .ToArray()))
            .ToArray();
    }

    public async Task<int> CreateRelationshipAsync(
        string name,
        int fromTableId,
        int toTableId,
        string joinType,
        string? description,
        IReadOnlyList<(int FromColumnId, int ToColumnId)> conditions,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name) || conditions.Count == 0)
        {
            throw new InvalidOperationException(
                "اسم العلاقة وشروط الربط مطلوبة.");
        }

        if (joinType is not ("INNER" or "LEFT"))
        {
            throw new InvalidOperationException("نوع الربط غير مدعوم.");
        }

        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var fromTable = await db.DatabaseTables
            .SingleAsync(table => table.TableId == fromTableId, cancellationToken);
        var toTable = await db.DatabaseTables
            .SingleAsync(table => table.TableId == toTableId, cancellationToken);

        if (fromTable.DataSourceId != toTable.DataSourceId)
        {
            throw new InvalidOperationException(
                "يجب أن يكون الجدولان من نفس مصدر البيانات.");
        }

        var columnIds = conditions
            .SelectMany(pair => new[] { pair.FromColumnId, pair.ToColumnId })
            .Distinct()
            .ToArray();
        var columns = await db.DatabaseColumns
            .Where(column => columnIds.Contains(column.ColumnId))
            .ToDictionaryAsync(column => column.ColumnId, cancellationToken);

        if (columns.Count != columnIds.Length)
        {
            throw new InvalidOperationException(
                "بعض أعمدة الربط غير موجودة في المخطط المستورد.");
        }

        var relationship = new DatabaseRelationship
        {
            RelationshipName = name.Trim(),
            FromTableId = fromTableId,
            ToTableId = toTableId,
            RelationshipType = "ManyToOne",
            DefaultJoinType = joinType,
            SourceType = "Manual",
            Description = description?.Trim(),
            ApprovalStatus = "Approved",
            ValidationStatus = "Configured",
            LastValidatedAt = DateTime.UtcNow,
            Columns = []
        };

        for (var index = 0; index < conditions.Count; index++)
        {
            var pair = conditions[index];
            var fromColumn = columns[pair.FromColumnId];
            var toColumn = columns[pair.ToColumnId];

            if (fromColumn.TableId != fromTableId
                || toColumn.TableId != toTableId)
            {
                throw new InvalidOperationException(
                    "كل عمود لازم يكون تابعًا للجدول المحدد له.");
            }

            if (!fromColumn.DataType.Equals(
                    toColumn.DataType,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "نوع بيانات عمودي الربط غير متطابق.");
            }

            relationship.Columns.Add(new RelationshipColumn
            {
                FromColumnId = pair.FromColumnId,
                ToColumnId = pair.ToColumnId,
                OrdinalPosition = index + 1
            });
        }

        db.DatabaseRelationships.Add(relationship);
        await db.SaveChangesAsync(cancellationToken);
        return relationship.RelationshipId;
    }

    public async Task DeleteRelationshipAsync(
        int relationshipId,
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var relationship = await db.DatabaseRelationships
            .Include(item => item.Columns)
            .SingleOrDefaultAsync(
                item => item.RelationshipId == relationshipId,
                cancellationToken);

        if (relationship is null)
        {
            return;
        }

        db.RelationshipColumns.RemoveRange(relationship.Columns);
        db.DatabaseRelationships.Remove(relationship);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void AppendApprovedRelationships(
        System.Text.StringBuilder output,
        string relationshipText,
        IReadOnlySet<string> allowedNames,
        IReadOnlySet<string> allowedJoinColumns)
    {
        var currentGroup = new List<string>();

        void FlushGroup()
        {
            if (currentGroup.Count == 0)
            {
                return;
            }

            var conditionLines = currentGroup
                .Where(line => line.Contains('='))
                .ToList();

            if (conditionLines.Count > 0
                && conditionLines.All(line =>
                    RelationshipUsesApprovedTablesAndColumns(
                        line,
                        allowedNames,
                        allowedJoinColumns)))
            {
                foreach (var line in currentGroup)
                {
                    output.AppendLine(line);
                }
            }

            currentGroup.Clear();
        }

        foreach (var line in relationshipText.Split(
                     new[] { '\r', '\n' },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("FK:", StringComparison.OrdinalIgnoreCase))
            {
                FlushGroup();
            }

            currentGroup.Add(line);
        }

        FlushGroup();
    }

    private static bool RelationshipUsesApprovedTablesAndColumns(
        string condition,
        IReadOnlySet<string> allowedNames,
        IReadOnlySet<string> allowedJoinColumns)
    {
        var sides = condition.Split('=', 2);
        if (sides.Length != 2)
        {
            return false;
        }

        foreach (var side in sides)
        {
            var identifiers = side.Trim().Split('.');
            if (identifiers.Length < 3)
            {
                return false;
            }

            var tableName = $"{identifiers[^3]}.{identifiers[^2]}";
            var columnName = identifiers[^1];
            if (!allowedNames.Contains(tableName)
                || !allowedJoinColumns.Contains(
                    QualifiedColumnName(tableName, columnName)))
            {
                return false;
            }
        }

        return true;
    }

    public async Task SetTableApprovalAsync(
        int tableId,
        bool isAllowed,
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var table = await db.DatabaseTables.SingleAsync(
            item => item.TableId == tableId,
            cancellationToken);

        table.IsAllowedForAI = isAllowed;
        table.ApprovalStatus = isAllowed ? "Approved" : "Pending";
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<List<TableMetadata>> ReadMetadataAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
                s.name AS SchemaName,
                t.name AS TableName,
                c.name AS ColumnName,
                ty.name AS DataType,
                CASE
                    WHEN c.max_length = -1 THEN NULL
                    WHEN ty.name IN ('nchar', 'nvarchar') THEN c.max_length / 2
                    ELSE c.max_length
                END AS MaxLength,
                c.precision AS [Precision],
                c.scale AS [Scale],
                c.is_nullable AS IsNullable,
                c.is_identity AS IsIdentity,
                c.is_computed AS IsComputed,
                c.column_id AS OrdinalPosition
            FROM sys.tables AS t
            INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
            INNER JOIN sys.columns AS c ON c.object_id = t.object_id
            INNER JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id
            WHERE t.is_ms_shipped = 0
            ORDER BY s.name, t.name, c.column_id;

            SELECT
                s.name AS SchemaName,
                t.name AS TableName,
                i.name AS KeyName,
                CASE
                    WHEN i.is_primary_key = 1 THEN 'Primary'
                    WHEN i.is_unique_constraint = 1 THEN 'UniqueConstraint'
                    ELSE 'UniqueIndex'
                END AS KeyType,
                c.name AS ColumnName,
                ic.key_ordinal AS OrdinalPosition
            FROM sys.tables AS t
            INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
            INNER JOIN sys.indexes AS i ON i.object_id = t.object_id
            INNER JOIN sys.index_columns AS ic
                ON ic.object_id = i.object_id
                AND ic.index_id = i.index_id
            INNER JOIN sys.columns AS c
                ON c.object_id = ic.object_id
                AND c.column_id = ic.column_id
            WHERE t.is_ms_shipped = 0
              AND (i.is_primary_key = 1 OR i.is_unique = 1)
              AND i.is_disabled = 0
              AND i.is_hypothetical = 0
              AND ic.key_ordinal > 0
            ORDER BY s.name, t.name, i.name, ic.key_ordinal;
            """;

        var tables = new List<TableMetadata>();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var schemaName = reader.GetString(0);
            var tableName = reader.GetString(1);
            var table = tables.LastOrDefault(item =>
                item.SchemaName == schemaName && item.TableName == tableName);

            if (table is null)
            {
                table = new TableMetadata(schemaName, tableName);
                tables.Add(table);
            }

            table.Columns.Add(new ColumnMetadata(
                ColumnName: reader.GetString(2),
                DataType: reader.GetString(3),
                MaxLength: reader.IsDBNull(4) ? null : reader.GetInt32(4),
                Precision: reader.GetByte(5),
                Scale: reader.GetByte(6),
                IsNullable: reader.GetBoolean(7),
                IsIdentity: reader.GetBoolean(8),
                IsComputed: reader.GetBoolean(9),
                OrdinalPosition: reader.GetInt32(10)));
        }

        if (await reader.NextResultAsync(cancellationToken))
        {
            var tablesByName = tables.ToDictionary(
                item => $"{item.SchemaName}.{item.TableName}",
                StringComparer.OrdinalIgnoreCase);

            while (await reader.ReadAsync(cancellationToken))
            {
                var schemaName = reader.GetString(0);
                var tableName = reader.GetString(1);
                var keyName = reader.GetString(2);
                var keyType = reader.GetString(3);
                var table = tablesByName[$"{schemaName}.{tableName}"];
                var databaseKey = table.Keys.SingleOrDefault(key =>
                    key.KeyName.Equals(keyName, StringComparison.OrdinalIgnoreCase));

                if (databaseKey is null)
                {
                    databaseKey = new KeyMetadata(keyName, keyType);
                    table.Keys.Add(databaseKey);
                }

                databaseKey.Columns.Add(new KeyColumnMetadata(
                    reader.GetString(4),
                    Convert.ToInt32(reader.GetValue(5))));
            }
        }

        return tables;
    }

    private sealed class TableMetadata(string schemaName, string tableName)
    {
        public string SchemaName { get; } = schemaName;
        public string TableName { get; } = tableName;
        public List<ColumnMetadata> Columns { get; } = [];
        public List<KeyMetadata> Keys { get; } = [];
    }

    private sealed class KeyMetadata(string keyName, string keyType)
    {
        public string KeyName { get; } = keyName;
        public string KeyType { get; } = keyType;
        public List<KeyColumnMetadata> Columns { get; } = [];
    }

    private sealed record KeyColumnMetadata(
        string ColumnName,
        int OrdinalPosition);

    private sealed record ColumnMetadata(
        string ColumnName,
        string DataType,
        int? MaxLength,
        byte Precision,
        byte Scale,
        bool IsNullable,
        bool IsIdentity,
        bool IsComputed,
        int OrdinalPosition);
}
