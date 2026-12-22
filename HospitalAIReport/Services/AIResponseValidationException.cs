namespace HospitalAIReport.Services;

internal sealed class AIResponseValidationException : Exception
{
    public AIResponseValidationException()
        : base("تعذّر على خدمة الذكاء الاصطناعي إنتاج رد مطابق لصيغة التقرير المطلوبة.")
    {
    }
}
