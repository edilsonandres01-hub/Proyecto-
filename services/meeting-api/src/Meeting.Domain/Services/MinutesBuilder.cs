using System.Text;
using System.Text.Json;
using Meeting.Domain.Entities;

namespace Meeting.Domain.Services;

public static class MinutesBuilder
{
    public static NoteDocument Build(MeetingSession meeting, IReadOnlyList<Insight> insights)
    {
        var decisions = insights.Where(i => i.Type is InsightType.Decision or InsightType.Agreement).ToList();
        var tasks = insights.Where(i => i.Type == InsightType.Task).ToList();
        var risks = insights.Where(i => i.Type == InsightType.Risk).ToList();
        var dates = insights.Where(i => i.Type == InsightType.Date).ToList();
        var questions = insights.Where(i => i.Type == InsightType.DirectedQuestion).ToList();

        var md = new StringBuilder();
        md.AppendLine("# Resumen ejecutivo");
        md.AppendLine();
        md.AppendLine($"**Reunión:** {meeting.Title}");
        md.AppendLine($"**Plataforma:** {meeting.Platform}");
        md.AppendLine($"**Estado:** {meeting.Status}");
        md.AppendLine();
        md.AppendLine("## Decisiones");
        md.AppendLine();
        AppendBullets(md, decisions);
        md.AppendLine();
        md.AppendLine("## Tareas");
        md.AppendLine();
        if (tasks.Count == 0) md.AppendLine("- (ninguna detectada)");
        else
        {
            foreach (var t in tasks)
            {
                var who = string.IsNullOrWhiteSpace(t.Assignee) ? "Sin asignar" : t.Assignee;
                var due = string.IsNullOrWhiteSpace(t.DueDateHint) ? "" : $" ({t.DueDateHint})";
                md.AppendLine($"- {who}: {t.Summary}{due}");
            }
        }

        md.AppendLine();
        md.AppendLine("## Fechas límite");
        md.AppendLine();
        AppendBullets(md, dates);
        md.AppendLine();
        md.AppendLine("## Riesgos");
        md.AppendLine();
        AppendBullets(md, risks);
        md.AppendLine();
        md.AppendLine("## Compromisos / preguntas abiertas");
        md.AppendLine();
        AppendBullets(md, questions);

        var payload = new
        {
            meetingId = meeting.Id,
            title = meeting.Title,
            decisions = decisions.Select(Map),
            tasks = tasks.Select(Map),
            risks = risks.Select(Map),
            dates = dates.Select(Map),
            questions = questions.Select(Map)
        };

        return new NoteDocument
        {
            MeetingId = meeting.Id,
            Markdown = md.ToString(),
            JsonPayload = JsonSerializer.Serialize(payload),
            Version = meeting.Notes.Count + 1
        };
    }

    private static void AppendBullets(StringBuilder md, List<Insight> items)
    {
        if (items.Count == 0)
        {
            md.AppendLine("- (ninguna detectada)");
            return;
        }

        foreach (var i in items) md.AppendLine($"- {i.Summary}");
    }

    private static object Map(Insight i) => new
    {
        i.Id,
        type = i.Type.ToString(),
        i.Topic,
        i.Summary,
        i.Assignee,
        i.DueDateHint,
        i.Priority
    };
}
