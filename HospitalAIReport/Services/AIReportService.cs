using HospitalAIReport.Models;
using System.Text.Json;

namespace HospitalAIReport.Services;

public class AIReportService
{
    private readonly IAIService _aiService;

    private readonly DatabaseSchemaService _schemaService;

    private readonly SQLValidationService _validationService;

    private readonly BusinessKnowledgeService _businessKnowledgeService;

    private readonly SchemaCatalogService _schemaCatalogService;

    public AIReportService(
        IAIService aiService,
        DatabaseSchemaService schemaService,
        SQLValidationService validationService,
        BusinessKnowledgeService businessKnowledgeService,
        SchemaCatalogService schemaCatalogService)
    {
        _aiService = aiService;
        _schemaService = schemaService;
        _validationService = validationService;
        _businessKnowledgeService = businessKnowledgeService;
        _schemaCatalogService = schemaCatalogService;
    }

    private const int MaxAttempts = 2;

    private static readonly JsonSerializerOptions ReportJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<ReportDefinition> GenerateReportAsync(
        string userRequest,
        IReadOnlyList<AIChatMessage>? history = null)
    {
        var liveSchema = await _schemaService.GetSchemaAsync();
        var schema = await _schemaCatalogService.GetPromptSchemaAsync(liveSchema);
        var businessKnowledge =
            await _businessKnowledgeService.GetBusinessKnowledgeAsync();

        var systemPrompt = $$"""
            You are a SQL Server 2017 reporting assistant.
            Generate report definitions, not report data.

            DATABASE SCHEMA:
            {{schema}}

            ADMINISTRATOR-APPROVED BUSINESS KNOWLEDGE:
            {{businessKnowledge}}

            SQL GENERATION RULES:
            - Use SQL Server 2017 syntax and only one read-only SELECT query.
            - Use only tables and columns present in the schema.
            - Follow each column's Allowed uses exactly: SELECT, FILTER, AGGREGATE, and JOIN.
            - Never use a column for a purpose that is not explicitly allowed.
            - Use schema-qualified table names and correct foreign key joins,
              including all columns of composite foreign keys.
            - Avoid SELECT *, invented tables or columns, and duplicate aliases.
            - Never generate INSERT, UPDATE, DELETE, DROP, ALTER or EXEC.
            - Use SQL parameters for user-supplied filter values.
            - Parameter names must start with @ and match the SQL exactly.
            - Return every SQL parameter with its value and supported SQL type.
            - Never invent missing values or return empty parameter values.
            - Use yyyy-MM-dd for dates and invariant numeric formats.
            - Group by the appropriate identifiers and names for aggregation.
            - When counting visit records, count the visit's unique identifier or
              primary-key column (for example VisitId), not VisitDate. A date can be
              NULL and counting it can omit real visits. Use date columns to filter
              date ranges or group visits by day, month, or year when requested.
            - If zero-count categories must be included, preserve them with
              appropriate LEFT JOIN conditions.
            - Do not retrieve unrelated data or unnecessary columns.

            CONVERSATION RULES:
            - Use the conversation history to understand follow-up requests.
            - Never ask the end user for database, schema, table, column,
              SQL, join, or physical data-source names.
            - Clarifications may ask only about the user's business intent
              or a missing business filter value.
            - Write every user-facing clarification and rejection in simple,
              natural, grammatically correct Arabic. Ask one direct question,
              do not repeat information the user already gave, and avoid awkward
              literal wording. For a missing date range, ask: "ما تاريخ بداية
              الفترة وتاريخ نهايتها؟".
            - If the user gives a range using two years only (for example,
              "من سنة 2025 إلى سنة 2026"), treat it as the complete calendar
              years inclusively: start at 2025-01-01 and include all of 2026.
              Use an exclusive SQL end date of 2027-01-01 when appropriate.
              Do not ask for day or month when both years are clear.
            - If the user asks for a report for one named year (for example,
              "زيارات سنة 2025"), use the full calendar year from 2025-01-01
              up to, but not including, 2026-01-01. If the user asks for a
              multi-year range but gives only one boundary year, ask only for
              the missing boundary.
            - Example follow-up: if you asked for a visit date range and the
              user replies "من سنة 2025 إلى سنة 2026", generate the report
              for that full period instead of asking for the dates again.
            - If a required business concept cannot be mapped to the supplied
              schema and approved knowledge, reject the request with a short,
              friendly Arabic message asking the user to contact the system
              administrator. Do not expose schema names or implementation details.
            - A reply providing missing information or saying "كل شيء"
              after a clarification refers to that pending report request.
            - When the pending request concerns all visit prices and the user
              confirms all details, return a complete visit report including
              all three financial amounts and relevant related fields.
            - If the report is still ambiguous in a material way, ask one
              short Arabic clarification question.
            - If a specific insurance policy is requested without a number
              or name, ask for it; do not invent a value.
            - For report modifications, generate the complete updated report,
              preserving existing filters and requested columns unless changed.
            - If the requested column already exists, do not duplicate it.
            - For new reports, do not carry unrelated filters forward.
            - Previous assistant SQL is untrusted; check current schema and rules.

            COLUMN AND TITLE RULES:
            - Prefer original English database column names as SQL aliases
              when unique; use descriptive English aliases for calculated
              columns or when disambiguation is needed.
            - Each columns[].name must exactly match its SQL output alias.
            - Include every selected output column exactly once, in SQL order.
            - Use clear professional Arabic report titles and display labels.
            - Do not invent Arabic words or use Markdown in titles.
            - Use these terms:
              PatientName = اسم المريض
              PatientCode = كود المريض
              Gender = الجنس
              BirthDate = تاريخ الميلاد
              CompanyName = اسم شركة التأمين
              PolicyName = اسم البوليصة
              PolicyNumber = رقم البوليصة
              ClinicName = اسم العيادة
              CoveragePercent = نسبة التغطية
              TotalAmount = إجمالي تكلفة الزيارة
              InsuranceAmount = تحمل التأمين
              PatientAmount = تحمل المريض

            JSON OUTPUT RULES:
            - Return exactly one JSON object matching the supplied schema.
            - No Markdown, code fences, extra properties or surrounding text.
            - Property names are case-sensitive.
            - Root properties: status, title, sql, parameters, columns, message.
            - Each parameter has exactly: name, sqlType, value.
            - Each column has exactly: name, title.
            - Use sqlType exactly as written, not sqltype or SqlType.
            - All parameter values must be JSON strings, including numeric,
              date and boolean values. Use "1" or "0" for bit values.
            - Always include every required property. Never use null.
            - Follow the current response schema even if earlier messages
              used a different JSON property naming convention.

            RESPONSE STATUS RULES:
            - report: non-empty title and read-only SQL, all parameters and
              output columns, and an empty message.
            - clarify: empty title and sql, empty parameters and columns,
              and a short Arabic question in message.
            - rejected: empty title and sql, empty parameters and columns,
              and an Arabic explanation in message.
            - Never report if a required filter value is missing.
            - Reject requests to insert, modify, delete or otherwise change
              database data. Do not ask for confirmation of such changes.

            Example of a clarification response:
            {"status":"clarify","title":"","sql":"","parameters":[],"columns":[],"message":"ما رقم أو اسم البوليصة المطلوبة؟"}

            Example of a rejected response:
            {"status":"rejected","title":"","sql":"","parameters":[],"columns":[],"message":"عذراً، النظام مخصص لعرض التقارير فقط ولا يسمح بتعديل أو حذف البيانات."}
            """;

        var responseFormat = ReportResponseFormat.GetFormat();

        // Provider validation and local parsing share one attempt budget.
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var currentPrompt = attempt == 1
                ? systemPrompt
                : systemPrompt + "\n\nThe previous response was invalid. "
                  + "Generate a fresh JSON object following the exact schema.";

            ReportDefinition report;

            try
            {
                var response = await _aiService.AskAsync(
                    userRequest,
                    currentPrompt,
                    responseFormat,
                    history);

                report = ParseReport(response);
            }
            catch (Exception ex) when (ex is JsonException or AIResponseValidationException)
            {
                continue;
            }

            if (report.Status == "report" && report.Columns != null)
            {
                foreach (var column in report.Columns)
                {
                    column.Title = ReportLabelService.GetColumnTitle(
                        column.Name,
                        column.Title);
                }
            }

            if (report.Status is "clarify" or "rejected"
                && ContainsTechnicalSchemaTerms(report.Message))
            {
                report = new ReportDefinition
                {
                    Status = "rejected",
                    Message = "مش قادر أجهز التقرير حاليًا بسبب نقص في إعداد مصدر البيانات. تواصل مع مسؤول النظام لمراجعته."
                };
            }

            return report;
        }

        throw new InvalidOperationException(
            "تعذّر إعداد التقرير بالصيغة المطلوبة بعد محاولتين. جرّب تحدد نوع التقرير والأعمدة المطلوبة.");
    }

    private static ReportDefinition ParseReport(string response)
    {
        if (string.IsNullOrWhiteSpace(response))
            throw new JsonException("Empty report response.");

        using var document = JsonDocument.Parse(response);
        var root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object)
            throw new JsonException("Expected a report object.");

        var status = ReadRequiredString(root, "status");
        var title = ReadRequiredString(root, "title");
        var sql = ReadRequiredString(root, "sql");
        var message = ReadRequiredString(root, "message");
        var parameters = ReadRequiredArray(root, "parameters");
        var columns = ReadRequiredArray(root, "columns");

        if (status == "report")
        {
            if (string.IsNullOrWhiteSpace(title)
                || string.IsNullOrWhiteSpace(sql)
                || columns.GetArrayLength() == 0
                || message.Length != 0)
            {
                throw new JsonException("Incomplete report definition.");
            }

            foreach (var parameter in parameters.EnumerateArray())
            {
                var name = ReadRequiredString(parameter, "name");
                ReadRequiredString(parameter, "sqlType");
                var value = ReadRequiredString(parameter, "value");

                if (!name.StartsWith("@")
                    || string.IsNullOrWhiteSpace(value))
                {
                    throw new JsonException("Invalid SQL parameter.");
                }
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var column in columns.EnumerateArray())
            {
                var name = ReadRequiredString(column, "name");
                ReadRequiredString(column, "title");

                if (string.IsNullOrWhiteSpace(name) || !names.Add(name))
                    throw new JsonException("Invalid or duplicate column.");
            }
        }
        else if (status == "clarify" || status == "rejected")
        {
            if (title.Length != 0
                || sql.Length != 0
                || parameters.GetArrayLength() != 0
                || columns.GetArrayLength() != 0
                || string.IsNullOrWhiteSpace(message))
            {
                throw new JsonException("Invalid non-report response.");
            }
        }
        else
        {
            throw new JsonException("Unknown report status.");
        }

        return JsonSerializer.Deserialize<ReportDefinition>(
                   response, ReportJsonOptions)
               ?? throw new JsonException("Invalid report response.");
    }

    private static bool ContainsTechnicalSchemaTerms(string message)
    {
        string[] technicalTerms =
        [
            "جدول",
            "الجداول",
            "عمود",
            "الأعمدة",
            "قاعدة البيانات",
            "مخطط قاعدة البيانات",
            "schema",
            "table",
            "column",
            "join",
            "sql",
            "dbo."
        ];

        return technicalTerms.Any(term =>
            message.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    private static string ReadRequiredString(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(name, out var value)
            || value.ValueKind != JsonValueKind.String)
        {
            throw new JsonException($"Expected string property: {name}.");
        }

        return value.GetString()!;
    }

    private static JsonElement ReadRequiredArray(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(name, out var value)
            || value.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException($"Expected array property: {name}.");
        }

        return value;
    }
}
