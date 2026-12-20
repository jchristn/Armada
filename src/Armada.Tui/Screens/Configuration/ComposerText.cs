namespace Armada.Tui.Screens.Configuration
{
    using System;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The words of the pipeline composer. English catalog keys, the same as the dashboard's.
    /// </summary>
    public static class ComposerText
    {
        /// <summary>
        /// What is wrong, in words a person can act on.
        /// </summary>
        /// <param name="rule">Rule of the composition policy.</param>
        /// <returns>Catalog key.</returns>
        public static string Rule(PipelineCompositionRuleEnum rule)
        {
            switch (rule)
            {
                case PipelineCompositionRuleEnum.Empty: return "Add at least one step.";
                case PipelineCompositionRuleEnum.TooManyStages: return "A pipeline has at most 12 steps. Remove some.";
                case PipelineCompositionRuleEnum.NoVerifierBeforeLanding: return "Nobody checks this work before it lands. Add a step with the duty Judge after it, done by somebody else.";
                case PipelineCompositionRuleEnum.VerifierNotIndependent: return "This step checks work that the same employee did. Choose another employee.";
                case PipelineCompositionRuleEnum.DutyRepeats: return "This duty was done in an earlier step already, and nothing in between gives it new work.";
                case PipelineCompositionRuleEnum.DutyUnreachable: return "No employee that works now can do this step. Choose another employee or duty.";
                default: return "This duty is not done in a pipeline. Choose another one.";
            }
        }

        /// <summary>
        /// How a suggested pipeline did before.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="suggestion">Suggestion.</param>
        /// <returns>Translated sentence.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Record(ITextLocalizer loc, PipelineSuggestion suggestion)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(suggestion);
            if (suggestion.SimilarVoyages > 0) return loc.T("Similar work: {{completed}} of {{voyages}} done", LocalizationArgs.Of("completed", suggestion.SimilarCompleted, "voyages", suggestion.SimilarVoyages));
            if (suggestion.Voyages > 0) return loc.T("Other work: {{completed}} of {{voyages}} done", LocalizationArgs.Of("completed", suggestion.Completed, "voyages", suggestion.Voyages));
            return loc.T("It has no record yet.");
        }
    }
}
