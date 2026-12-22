using HospitalAIReport.Components;
using MudBlazor.Services;
using HospitalAIReport.Services;
using HospitalAIReport.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();

builder.Services.AddDbContextFactory<HospitalAIReportDbContext>(options =>
{
    var connectionString =
        builder.Configuration.GetConnectionString("HospitalAIReportDB")
        ?? throw new InvalidOperationException(
            "HospitalAIReportDB connection string is missing.");

    options.UseSqlServer(connectionString);
});

builder.Services.AddScoped<DatabaseSchemaService>();
builder.Services.AddScoped<AIReportService>();
builder.Services.AddScoped<ArabicResponseReviewService>();
builder.Services.AddScoped<SQLValidationService>();
builder.Services.AddScoped<ReportExecutionService>();
builder.Services.AddScoped<ExcelExportService>();
builder.Services.AddScoped<BusinessKnowledgeService>();
builder.Services.AddScoped<SchemaCatalogService>();
builder.Services.AddScoped<DataSourceManagementService>();
builder.Services.AddScoped<ErrorTrackingService>();

builder.Services.AddHttpClient<IAIService, GroqAIService>(
    client =>
    {
        client.BaseAddress = new Uri(
            "https://api.groq.com/openai/v1/"
        );

        client.Timeout = TimeSpan.FromSeconds(120);
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
