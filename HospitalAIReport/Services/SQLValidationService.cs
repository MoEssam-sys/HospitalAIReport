using HospitalAIReport.Models;
using Microsoft.SqlServer.TransactSql.ScriptDom;

namespace HospitalAIReport.Services;

public class SQLValidationService
{
    public ReportDefinition Validate(
        ReportDefinition report,
        IReadOnlySet<string>? approvedTables = null,
        IReadOnlyList<ApprovedRelationshipRule>? approvedRelationships = null,
        IReadOnlyList<ApprovedColumnRule>? approvedColumns = null)
    {
        // Check clarification responses.
        if (report.Status == "clarify")
        {
            if (string.IsNullOrWhiteSpace(report.Message))
            {
                throw new InvalidOperationException(
                    "Clarification message is missing.");
            }

            return CreateClarification(report.Message);
        }

        // Check report status.
        if (report.Status != "report")
        {
            throw new InvalidOperationException(
                "Invalid report status.");
        }

        if (report.Status == "rejected")
        {
            return new ReportDefinition
            {
                Status = "rejected",
                Message = "عذراً، النظام مخصص لعرض التقارير فقط " +
                          "ولا يسمح بتعديل أو حذف البيانات."
            };
        }

        // Check SQL.
        if (string.IsNullOrWhiteSpace(report.Sql))
        {
            throw new InvalidOperationException(
                "SQL query is empty.");
        }

        // Check missing parameter values.
        foreach (var parameter in report.Parameters)
        {
            if (string.IsNullOrWhiteSpace(parameter.Value))
            {
                string message =
                    parameter.Name.Equals(
                        "@PolicyNumber",
                        StringComparison.OrdinalIgnoreCase)
                    ? "ما رقم البوليصة المطلوبة؟"
                    : $"محتاج تحدد قيمة {parameter.Name}";

                return CreateClarification(message);
            }
        }

        // Parse the SQL query.
        var parser = new TSql140Parser(true);

        using var reader = new StringReader(report.Sql);

        var fragment = parser.Parse(
            reader,
            out var errors
        );

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Invalid SQL: " + errors[0].Message);
        }

        // Allow exactly one SELECT statement.
        if (fragment is not TSqlScript script
            || script.Batches.Count != 1
            || script.Batches[0].Statements.Count != 1
            || script.Batches[0].Statements[0]
                is not SelectStatement select)
        {
            throw new InvalidOperationException(
                "Only one SELECT statement is allowed.");
        }

        // Block SELECT INTO.
        if (select.Into != null)
        {
            throw new InvalidOperationException(
                "SELECT INTO is not allowed.");
        }

        // Validate parameters used in SQL.
        var visitor = new ParameterVisitor();

        select.Accept(visitor);

        var suppliedParameters = new HashSet<string>(
            StringComparer.Ordinal
        );

        foreach (var parameter in report.Parameters)
        {
            if (!suppliedParameters.Add(parameter.Name))
            {
                throw new InvalidOperationException(
                    "Duplicate parameter: " + parameter.Name);
            }
        }

        if (!visitor.Parameters.SetEquals(suppliedParameters))
        {
            throw new InvalidOperationException(
                "SQL parameters do not match report parameters.");
        }

        if (report.Columns.Count == 0)
        {
            throw new InvalidOperationException(
                "Report columns are missing.");
        }

        var tableVisitor = new TableVisitor(
            approvedTables ?? AllowedTables);

        select.Accept(tableVisitor);

        if (approvedRelationships is not null)
        {
            ValidateApprovedJoinConditions(select, approvedRelationships);
        }

        if (approvedColumns is not null)
        {
            ValidateApprovedColumnUsage(select, approvedColumns);
        }

        return report;
    }

    private static ReportDefinition CreateClarification(
        string message)
    {
        return new ReportDefinition
        {
            Status = "clarify",
            Message = message
        };
    }

    private static void ValidateApprovedColumnUsage(
        SelectStatement select,
        IReadOnlyList<ApprovedColumnRule> approvedColumns)
    {
        var aliases = new SqlTableAliasVisitor();
        select.Accept(aliases);
        var visitor = new ColumnPermissionVisitor(aliases.Aliases, approvedColumns);
        select.Accept(visitor);
    }

    private enum ColumnUsage
    {
        Select,
        Filter,
        Aggregate,
        Join
    }

    private sealed class ColumnPermissionVisitor : TSqlFragmentVisitor
    {
        private readonly IReadOnlyDictionary<string, string> _aliases;
        private readonly IReadOnlyList<ApprovedColumnRule> _approvedColumns;

        public ColumnPermissionVisitor(
            IReadOnlyDictionary<string, string> aliases,
            IReadOnlyList<ApprovedColumnRule> approvedColumns)
        {
            _aliases = aliases;
            _approvedColumns = approvedColumns;
        }

        public override void ExplicitVisit(QuerySpecification node)
        {
            foreach (var selectElement in node.SelectElements)
            {
                if (selectElement is SelectStarExpression)
                {
                    throw new InvalidOperationException(
                        "COLUMN_NOT_APPROVED: Wildcard column selection is not allowed after column approvals are enabled.");
                }

                if (selectElement is SelectScalarExpression scalar)
                {
                    ValidateUsage(scalar.Expression, ColumnUsage.Select, "SELECT");
                    ValidateAggregateUsage(scalar.Expression);
                }
            }

            if (node.WhereClause is not null)
            {
                ValidateUsage(node.WhereClause.SearchCondition, ColumnUsage.Filter, "filter");

                var whereJoinEqualities = new JoinEqualityVisitor(_aliases);
                node.WhereClause.SearchCondition.Accept(whereJoinEqualities);
                foreach (var equality in whereJoinEqualities.Equalities)
                {
                    RequireUsage(equality.Left, ColumnUsage.Join, "join");
                    RequireUsage(equality.Right, ColumnUsage.Join, "join");
                }
            }

            if (node.GroupByClause is not null)
            {
                ValidateUsage(node.GroupByClause, ColumnUsage.Aggregate, "grouping");
            }

            if (node.HavingClause is not null)
            {
                ValidateUsage(node.HavingClause.SearchCondition, ColumnUsage.Filter, "filter");
                ValidateAggregateUsage(node.HavingClause.SearchCondition);
            }

            if (node.OrderByClause is not null)
            {
                ValidateUsage(node.OrderByClause, ColumnUsage.Select, "sort/output");
            }

            if (node.FromClause is not null)
            {
                foreach (var table in node.FromClause.TableReferences)
                {
                    ValidateJoinUsages(table);
                }
            }

            base.ExplicitVisit(node);
        }

        private void ValidateJoinUsages(TableReference table)
        {
            if (table is not QualifiedJoin join)
            {
                return;
            }

            if (join.SearchCondition is not null)
            {
                ValidateUsage(join.SearchCondition, ColumnUsage.Join, "join");
            }

            ValidateJoinUsages(join.FirstTableReference);
            ValidateJoinUsages(join.SecondTableReference);
        }

        private void ValidateAggregateUsage(TSqlFragment expression)
        {
            var aggregateVisitor = new AggregateColumnVisitor(_aliases, _approvedColumns);
            expression.Accept(aggregateVisitor);
        }

        private void ValidateUsage(
            TSqlFragment expression,
            ColumnUsage usage,
            string usageName)
        {
            var columns = new ColumnReferenceCollector(_aliases, _approvedColumns);
            expression.Accept(columns);
            foreach (var column in columns.Columns)
            {
                RequireUsage(column, usage, usageName);
            }
        }

        private void RequireUsage(
            (string Table, string Column) column,
            ColumnUsage usage,
            string usageName)
        {
            var rule = _approvedColumns.SingleOrDefault(item =>
                Same(item.TableName, column.Table)
                && Same(item.ColumnName, column.Column));

            if (rule is null)
            {
                throw new InvalidOperationException(
                    $"COLUMN_NOT_APPROVED: SQL uses a column that is not approved: " +
                    $"{column.Table}.{column.Column}.");
            }

            var allowed = usage switch
            {
                ColumnUsage.Select => rule.AllowSelect,
                ColumnUsage.Filter => rule.AllowFilter,
                ColumnUsage.Aggregate => rule.AllowAggregate,
                ColumnUsage.Join => rule.AllowJoin,
                _ => false
            };

            if (!allowed)
            {
                throw new InvalidOperationException(
                    $"COLUMN_USAGE_NOT_ALLOWED: {column.Table}.{column.Column} " +
                    $"is not approved for {usageName}.");
            }
        }
    }

    private sealed class ColumnReferenceCollector : TSqlFragmentVisitor
    {
        private readonly IReadOnlyDictionary<string, string> _aliases;
        private readonly IReadOnlyList<ApprovedColumnRule> _approvedColumns;

        public ColumnReferenceCollector(
            IReadOnlyDictionary<string, string> aliases,
            IReadOnlyList<ApprovedColumnRule> approvedColumns)
        {
            _aliases = aliases;
            _approvedColumns = approvedColumns;
        }

        public List<(string Table, string Column)> Columns { get; } = [];

        public override void ExplicitVisit(ColumnReferenceExpression node)
        {
            // COUNT(*) has a wildcard ColumnReferenceExpression but does not
            // read a physical column. SELECT * is still blocked separately.
            if (node.ColumnType != ColumnType.Wildcard)
            {
                Columns.Add(Resolve(node, _aliases, _approvedColumns));
            }

            base.ExplicitVisit(node);
        }
    }

    private sealed class AggregateColumnVisitor : TSqlFragmentVisitor
    {
        private static readonly HashSet<string> AggregateFunctions = new(
            ["COUNT", "SUM", "AVG", "MIN", "MAX"],
            StringComparer.OrdinalIgnoreCase);

        private readonly IReadOnlyDictionary<string, string> _aliases;
        private readonly IReadOnlyList<ApprovedColumnRule> _approvedColumns;
        private bool _insideAggregate;

        public AggregateColumnVisitor(
            IReadOnlyDictionary<string, string> aliases,
            IReadOnlyList<ApprovedColumnRule> approvedColumns)
        {
            _aliases = aliases;
            _approvedColumns = approvedColumns;
        }

        public override void ExplicitVisit(FunctionCall node)
        {
            var wasInsideAggregate = _insideAggregate;
            if (AggregateFunctions.Contains(node.FunctionName.Value))
            {
                _insideAggregate = true;
            }

            base.ExplicitVisit(node);
            _insideAggregate = wasInsideAggregate;
        }

        public override void ExplicitVisit(ColumnReferenceExpression node)
        {
            if (_insideAggregate && node.ColumnType != ColumnType.Wildcard)
            {
                var column = Resolve(node, _aliases, _approvedColumns);
                var rule = _approvedColumns.SingleOrDefault(item =>
                    Same(item.TableName, column.Table)
                    && Same(item.ColumnName, column.Column));
                if (rule is null || !rule.AllowAggregate)
                {
                    throw new InvalidOperationException(
                        $"COLUMN_USAGE_NOT_ALLOWED: {column.Table}.{column.Column} " +
                        "is not approved for aggregate functions.");
                }
            }

            base.ExplicitVisit(node);
        }
    }

    private static (string Table, string Column) Resolve(
        ColumnReferenceExpression expression,
        IReadOnlyDictionary<string, string> aliases,
        IReadOnlyList<ApprovedColumnRule> approvedColumns)
    {
        var identifiers = expression.MultiPartIdentifier?.Identifiers;
        if (identifiers is null || identifiers.Count == 0)
        {
            throw new InvalidOperationException(
                "COLUMN_NOT_APPROVED: SQL column reference could not be verified.");
        }

        var columnName = identifiers[^1].Value;
        if (identifiers.Count == 1)
        {
            var candidates = approvedColumns
                .Where(item => Same(item.ColumnName, columnName)
                    && aliases.Values.Contains(item.TableName, StringComparer.OrdinalIgnoreCase))
                .Select(item => item.TableName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (candidates.Length == 1)
            {
                return (candidates[0], columnName);
            }

            throw new InvalidOperationException(
                $"COLUMN_NOT_APPROVED: Unqualified column cannot be verified: {columnName}.");
        }

        var qualifier = identifiers[^2].Value;
        if (aliases.TryGetValue(qualifier, out var tableName))
        {
            return (tableName, columnName);
        }

        if (identifiers.Count >= 3)
        {
            var schemaTable = $"{identifiers[^3].Value}.{qualifier}";
            if (aliases.Values.Contains(schemaTable, StringComparer.OrdinalIgnoreCase))
            {
                return (schemaTable, columnName);
            }
        }

        throw new InvalidOperationException(
            $"COLUMN_NOT_APPROVED: Column table cannot be verified: {qualifier}.{columnName}.");
    }

    private class ParameterVisitor : TSqlFragmentVisitor
    {
        public HashSet<string> Parameters { get; } =
            new(StringComparer.Ordinal);

        public override void ExplicitVisit(
            VariableReference node)
        {
            Parameters.Add(node.Name);
        }
    }

    private static readonly HashSet<string> AllowedTables =
    new(StringComparer.OrdinalIgnoreCase)
    {
        "dbo.Patients",
        "dbo.Visits",
        "dbo.Clinics",
        "dbo.Policies",
        "dbo.PolicyClinics",
        "dbo.InsuranceCompanies"
    };

    private static void ValidateApprovedJoinConditions(
        SelectStatement select,
        IReadOnlyList<ApprovedRelationshipRule> relationships)
    {
        var aliases = new SqlTableAliasVisitor();
        select.Accept(aliases);

        var comparisons = new JoinEqualityVisitor(aliases.Aliases);
        select.Accept(comparisons);
        var joinVisitor = new JoinStructureVisitor(aliases.Aliases);
        select.Accept(joinVisitor);

        var rules = relationships.Where(rule => rule.Conditions.Count > 0).ToArray();
        foreach (var comparison in comparisons.Equalities)
        {
            var matchingRules = rules.Where(rule => IsSameTablePair(
                comparison.Left.Table, comparison.Right.Table,
                rule.FromTable, rule.ToTable)).ToArray();

            if (matchingRules.Length == 0 || !matchingRules.Any(rule =>
                    rule.Conditions.Any(condition => IsRuleCondition(
                        rule, condition, comparison.Left, comparison.Right))))
            {
                throw new InvalidOperationException(
                    $"RELATION_NOT_CONFIGURED: No approved relationship matches " +
                    $"{comparison.Left.Table}.{comparison.Left.Column} = " +
                    $"{comparison.Right.Table}.{comparison.Right.Column}. " +
                    "Add and approve the relationship in Relationship Settings.");
            }
        }

        foreach (var pairRules in rules.GroupBy(rule => string.Compare(
                     rule.FromTable, rule.ToTable,
                     StringComparison.OrdinalIgnoreCase) <= 0
                     ? $"{rule.FromTable}|{rule.ToTable}"
                     : $"{rule.ToTable}|{rule.FromTable}",
                 StringComparer.OrdinalIgnoreCase))
        {
            if (!comparisons.Equalities.Any(comparison => IsSameTablePair(
                    comparison.Left.Table, comparison.Right.Table,
                    pairRules.First().FromTable, pairRules.First().ToTable)))
            {
                continue;
            }

            var completeRuleExists = pairRules.Any(rule =>
                rule.Conditions.All(condition => comparisons.Equalities.Any(comparison =>
                    IsRuleCondition(rule, condition, comparison.Left, comparison.Right))));
            if (!completeRuleExists)
            {
                var missingConditions = pairRules
                    .SelectMany(rule => rule.Conditions.Select(condition =>
                        $"{rule.FromTable}.{condition.FromColumn} = " +
                        $"{rule.ToTable}.{condition.ToColumn}"))
                    .Distinct(StringComparer.OrdinalIgnoreCase);
                throw new InvalidOperationException(
                    "RELATION_INCOMPLETE: The generated query does not include " +
                    "one complete approved join condition for this table pair. " +
                    "Configured condition(s): " + string.Join("; ", missingConditions));
            }
        }
    }

    private static bool IsRuleCondition(
        ApprovedRelationshipRule rule,
        (string FromColumn, string ToColumn) condition,
        (string Table, string Column) left,
        (string Table, string Column) right) =>
        (Same(left.Table, rule.FromTable)
         && Same(left.Column, condition.FromColumn)
         && Same(right.Table, rule.ToTable)
         && Same(right.Column, condition.ToColumn))
        || (Same(right.Table, rule.FromTable)
            && Same(right.Column, condition.FromColumn)
            && Same(left.Table, rule.ToTable)
            && Same(left.Column, condition.ToColumn));

    private static bool IsSameTablePair(
        string left, string right, string from, string to) =>
        (Same(left, from) && Same(right, to))
        || (Same(left, to) && Same(right, from));

    private static bool Same(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private sealed class SqlTableAliasVisitor : TSqlFragmentVisitor
    {
        public Dictionary<string, string> Aliases { get; } =
            new(StringComparer.OrdinalIgnoreCase);

        public override void ExplicitVisit(NamedTableReference node)
        {
            var identifiers = node.SchemaObject.Identifiers;
            if (identifiers.Count == 2)
            {
                var fullName = $"{identifiers[0].Value}.{identifiers[1].Value}";
                var alias = node.Alias?.Value ?? identifiers[1].Value;
                Aliases[alias] = fullName;
                Aliases[fullName] = fullName;
            }

            base.ExplicitVisit(node);
        }
    }

    private sealed class JoinEqualityVisitor : TSqlFragmentVisitor
    {
        private readonly IReadOnlyDictionary<string, string> _aliases;

        public JoinEqualityVisitor(IReadOnlyDictionary<string, string> aliases)
        {
            _aliases = aliases;
        }

        public List<((string Table, string Column) Left,
            (string Table, string Column) Right)> Equalities { get; } = [];

        public override void ExplicitVisit(BooleanComparisonExpression node)
        {
            if (node.ComparisonType == BooleanComparisonType.Equals
                && node.FirstExpression is ColumnReferenceExpression left
                && node.SecondExpression is ColumnReferenceExpression right
                && TryResolve(left, out var leftColumn)
                && TryResolve(right, out var rightColumn)
                && !Same(leftColumn.Table, rightColumn.Table))
            {
                Equalities.Add((leftColumn, rightColumn));
            }

            base.ExplicitVisit(node);
        }

        private bool TryResolve(
            ColumnReferenceExpression expression,
            out (string Table, string Column) column)
        {
            var identifiers = expression.MultiPartIdentifier?.Identifiers;
            if (identifiers is null || identifiers.Count < 2)
            {
                column = default;
                return false;
            }

            var qualifier = identifiers[^2].Value;
            var columnName = identifiers[^1].Value;
            if (_aliases.TryGetValue(qualifier, out var table))
            {
                column = (table, columnName);
                return true;
            }

            if (identifiers.Count >= 3)
            {
                var schemaTable = $"{identifiers[^3].Value}.{qualifier}";
                if (_aliases.Values.Contains(schemaTable, StringComparer.OrdinalIgnoreCase))
                {
                    column = (schemaTable, columnName);
                    return true;
                }
            }

            column = default;
            return false;
        }
    }

    private sealed class JoinStructureVisitor : TSqlFragmentVisitor
    {
        private readonly IReadOnlyDictionary<string, string> _aliases;

        public JoinStructureVisitor(IReadOnlyDictionary<string, string> aliases)
        {
            _aliases = aliases;
        }

        public override void ExplicitVisit(QualifiedJoin node)
        {
            if (node.SearchCondition is null)
            {
                throw new InvalidOperationException(
                    "RELATION_NOT_CONFIGURED: A table join has no ON condition. " +
                    "Review the requested table relationship in Relationship Settings.");
            }

            var equalities = new JoinEqualityVisitor(_aliases);
            node.SearchCondition.Accept(equalities);
            if (equalities.Equalities.Count == 0)
            {
                throw new InvalidOperationException(
                    "RELATION_NOT_CONFIGURED: A table join has no column-to-column " +
                    "condition. Review and approve its relationship in Relationship Settings.");
            }

            base.ExplicitVisit(node);
        }
    }

    private static void ValidateTableReference(
        TableReference table,
        IReadOnlySet<string> allowedTables)
    {
        switch (table)
        {
            case NamedTableReference namedTable:

                var identifiers =
                    namedTable.SchemaObject.Identifiers;

                if (identifiers.Count != 2)
                {
                    throw new InvalidOperationException(
                        "Only local schema-qualified tables are allowed.");
                }

                string tableName =
                    $"{identifiers[0].Value}." +
                    $"{identifiers[1].Value}";

                if (!allowedTables.Contains(tableName))
                {
                    throw new InvalidOperationException(
                        $"Table is not allowed: {tableName}");
                }

                if (namedTable.TableHints.Count > 0)
                {
                    throw new InvalidOperationException(
                        "Table hints are not allowed.");
                }

                break;

            case QualifiedJoin join:

                ValidateTableReference(
                    join.FirstTableReference,
                    allowedTables);

                ValidateTableReference(
                    join.SecondTableReference,
                    allowedTables);

                break;

            default:

                throw new InvalidOperationException(
                    "Unsupported table reference.");
        }

    }
    private class TableVisitor : TSqlFragmentVisitor
    {
        private readonly IReadOnlySet<string> _allowedTables;

        public TableVisitor(IReadOnlySet<string> allowedTables)
        {
            _allowedTables = allowedTables;
        }

        public override void ExplicitVisit(
            QuerySpecification node)
        {
            if (node.FromClause != null)
            {
                foreach (var table in
                         node.FromClause.TableReferences)
                {
                    ValidateTableReference(table, _allowedTables);
                }
            }

            base.ExplicitVisit(node);
        }
    }
}
