using System.Text.RegularExpressions;
using Meeting.Domain.Entities;

namespace Meeting.Domain.Services;

/// <summary>
/// Deterministic insight extraction (deep module). LLM enrichment plugs in at Application layer.
/// </summary>
public static partial class InsightHeuristics
{
    public static IReadOnlyList<Insight> Extract(Guid meetingId, string text, Guid? utteranceId = null, string? speaker = null)
    {
        var insights = new List<Insight>();
        foreach (var sentence in SplitSentences(text))
        {
            if (DirectedQuestionRegex().IsMatch(sentence))
            {
                var m = DirectedQuestionRegex().Match(sentence);
                insights.Add(new Insight
                {
                    MeetingId = meetingId,
                    Type = InsightType.DirectedQuestion,
                    Priority = InsightPriority.Immediate,
                    Assignee = m.Groups["name"].Success ? m.Groups["name"].Value : null,
                    Topic = GuessTopic(sentence),
                    Summary = sentence.Trim(),
                    Evidence = sentence.Trim(),
                    ResponseTimeHint = "inmediato",
                    SourceUtteranceId = utteranceId
                });
                continue;
            }

            if (DecisionRegex().IsMatch(sentence))
            {
                insights.Add(Make(meetingId, InsightType.Decision, InsightPriority.High, sentence, utteranceId));
            }
            else if (TaskRegex().IsMatch(sentence))
            {
                var insight = Make(meetingId, InsightType.Task, InsightPriority.High, sentence, utteranceId);
                insight.Assignee = ExtractName(sentence) ?? speaker;
                insight.DueDateHint = ExtractDateHint(sentence);
                insights.Add(insight);
            }
            else if (RiskRegex().IsMatch(sentence))
            {
                insights.Add(Make(meetingId, InsightType.Risk, InsightPriority.High, sentence, utteranceId));
            }
            else if (AgreementRegex().IsMatch(sentence))
            {
                insights.Add(Make(meetingId, InsightType.Agreement, InsightPriority.Medium, sentence, utteranceId));
            }
            else if (DateRegex().IsMatch(sentence))
            {
                var insight = Make(meetingId, InsightType.Date, InsightPriority.Medium, sentence, utteranceId);
                insight.DueDateHint = ExtractDateHint(sentence);
                insights.Add(insight);
            }
        }

        return insights;
    }

    public static bool IsDirectedAt(Insight insight, Participant self)
    {
        if (insight.Type != InsightType.DirectedQuestion) return false;
        if (string.IsNullOrWhiteSpace(insight.Assignee)) return false;
        var target = insight.Assignee.Trim();
        if (self.DisplayName.Contains(target, StringComparison.OrdinalIgnoreCase)) return true;
        if (target.Contains(self.DisplayName, StringComparison.OrdinalIgnoreCase)) return true;
        return self.Aliases.Any(a => a.Contains(target, StringComparison.OrdinalIgnoreCase)
                                     || target.Contains(a, StringComparison.OrdinalIgnoreCase));
    }

    private static Insight Make(Guid meetingId, InsightType type, InsightPriority priority, string sentence, Guid? utteranceId) =>
        new()
        {
            MeetingId = meetingId,
            Type = type,
            Priority = priority,
            Topic = GuessTopic(sentence),
            Summary = sentence.Trim(),
            Evidence = sentence.Trim(),
            SourceUtteranceId = utteranceId
        };

    private static IEnumerable<string> SplitSentences(string text) =>
        SentenceSplitRegex().Split(text)
            .Select(s => s.Trim())
            .Where(s => s.Length > 8);

    private static string GuessTopic(string sentence)
    {
        if (sentence.Contains("QA", StringComparison.OrdinalIgnoreCase)) return "QA";
        if (sentence.Contains("despliegue", StringComparison.OrdinalIgnoreCase)
            || sentence.Contains("deploy", StringComparison.OrdinalIgnoreCase)) return "Despliegue";
        if (sentence.Contains("presupuesto", StringComparison.OrdinalIgnoreCase)) return "Presupuesto";
        if (sentence.Contains("piloto", StringComparison.OrdinalIgnoreCase)) return "Piloto";
        return "General";
    }

    private static string? ExtractName(string sentence)
    {
        var m = NameTaskRegex().Match(sentence);
        return m.Success ? m.Groups["name"].Value : null;
    }

    private static string? ExtractDateHint(string sentence)
    {
        var m = DateRegex().Match(sentence);
        return m.Success ? m.Value : null;
    }

    [GeneratedRegex(@"(?<=[.!?\n])\s+")]
    private static partial Regex SentenceSplitRegex();

    [GeneratedRegex(@"\b(?<name>[A-ZÁÉÍÓÚÑ][\p{L}]+)\b[,:]?\s+(?:¿|.*?¿).+\?", RegexOptions.IgnoreCase)]
    private static partial Regex DirectedQuestionRegex();

    [GeneratedRegex(@"\b(decidimos|se acord[oó]|acordamos|aprobamos|qued[oó] acordado)\b", RegexOptions.IgnoreCase)]
    private static partial Regex DecisionRegex();

    [GeneratedRegex(@"\b(se compromete|me encargo|hay que|debe(?:mos)?|acción|terminar|entregar)\b", RegexOptions.IgnoreCase)]
    private static partial Regex TaskRegex();

    [GeneratedRegex(@"\b(riesgo|blocker|bloqueante|si .+ retras|preocupa)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RiskRegex();

    [GeneratedRegex(@"\b(compromiso|nos comprometemos|quedamos en)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AgreementRegex();

    [GeneratedRegex(@"\b(lunes|martes|miércoles|miercoles|jueves|viernes|sábado|sabado|domingo|próxim[ao]\s+\w+|antes del\s+\w+|\d{1,2}/\d{1,2})\b", RegexOptions.IgnoreCase)]
    private static partial Regex DateRegex();

    [GeneratedRegex(@"\b(?<name>[A-ZÁÉÍÓÚÑ][\p{L}]+)\s*:\s*", RegexOptions.IgnoreCase)]
    private static partial Regex NameTaskRegex();
}
