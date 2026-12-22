using HospitalAIReport.Data;
using HospitalAIReport.Data.Entities.Core;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace HospitalAIReport.Services;

public sealed record ConfiguredDataSource(string ServerName, string DatabaseName, string AuthenticationType);
public sealed record DataSourceConnectionResult(bool Succeeded, string Message, DateTime? TestedAt);

public sealed class DataSourceManagementService(
    IDbContextFactory<HospitalAIReportDbContext> dbContextFactory,
    IConfiguration configuration)
{
    private const string SourceCode = "HIS_DEFAULT";

    public ConfiguredDataSource GetConfiguredSource()
    {
        var connectionString = configuration.GetConnectionString("HospitalDB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("اتصال قاعدة HIS غير موجود في إعدادات تشغيل التطبيق.");
        }

        var builder = new SqlConnectionStringBuilder(connectionString);
        return new ConfiguredDataSource(
            builder.DataSource,
            builder.InitialCatalog,
            builder.IntegratedSecurity ? "Windows" : "SqlLogin");
    }

    public async Task<DataSourceConnectionResult> TestAndRegisterAsync(
        CancellationToken cancellationToken = default)
    {
        var connectionString = configuration.GetConnectionString("HospitalDB");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new(false, "اتصال قاعدة HIS غير مضبوط في إعدادات تشغيل التطبيق.", null);
        }

        var connectionBuilder = new SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = Math.Clamp(new SqlConnectionStringBuilder(connectionString).ConnectTimeout, 3, 15)
        };

        try
        {
            await using var connection = new SqlConnection(connectionBuilder.ConnectionString);
            await connection.OpenAsync(cancellationToken);

            var now = DateTime.UtcNow;
            var details = new SqlConnectionStringBuilder(connectionString);
            await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            var source = await db.DataSources.SingleOrDefaultAsync(
                item => item.Code == SourceCode ||
                        (item.ServerName == details.DataSource && item.DatabaseName == details.InitialCatalog),
                cancellationToken);

            var currentDefaults = await db.DataSources
                .Where(item => item.IsDefault && item.Code != SourceCode)
                .ToListAsync(cancellationToken);
            foreach (var currentDefault in currentDefaults)
            {
                currentDefault.IsDefault = false;
            }

            if (source is null)
            {
                source = new DataSource { Code = SourceCode, Name = "مصدر HIS الحالي" };
                db.DataSources.Add(source);
            }

            source.Code = SourceCode;
            source.Name = "مصدر HIS الحالي";
            source.ProviderType = "SqlServer";
            source.ServerName = details.DataSource;
            source.DatabaseName = details.InitialCatalog;
            source.AuthenticationType = details.IntegratedSecurity ? "Windows" : "SqlLogin";
            source.IsDefault = true;
            source.LastConnectionTestAt = now;
            source.Description = "اتصال HIS الحالي من إعدادات تشغيل التطبيق.";

            await db.SaveChangesAsync(cancellationToken);
            return new(true, "الاتصال ناجح، وتم تسجيل مصدر HIS في قاعدة المنتج.", now);
        }
        catch (SqlException)
        {
            return new(false, "تعذر الاتصال بقاعدة HIS. راجع عنوان السيرفر، اسم القاعدة، وصلاحية حساب تشغيل البرنامج.", null);
        }
    }
}
