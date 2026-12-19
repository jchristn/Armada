namespace Test.Shared.Infrastructure.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// Renders the definitions of docs/INSIGHTS.md from the catalog that GET /api/v1/insights/definitions answers, so the
    /// document and the API say the same words.
    /// </summary>
    public static class InsightDefinitionMarkdown
    {
        /// <summary>File that holds the definitions.</summary>
        public const string FileName = "INSIGHTS.md";

        private const string _Begin = "<!-- BEGIN GENERATED: definitions (scripts/common/generate-api-surface.sh) -->";
        private const string _End = "<!-- END GENERATED: definitions -->";

        /// <summary>
        /// Replace the generated part of the document.
        /// </summary>
        /// <param name="document">Current text of the file.</param>
        /// <returns>New text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when document is null.</exception>
        /// <exception cref="InvalidDataException">Thrown when the markers are missing.</exception>
        public static string Apply(string document)
        {
            ArgumentNullException.ThrowIfNull(document);
            string text = document.Replace("\r\n", "\n");
            int begin = text.IndexOf(_Begin, StringComparison.Ordinal);
            int end = text.IndexOf(_End, StringComparison.Ordinal);
            if (begin < 0 || end < begin) throw new InvalidDataException(FileName + " has no markers for the generated definitions.");
            return text.Substring(0, begin + _Begin.Length) + "\n\n" + Render() + "\n" + text.Substring(end);
        }

        private static string Render()
        {
            StringBuilder sb = new StringBuilder("| Value | Definition | Divides | Kind | Filters |\n|---|---|---|---|---|\n");
            foreach (InsightDefinition definition in InsightsService.Definitions())
                sb.Append("| **" + definition.Name + "** `" + definition.Id + "` | " + definition.Text + " | " + Divides(definition) + " | " + definition.Kind + ", " + definition.Unit + " | " + Filters(definition.Filters) + " |\n");
            return sb.ToString();
        }

        private static string Divides(InsightDefinition definition)
        {
            if (definition.Denominator == null) return "-";
            return definition.Numerator + " by " + definition.Denominator.Substring(0, 1).ToLowerInvariant() + definition.Denominator.Substring(1);
        }

        private static string Filters(List<InsightDimensionEnum> filters)
        {
            return filters.Count == 0 ? "none" : String.Join(", ", filters.Select(f => f.ToString()));
        }
    }
}
