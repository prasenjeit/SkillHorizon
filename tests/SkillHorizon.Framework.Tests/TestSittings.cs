extern alias LearningHost;

using System.Text.Json;

namespace SkillHorizon.Framework.Tests;

/// <summary>Shared rules for tests that sit an assessment, read from the product's own defaults.</summary>
public static class TestSittings
{
    /// <summary>How many answers a skill needs before it gets a level (AssessmentOptions.MinItems).</summary>
    public static int AnswersForALevel => new LearningHost::SkillHorizon.Learning.AssessmentOptions().Rules.MinItems;

    /// <summary>
    /// The id of the option with this label on the served question. The page answers by option id; it never
    /// learns an option's level, and a posted level is refused (ADR-016).
    /// </summary>
    public static Guid ChoiceId(JsonElement item, string label) =>
        item.GetProperty("choices").EnumerateArray()
            .Single(choice => choice.GetProperty("label").GetString() == label)
            .GetProperty("choiceId").GetGuid();
}
