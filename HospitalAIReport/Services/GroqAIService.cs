using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HospitalAIReport.Models;

namespace HospitalAIReport.Services;

public class GroqAIService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public GroqAIService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;

        _apiKey = configuration["Groq:ApiKey"]
            ?? throw new InvalidOperationException(
                "Groq API Key is missing.");
    }

    public async Task<string> AskAsync( string prompt, string? systemPrompt = null, object? responseFormat = null, IReadOnlyList<AIChatMessage>? history = null)
    {
        var messages = new List<object>();

        // System instructions
        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            messages.Add(new
            {
                role = "system",
                content = systemPrompt
            });
        }

        // Previous conversation
        if (history != null)
        {
            foreach (var message in history)
            {
                messages.Add(new
                {
                    role = message.Role,
                    content = message.Content
                });
            }
        }

        // Current user request
        messages.Add(new
        {
            role = "user",
            content = prompt
        });

        var body = new Dictionary<string, object>
        {
            ["model"] = "openai/gpt-oss-20b",

            ["messages"] = messages,

            ["stream"] = false
        };

        if (responseFormat != null)
        {
            body["response_format"] = responseFormat;
        }

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "chat/completions"
        );

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _apiKey
            );

        request.Content = JsonContent.Create(body);

        using var response =
            await _httpClient.SendAsync(request);

        var json =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest
                && IsJsonValidationFailure(json))
            {
                throw new AIResponseValidationException();
            }

            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                var retryAfter = response.Headers.RetryAfter?.Delta;
                var waitText = retryAfter is null
                    ? "انتظر دقيقة ثم أعد المحاولة."
                    : $"انتظر نحو {(int)Math.Ceiling(retryAfter.Value.TotalSeconds)} ثانية ثم أعد المحاولة.";

                throw new InvalidOperationException(
                    $"وصلنا للحد المؤقت لطلبات Groq (HTTP 429). {waitText}");
            }

            if (response.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
            {
                throw new InvalidOperationException(
                    "Groq رفض الاتصال (HTTP 401/403). راجع إعداد مفتاح الخدمة وصلاحيته.");
            }

            throw new InvalidOperationException(
                $"تعذّر الحصول على رد من خدمة التقارير (HTTP {(int)response.StatusCode}). حاول لاحقًا.");
        }

        using var document = JsonDocument.Parse(json);

        var result = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        return result ?? string.Empty;
    }

    private static bool IsJsonValidationFailure(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("error", out var error)
                && error.ValueKind == JsonValueKind.Object
                && error.TryGetProperty("code", out var code)
                && code.ValueKind == JsonValueKind.String
                && code.ValueEquals("json_validate_failed");
        }
        catch (JsonException)
        {
            // An unreadable HTTP error is not evidence of a schema failure.
            return false;
        }
    }
}
