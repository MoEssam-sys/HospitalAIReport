namespace HospitalAIReport.Models;

public class ReportChatItem
{
    public bool IsUser { get; set; }

    public string Text { get; set; } = string.Empty;

    public ReportResult? Report { get; set; }
}