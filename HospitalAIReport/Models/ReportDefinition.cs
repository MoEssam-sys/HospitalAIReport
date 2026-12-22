namespace HospitalAIReport.Models;

public class ReportDefinition
{
    public string Status { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Sql { get; set; } = string.Empty;

    public List<ReportParameter> Parameters { get; set; } = new();

    public List<ReportColumn> Columns { get; set; } = new();

    public string Message { get; set; } = string.Empty;
}

public class ReportParameter
{
    public string Name { get; set; } = string.Empty;

    public string SqlType { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}

public class ReportColumn
{
    public string Name { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
}