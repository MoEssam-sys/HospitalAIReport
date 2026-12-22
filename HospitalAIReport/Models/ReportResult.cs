namespace HospitalAIReport.Models;

public class ReportResult
{
    public string Title { get; set; } = string.Empty;

    public List<ReportColumn> Columns { get; set; } = new();

    public List<ReportRow> Rows { get; set; } = new();

    public bool IsTruncated { get; set; }
}

public class ReportRow
{
    public List<object?> Values { get; set; } = new();
}