using HospitalAIReport.Data;
using HospitalAIReport.Data.Entities.Core;
using Microsoft.EntityFrameworkCore;

namespace HospitalAIReport.Services;

public sealed class ErrorTrackingService(
    IDbContextFactory<HospitalAIReportDbContext> dbContextFactory,
    ILogger<ErrorTrackingService> logger)
{
    private const string SafeFallbackMessage =
        "عذرًا، لم نتمكن من تجهيز التقرير المطلوب حاليًا. يُرجى التواصل مع فريق تقنية المعلومات للمساعدة.";

    public async Task<List<ErrorDefinition>> GetDefinitionsAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await db.ErrorDefinitions
            .AsNoTracking()
            .OrderBy(item => item.Category)
            .ThenBy(item => item.ErrorCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ErrorEvent>> GetRecentEventsAsync(
        int take = 100,
        CancellationToken cancellationToken = default)
    {
        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await db.ErrorEvents
            .AsNoTracking()
            .Include(item => item.Definition)
            .OrderByDescending(item => item.OccurredAt)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateDefinitionAsync(
        string errorCode,
        string userMessage,
        string adminGuidance,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userMessage)
            || userMessage.Length > 500
            || string.IsNullOrWhiteSpace(adminGuidance)
            || adminGuidance.Length > 1500)
        {
            throw new InvalidOperationException(
                "رسالة المستخدم وإرشاد مسؤول النظام مطلوبان ضمن الحد المسموح.");
        }

        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var definition = await db.ErrorDefinitions
            .SingleOrDefaultAsync(item => item.ErrorCode == errorCode, cancellationToken)
            ?? throw new InvalidOperationException("تعريف الخطأ غير موجود.");

        definition.UserMessage = userMessage.Trim();
        definition.AdminGuidance = adminGuidance.Trim();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateEventStatusAsync(
        long errorEventId,
        string status,
        string? resolutionNote,
        CancellationToken cancellationToken = default)
    {
        if (status is not ("New" or "UnderReview" or "Resolved"))
        {
            throw new InvalidOperationException("حالة الخطأ غير مدعومة.");
        }

        if (resolutionNote?.Length > 1500)
        {
            throw new InvalidOperationException("ملاحظة الحل تتجاوز الحد المسموح.");
        }

        await using var db =
            await dbContextFactory.CreateDbContextAsync(cancellationToken);

        var errorEvent = await db.ErrorEvents
            .SingleOrDefaultAsync(item => item.ErrorEventId == errorEventId, cancellationToken)
            ?? throw new InvalidOperationException("سجل الخطأ غير موجود.");

        errorEvent.Status = status;
        errorEvent.ResolutionNote = string.IsNullOrWhiteSpace(resolutionNote)
            ? null
            : resolutionNote.Trim();
        errorEvent.ResolvedAt = status == "Resolved" ? DateTime.UtcNow : null;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordAsync(
        Exception exception,
        string source,
        CancellationToken cancellationToken = default)
    {
        var errorCode = GetErrorCode(exception);

        try
        {
            await using var db =
                await dbContextFactory.CreateDbContextAsync(cancellationToken);

            var exists = await db.ErrorDefinitions
                .AnyAsync(item => item.ErrorCode == errorCode, cancellationToken);
            if (!exists)
            {
                errorCode = "REPORT_UNEXPECTED_ERROR";
            }

            db.ErrorEvents.Add(new ErrorEvent
            {
                ErrorCode = errorCode,
                OccurredAt = DateTime.UtcNow,
                TechnicalMessage = Limit(exception.Message, 2000) ?? string.Empty,
                TechnicalDetails = Limit(exception.StackTrace, 12000),
                Source = Limit(source, 200),
                IsActive = true
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception loggingException)
        {
            logger.LogError(
                loggingException,
                "Could not persist error from {Source}. Original error: {OriginalError}",
                source,
                exception.Message);
        }
    }

    public async Task<string> RecordAndGetUserMessageAsync(
        Exception exception,
        string source,
        CancellationToken cancellationToken = default)
    {
        var errorCode = GetErrorCode(exception);

        try
        {
            await using var db =
                await dbContextFactory.CreateDbContextAsync(cancellationToken);

            var definition = await db.ErrorDefinitions
                .AsNoTracking()
                .SingleOrDefaultAsync(item =>
                    item.ErrorCode == errorCode && item.IsActive,
                    cancellationToken);

            if (definition is null)
            {
                errorCode = "REPORT_UNEXPECTED_ERROR";
                definition = await db.ErrorDefinitions
                    .AsNoTracking()
                    .SingleOrDefaultAsync(item =>
                        item.ErrorCode == errorCode && item.IsActive,
                        cancellationToken);
            }

            db.ErrorEvents.Add(new ErrorEvent
            {
                ErrorCode = errorCode,
                OccurredAt = DateTime.UtcNow,
                TechnicalMessage = Limit(exception.Message, 2000) ?? string.Empty,
                TechnicalDetails = Limit(exception.StackTrace, 12000),
                Source = Limit(source, 200),
                IsActive = true
            });
            await db.SaveChangesAsync(cancellationToken);

            return string.IsNullOrWhiteSpace(definition?.UserMessage)
                ? SafeFallbackMessage
                : definition.UserMessage;
        }
        catch (Exception loggingException)
        {
            logger.LogError(
                loggingException,
                "Could not persist report error {ErrorCode}. Original error: {OriginalError}",
                errorCode,
                exception.Message);
            return SafeFallbackMessage;
        }
    }

    private static string GetErrorCode(Exception exception)
    {
        if (exception is InvalidOperationException
            && (exception.Message.StartsWith(
                    "RELATION_NOT_CONFIGURED:", StringComparison.OrdinalIgnoreCase)
                || exception.Message.StartsWith(
                    "RELATION_INCOMPLETE:", StringComparison.OrdinalIgnoreCase)))
        {
            return "REPORT_RELATION_NOT_CONFIGURED";
        }

        if (exception is InvalidOperationException
            && exception.Message.StartsWith(
                "Table is not allowed:", StringComparison.OrdinalIgnoreCase))
        {
            return "REPORT_TABLE_NOT_AVAILABLE";
        }

        return "REPORT_UNEXPECTED_ERROR";
    }

    private static string? Limit(string? value, int maxLength) =>
        string.IsNullOrEmpty(value) || value.Length <= maxLength
            ? value
            : value[..maxLength];
}
