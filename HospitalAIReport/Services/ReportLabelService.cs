namespace HospitalAIReport.Services;

public static class ReportLabelService
{
    private static readonly Dictionary<string, string> Labels =
        new(StringComparer.OrdinalIgnoreCase)
        {
            // Patients
            ["PatientId"] = "معرف المريض",
            ["PatientCode"] = "كود المريض",
            ["PatientName"] = "اسم المريض",
            ["Gender"] = "الجنس",
            ["Sex"] = "الجنس",
            ["BirthDate"] = "تاريخ الميلاد",
            ["DateOfBirth"] = "تاريخ الميلاد",
            ["DOB"] = "تاريخ الميلاد",
            ["Age"] = "العمر",

            // Policies
            ["PolicyId"] = "معرف البوليصة",
            ["PolicyNumber"] = "رقم البوليصة",
            ["PolicyName"] = "اسم البوليصة",
            ["StartDate"] = "تاريخ بداية البوليصة",
            ["EndDate"] = "تاريخ انتهاء البوليصة",
            ["PolicyStartDate"] = "تاريخ بداية البوليصة",
            ["PolicyEndDate"] = "تاريخ انتهاء البوليصة",
            ["CoveragePercent"] = "نسبة التغطية",
            ["CoveragePercentage"] = "نسبة التغطية",

            // Insurance Companies
            ["CompanyId"] = "معرف شركة التأمين",
            ["CompanyName"] = "اسم شركة التأمين",
            ["InsuranceCompanyId"] = "معرف شركة التأمين",
            ["InsuranceCompanyName"] = "اسم شركة التأمين",

            // Clinics
            ["ClinicId"] = "معرف العيادة",
            ["ClinicName"] = "اسم العيادة",

            // Visits
            ["VisitId"] = "معرف الزيارة",
            ["VisitType"] = "نوع الزيارة",
            ["VisitDate"] = "تاريخ الزيارة",
            ["DischargeDate"] = "تاريخ الخروج",
            ["VisitStatus"] = "حالة الزيارة",

            // Amounts
            ["TotalAmount"] = "إجمالي التكلفة",
            ["InsuranceAmount"] = "تحمل التأمين",
            ["PatientAmount"] = "تحمل المريض",
            ["TotalVisitCost"] = "إجمالي تكلفة الزيارات",
            ["TotalInsuranceAmount"] = "إجمالي تحمل التأمين",
            ["TotalPatientAmount"] = "إجمالي تحمل المرضى",

            // Calculated Columns
            ["PatientCount"] = "عدد المرضى",
            ["TotalPatients"] = "إجمالي عدد المرضى",
            ["UniquePatientCount"] = "عدد المرضى المختلفين",
            ["DistinctPatientCount"] = "عدد المرضى المختلفين",
            ["VisitCount"] = "عدد الزيارات",
            ["AdmissionCount"] = "عدد حالات الدخول",
            ["InpatientCount"] = "عدد المرضى الداخلي",
            ["OutpatientCount"] = "عدد المرضى الخارجي",
            ["InpatientPatientCount"] = "عدد المرضى الداخلي المختلفين",
            ["DistinctInpatientCount"] = "عدد المرضى الداخلي المختلفين",
            ["AverageCost"] = "متوسط التكلفة"
        };

    public static string GetColumnTitle(
        string columnName,
        string? aiTitle = null)
    {
        if (string.IsNullOrWhiteSpace(columnName))
            return "عمود";

        var normalizedName = columnName
            .Replace("_", "")
            .Replace(" ", "")
            .Trim();

        if (Labels.TryGetValue(normalizedName, out var title))
        {
            return title;
        }

        return columnName;
    }
}