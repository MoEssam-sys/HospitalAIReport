using HospitalAIReport.Models;

namespace HospitalAIReport.Services;

public interface IAIService
{
    Task<string> AskAsync(
        string prompt,
        string? systemPrompt = null,
        object? responseFormat = null,
        IReadOnlyList<AIChatMessage>? history = null
    );
}