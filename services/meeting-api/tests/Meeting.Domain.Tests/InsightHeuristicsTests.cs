using FluentAssertions;
using Meeting.Domain.Entities;
using Meeting.Domain.Services;

namespace Meeting.Domain.Tests;

public class InsightHeuristicsTests
{
    [Fact]
    public void Extracts_directed_question_for_Andres()
    {
        var text = "Andrés, ¿cuándo estará listo el módulo de QA?";
        var insights = InsightHeuristics.Extract(Guid.NewGuid(), text);
        insights.Should().Contain(i =>
            i.Type == InsightType.DirectedQuestion &&
            i.Assignee != null &&
            i.Assignee.Contains("Andrés", StringComparison.OrdinalIgnoreCase) &&
            i.Priority == InsightPriority.Immediate);
    }

    [Fact]
    public void Extracts_decision_task_and_risk()
    {
        var text = """
            Decidimos lanzar el piloto.
            María se compromete a enviar la lista antes del miércoles.
            Riesgo: si falla el micrófono, usamos demo.
            """;
        var insights = InsightHeuristics.Extract(Guid.NewGuid(), text);
        insights.Select(i => i.Type).Should().Contain(new[]
        {
            InsightType.Decision, InsightType.Task, InsightType.Risk
        });
    }

    [Fact]
    public void Matches_directed_question_to_self_aliases()
    {
        var meetingId = Guid.NewGuid();
        var insight = InsightHeuristics.Extract(meetingId, "Andrés, ¿cuándo estará listo el despliegue?").First();
        var self = new Participant
        {
            DisplayName = "Andres Pocock",
            IsSelf = true,
            Aliases = ["Andrés", "Andi"]
        };
        InsightHeuristics.IsDirectedAt(insight, self).Should().BeTrue();
    }

    [Fact]
    public void MinutesBuilder_includes_sections()
    {
        var meeting = new MeetingSession { Title = "Sync" };
        var insights = InsightHeuristics.Extract(meeting.Id, "Decidimos aprobar el despliegue QA. Riesgo: falta validación.");
        var doc = MinutesBuilder.Build(meeting, insights);
        doc.Markdown.Should().Contain("# Resumen ejecutivo");
        doc.Markdown.Should().Contain("## Decisiones");
        doc.Markdown.Should().Contain("## Riesgos");
    }
}
