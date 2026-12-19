namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The fields of an employee definition, the retune class of each, and the diff of two definitions.
    /// </summary>
    public static class DefinitionDiff
    {
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };

        /// <summary>
        /// The fields a lock may name, in order.
        /// </summary>
        public static IReadOnlyList<string> Fields { get; } = new List<string>
        {
            "Description", "PromptTemplateName", "PromptTemplateContent", "Duties", "DefaultCaptainId", "CaptainPriorities", "Ladder", "SelectionStrategy",
            "PriorityAvailability", "PriorityExhaustion", "FirstResponseTimeoutMs", "StageBudgetMinutes", "OverrunAction", "TurnSettings", "Skills",
            "InputSchema", "ResultSchema", "OutputChecks", "StandingOrders"
        };

        /// <summary>
        /// The retune class of a field, or null for one no class covers.
        /// </summary>
        /// <param name="field">Field name.</param>
        /// <returns>The class.</returns>
        public static RetuneClassEnum? ClassOf(string field)
        {
            switch (field)
            {
                case "Description":
                case "PromptTemplateName":
                case "PromptTemplateContent": return RetuneClassEnum.Instructions;
                case "Duties":
                case "InputSchema":
                case "ResultSchema":
                case "OutputChecks": return RetuneClassEnum.Duties;
                case "TurnSettings": return RetuneClassEnum.WakeTuning;
                case "Skills": return RetuneClassEnum.Skills;
                case "StandingOrders": return RetuneClassEnum.StandingOrder;
                case "DefaultCaptainId":
                case "CaptainPriorities":
                case "Ladder":
                case "SelectionStrategy":
                case "PriorityAvailability":
                case "PriorityExhaustion":
                case "FirstResponseTimeoutMs":
                case "StageBudgetMinutes":
                case "OverrunAction": return RetuneClassEnum.Routing;
                default: return null;
            }
        }

        /// <summary>
        /// The fields that differ between two definitions.
        /// </summary>
        /// <param name="before">Definition before.</param>
        /// <param name="after">Definition after.</param>
        /// <returns>The changes, in field order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a definition is null.</exception>
        public static List<DefinitionChange> Compare(EmployeeDefinition before, EmployeeDefinition after)
        {
            ArgumentNullException.ThrowIfNull(before);
            ArgumentNullException.ThrowIfNull(after);
            List<DefinitionChange> changes = new List<DefinitionChange>();
            Add(changes, "Description", before.Description, after.Description);
            Add(changes, "PromptTemplateName", before.PromptTemplateName, after.PromptTemplateName);
            Add(changes, "PromptTemplateContent", before.PromptTemplateContent, after.PromptTemplateContent);
            Add(changes, "Duties", Text(before.Duties), Text(after.Duties));
            Add(changes, "DefaultCaptainId", before.DefaultCaptainId, after.DefaultCaptainId);
            Add(changes, "CaptainPriorities", Text(before.CaptainPriorities), Text(after.CaptainPriorities));
            Add(changes, "Ladder", Text(before.Ladder), Text(after.Ladder));
            Add(changes, "SelectionStrategy", before.SelectionStrategy?.ToString(), after.SelectionStrategy?.ToString());
            Add(changes, "PriorityAvailability", before.PriorityAvailability.ToString(), after.PriorityAvailability.ToString());
            Add(changes, "PriorityExhaustion", before.PriorityExhaustion.ToString(), after.PriorityExhaustion.ToString());
            Add(changes, "FirstResponseTimeoutMs", before.FirstResponseTimeoutMs?.ToString(), after.FirstResponseTimeoutMs?.ToString());
            Add(changes, "StageBudgetMinutes", before.StageBudgetMinutes?.ToString(), after.StageBudgetMinutes?.ToString());
            Add(changes, "OverrunAction", before.OverrunAction?.ToString(), after.OverrunAction?.ToString());
            Add(changes, "TurnSettings", Text(before.TurnSettings), Text(after.TurnSettings));
            Add(changes, "InputSchema", before.InputSchema, after.InputSchema);
            Add(changes, "ResultSchema", before.ResultSchema, after.ResultSchema);
            Add(changes, "OutputChecks", Text(before.OutputChecks), Text(after.OutputChecks));
            return changes;
        }

        /// <summary>
        /// Whether two definitions say the same thing. Instructions stored as a template of the employee's own compare by
        /// their text, whatever the template is called.
        /// </summary>
        /// <param name="a">One definition.</param>
        /// <param name="b">The other.</param>
        /// <returns>True when they match.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a definition is null.</exception>
        public static bool SameContent(EmployeeDefinition a, EmployeeDefinition b)
        {
            ArgumentNullException.ThrowIfNull(a);
            ArgumentNullException.ThrowIfNull(b);
            return Compare(a, b).All(c => c.Field == "PromptTemplateName" && a.PromptTemplateContent != null && String.Equals(a.PromptTemplateContent, b.PromptTemplateContent, StringComparison.Ordinal));
        }

        private static void Add(List<DefinitionChange> changes, string field, string? before, string? after)
        {
            if (String.Equals(before ?? "", after ?? "", StringComparison.Ordinal)) return;
            changes.Add(new DefinitionChange { Field = field, Class = ClassOf(field), Before = before, After = after });
        }

        private static string? Text<T>(T? value) where T : class
        {
            return value == null ? null : JsonSerializer.Serialize(value, _Json);
        }
    }
}
