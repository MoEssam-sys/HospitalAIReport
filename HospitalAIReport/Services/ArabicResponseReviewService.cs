using System.Text.Json;

namespace HospitalAIReport.Services;

public sealed record ArabicResponseReview(string Decision, string Message);

public sealed class ArabicResponseReviewService(IAIService aiService)
{
    private static readonly JsonElement ReviewResponseFormat =
        JsonSerializer.Deserialize<JsonElement>("""
            {
              "type": "json_schema",
              "json_schema": {
                "name": "arabic_response_review",
                "strict": true,
                "schema": {
                  "type": "object",
                  "properties": {
                    "decision": {
                      "type": "string",
                      "enum": ["send", "rewrite", "regenerate_report"]
                    },
                    "message": { "type": "string" }
                  },
                  "required": ["decision", "message"],
                  "additionalProperties": false
                }
              }
            }
            """);

    private const string SystemPrompt = """
        You are the final Arabic response reviewer for a hospital reporting assistant.
        Review the conversation context and the assistant's draft before it is shown.

        Return exactly one JSON object using the supplied schema.

        Decision rules:
        - send: the draft is an appropriate user-facing answer, clarification, status,
          refusal, or error message. Its wording is already clear and natural. You may
          make only small wording improvements.
        - rewrite: the draft's user-facing intent is appropriate, but its wording is
          confusing, unnatural, repetitive, too formal, or exposes technical details.
          Rewrite it in clear, natural Arabic without changing its intent.
        - regenerate_report: use this only when the draft is trying to ask an unnecessary
          question even though the user supplied enough information to produce the
          requested report. Set message to an empty string so report generation can run
          again. Do not use this decision for a clear status, refusal, or error message.

        Context rules:
        - Read the full conversation before deciding. Never ask again for information
          already supplied by the user.
        - A single named year means the full calendar year. Two boundary years such as
          2025 to 2026 mean both complete years, inclusively. Do not ask for day/month.
        - If the request is missing one boundary of a date range, ask only for that
          missing boundary.
        - If a report request genuinely lacks a required period, a short question about
          the missing period is appropriate. Do not ask for report details the user has
          already stated, such as all clinics or a specific clinic.
        - Use simple, natural Arabic suitable for a nontechnical hospital user.
        - Do not mention SQL, tables, columns, schemas, aliases, providers, or developer
          terminology. Do not add facts, assumptions, or a new business question.
        - For send and rewrite, message must contain only what the assistant should say
          to the user. For regenerate_report, message must be empty.
        """;

    public async Task<ArabicResponseReview> ReviewAsync(
        string conversation,
        string draft,
        CancellationToken cancellationToken = default)
    {
        var prompt = $"""
            CONVERSATION:
            {conversation}

            ASSISTANT DRAFT:
            {draft}
            """;

        var response = await aiService.AskAsync(
            prompt,
            SystemPrompt,
            ReviewResponseFormat);

        using var document = JsonDocument.Parse(response);
        var root = document.RootElement;
        var decision = root.GetProperty("decision").GetString() ?? string.Empty;
        var message = root.GetProperty("message").GetString() ?? string.Empty;

        if (decision is not ("send" or "rewrite" or "regenerate_report"))
        {
            throw new InvalidOperationException(
                "The Arabic response reviewer returned an unsupported decision.");
        }

        if (decision == "regenerate_report" && message.Length != 0)
        {
            throw new InvalidOperationException(
                "The reviewer must not send a message when requesting report regeneration.");
        }

        if (decision is "send" or "rewrite" && string.IsNullOrWhiteSpace(message))
        {
            throw new InvalidOperationException(
                "The Arabic response reviewer returned an empty user message.");
        }

        return new ArabicResponseReview(decision, message);
    }
}
