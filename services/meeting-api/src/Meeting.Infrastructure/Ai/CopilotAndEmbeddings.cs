using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Meeting.Application.Abstractions;
using Meeting.Contracts.Dtos;
using Meeting.Contracts.Events;
using Meeting.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Meeting.Infrastructure.Ai;

public sealed class ExtractiveAnswerCopilot(IMemoryRepository memory, IChatModel chat, ILogger<ExtractiveAnswerCopilot> log)
    : IAnswerCopilot
{
    public async Task<AskResponse> SuggestAsync(MeetingSession meeting, string question, CancellationToken ct = default)
    {
        var transcript = string.Join('\n', meeting.Utterances.Where(u => u.IsFinal).Select(u =>
            u.SpeakerLabel is null ? u.Text : $"{u.SpeakerLabel}: {u.Text}"));
        var memoryHits = await memory.SearchAsync(meeting.TenantId, question, 5, ct);
        var answers = RankLocal(question, transcript, meeting.Insights, memoryHits);

        // Optional LLM polish when configured
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("OPENAI_API_KEY"))
            && answers.Count > 0)
        {
            try
            {
                var polished = await chat.CompleteAsync(
                    "Eres un copiloto de reuniones. Devuelve SOLO JSON array de {text,tone,confidence} (2-4 items).",
                    $"Pregunta: {question}\nTranscript:\n{transcript}\nMemoria:\n{string.Join('\n', memoryHits.Select(m => m.Title + ": " + m.Content))}\nBorrador:\n{string.Join('\n', answers.Select(a => a.Text))}",
                    ct);
                var parsed = TryParseAnswers(polished);
                if (parsed.Count > 0) answers = parsed;
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "LLM polish skipped");
            }
        }

        return new AskResponse(question, answers);
    }

    private static List<AnswerOptionDto> RankLocal(
        string question,
        string transcript,
        List<Insight> insights,
        IReadOnlyList<MemoryItem> memory)
    {
        var tokens = Tokenize(question);
        var sentences = transcript.Split(['\n', '.', '?'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var ranked = sentences
            .Select(s => (s, score: Score(tokens, s)))
            .Where(x => x.score > 0)
            .OrderByDescending(x => x.score)
            .ToList();

        var answers = new List<AnswerOptionDto>();
        if (ranked.Count > 0)
        {
            answers.Add(new AnswerOptionDto(Guid.NewGuid().ToString("N"),
                $"Según lo dicho en la reunión: {ranked[0].s}",
                Math.Min(0.95, 0.55 + ranked[0].score * 0.4),
                "direct",
                [ranked[0].s]));
        }

        if (ranked.Count > 1)
        {
            answers.Add(new AnswerOptionDto(Guid.NewGuid().ToString("N"),
                $"También se mencionó: {ranked[1].s}",
                Math.Min(0.85, 0.4 + ranked[1].score * 0.4),
                "cautious",
                [ranked[1].s]));
        }

        var related = insights.FirstOrDefault(i => Score(tokens, i.Summary) > 0.2);
        if (related is not null)
        {
            answers.Add(new AnswerOptionDto(Guid.NewGuid().ToString("N"),
                $"Nota clave ({related.Type}): {related.Summary}",
                0.8,
                "cautious",
                [related.Evidence]));
        }

        var mem = memory.FirstOrDefault();
        if (mem is not null)
        {
            answers.Add(new AnswerOptionDto(Guid.NewGuid().ToString("N"),
                $"Desde memoria enterprise ({mem.Kind}: {mem.Title}): {Trim(mem.Content, 180)}",
                0.72,
                "cautious",
                [mem.Title]));
        }

        answers.Add(new AnswerOptionDto(Guid.NewGuid().ToString("N"),
            "Eso aún no quedó explícito en la transcripción; conviene confirmarlo en voz alta con el equipo.",
            ranked.Count > 0 ? 0.35 : 0.7,
            "clarify",
            Array.Empty<string>()));

        return answers
            .GroupBy(a => a.Text)
            .Select(g => g.First())
            .OrderByDescending(a => a.Confidence)
            .Take(4)
            .ToList();
    }

    private static List<AnswerOptionDto> TryParseAnswers(string json)
    {
        try
        {
            var start = json.IndexOf('[');
            var end = json.LastIndexOf(']');
            if (start < 0 || end <= start) return [];
            using var doc = JsonDocument.Parse(json[start..(end + 1)]);
            var list = new List<AnswerOptionDto>();
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                var text = el.GetProperty("text").GetString() ?? "";
                var tone = el.TryGetProperty("tone", out var t) ? t.GetString() ?? "cautious" : "cautious";
                var conf = el.TryGetProperty("confidence", out var c) ? c.GetDouble() : 0.6;
                list.Add(new AnswerOptionDto(Guid.NewGuid().ToString("N"), text, conf, tone, Array.Empty<string>()));
            }

            return list;
        }
        catch
        {
            return [];
        }
    }

    private static string[] Tokenize(string q) =>
        q.ToLowerInvariant()
            .Split([' ', ',', '.', '?', '¿', '!', ';', ':'], StringSplitOptions.RemoveEmptyEntries)
            .Where(t => t.Length > 2)
            .ToArray();

    private static double Score(string[] tokens, string sentence)
    {
        if (tokens.Length == 0) return 0;
        var hay = sentence.ToLowerInvariant();
        var hits = tokens.Count(t => hay.Contains(t));
        var score = hits / (double)tokens.Length;
        if (hay.Contains('¿') || hay.Contains('?')) score *= 0.55;
        if (hay.Contains("aprobado") || hay.Contains("mil") || hay.Contains("viernes") || hay.Contains("decidimos"))
            score = Math.Min(1, score * 1.25);
        return score;
    }

    private static string Trim(string s, int n) => s.Length <= n ? s : s[..n] + "…";
}

public sealed class OpenAiCompatibleChatModel(IHttpClientFactory httpClientFactory, ILogger<OpenAiCompatibleChatModel> log)
    : IChatModel
{
    public async Task<string> CompleteAsync(string system, string user, CancellationToken ct = default)
    {
        var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrWhiteSpace(key)) return string.Empty;
        var baseUrl = Environment.GetEnvironmentVariable("OPENAI_BASE_URL") ?? "https://api.openai.com/v1";
        var model = Environment.GetEnvironmentVariable("OPENAI_MODEL") ?? "gpt-4o-mini";
        var client = httpClientFactory.CreateClient("openai");
        var payload = JsonSerializer.Serialize(new
        {
            model,
            messages = new object[]
            {
                new { role = "system", content = system },
                new { role = "user", content = user }
            },
            temperature = 0.2
        });
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/chat/completions")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json")
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        var res = await client.SendAsync(req, ct);
        var json = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            log.LogWarning("Chat model error {Status}", res.StatusCode);
            return string.Empty;
        }

        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()
               ?? string.Empty;
    }
}

public sealed class HashEmbeddingService : IEmbeddingService
{
    public Task<float[]> EmbedAsync(string text, CancellationToken ct = default)
    {
        // Deterministic pseudo-embedding for local/dev; replace with real model in prod.
        var vec = new float[64];
        var bytes = Encoding.UTF8.GetBytes(text.ToLowerInvariant());
        for (var i = 0; i < bytes.Length; i++)
            vec[i % vec.Length] += (bytes[i] % 31) / 31f;
        var norm = MathF.Sqrt(vec.Sum(v => v * v)) + 1e-6f;
        for (var i = 0; i < vec.Length; i++) vec[i] /= norm;
        return Task.FromResult(vec);
    }
}
