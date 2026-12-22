using HospitalAIReport.Data;
using HospitalAIReport.Data.Entities.Core;
using Microsoft.EntityFrameworkCore;

namespace HospitalAIReport.Services;

public sealed class BusinessKnowledgeService(
    IDbContextFactory<HospitalAIReportDbContext> dbContextFactory)
{
    private const string SettingKey = "AI.BusinessKnowledge";

    public const string DemoDefaults = """
        Business rules for HospitalAI_Demo:
        - Each row in dbo.Visits is one visit, not one distinct patient.
        - For a distinct patient count, use COUNT(DISTINCT PatientId).
        - dbo.Visits.TotalAmount is the total cost of a visit.
        - dbo.Visits.InsuranceAmount is the insurance share of a visit.
        - dbo.Visits.PatientAmount is the patient share of a visit.
        - When the user requests all visit amounts or all prices, include all three amount columns.
        - Patient names are in dbo.Patients.PatientName.
        - Link dbo.Visits to dbo.Patients using both PatientId and PolicyId.
        - Visit type values are Inpatient and Outpatient.
        - A currently admitted visit has VisitType = Inpatient and VisitStatus = Admitted.
        - PolicyClinics identifies clinics covered by a policy.
        - PolicyNumber is the displayed policy number.
        - For visit details, include relevant patient, clinic, policy, and insurer fields when requested.
        - Prefer one row per visit unless the user requests an aggregation.
        """;

    public async Task<string> GetBusinessKnowledgeAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var setting = await db.Settings
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.SettingKey == SettingKey && item.IsActive,
                cancellationToken);

        return string.IsNullOrWhiteSpace(setting?.SettingValue)
            ? DemoDefaults
            : setting.SettingValue;
    }

    public async Task SaveBusinessKnowledgeAsync(
        string knowledge,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(knowledge))
        {
            throw new InvalidOperationException(
                "اكتب قواعد المعرفة قبل الحفظ.");
        }

        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var setting = await db.Settings.SingleOrDefaultAsync(
            item => item.SettingKey == SettingKey,
            cancellationToken);

        if (setting is null)
        {
            setting = new SystemSetting
            {
                SettingKey = SettingKey,
                Category = "AI",
                ValueType = "Text",
                IsEditable = true,
                Description = "Business definitions included in AI report prompts."
            };
            db.Settings.Add(setting);
        }

        setting.SettingValue = knowledge.Trim();
        setting.IsActive = true;

        await db.SaveChangesAsync(cancellationToken);
    }
}
