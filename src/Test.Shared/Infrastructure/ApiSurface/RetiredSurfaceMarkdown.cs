namespace Test.Shared.Infrastructure.ApiSurface
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Text;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;

    /// <summary>
    /// Renders the list of removed names in docs/UPGRADING.md from the removal list that the product answers from, so a
    /// removal notice, which links to that document, always finds its name there.
    /// </summary>
    public static class RetiredSurfaceMarkdown
    {
        /// <summary>File that holds the list.</summary>
        public const string FileName = "UPGRADING.md";

        private const string _Begin = "<!-- BEGIN GENERATED: removed names (scripts/common/generate-api-surface.sh) -->";
        private const string _End = "<!-- END GENERATED: removed names -->";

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
            if (begin < 0 || end < begin) throw new InvalidDataException(FileName + " has no markers for the removed names.");
            return text.Substring(0, begin + _Begin.Length) + "\n\n" + Render() + text.Substring(end);
        }

        /// <summary>
        /// The table row of one entry.
        /// </summary>
        /// <param name="entry">Removed name.</param>
        /// <returns>The row, without a line ending.</returns>
        /// <exception cref="ArgumentNullException">Thrown when entry is null.</exception>
        public static string Row(RetiredSurfaceEntry entry)
        {
            ArgumentNullException.ThrowIfNull(entry);
            return "| `" + entry.Name + "` | " + entry.Replacement.Replace("|", "\\|") + " | " + entry.RetiredIn + " |";
        }

        private static string Render()
        {
            StringBuilder text = new StringBuilder();
            foreach (IGrouping<RetiredSurfaceKindEnum, RetiredSurfaceEntry> kind in RetiredSurface.Entries.Where(e => e.InEffect).GroupBy(e => e.Kind).OrderBy(g => g.Key))
            {
                text.Append("**").Append(Heading(kind.Key)).Append("**\n\n| Removed | What to use | Removed in |\n|---|---|---|\n");
                foreach (RetiredSurfaceEntry entry in kind.OrderBy(e => e.Name, StringComparer.Ordinal)) text.Append(Row(entry)).Append('\n');
                text.Append('\n');
            }

            return text.ToString();
        }

        private static string Heading(RetiredSurfaceKindEnum kind)
        {
            switch (kind)
            {
                case RetiredSurfaceKindEnum.Route: return "REST routes";
                case RetiredSurfaceKindEnum.Tool: return "MCP tools";
                case RetiredSurfaceKindEnum.WebSocketCommand: return "WebSocket commands";
                case RetiredSurfaceKindEnum.CliCommand: return "CLI commands and options";
                case RetiredSurfaceKindEnum.Event: return "WebSocket events";
                case RetiredSurfaceKindEnum.Field: return "Fields, arguments and values";
                case RetiredSurfaceKindEnum.Setting: return "Settings";
                case RetiredSurfaceKindEnum.SdkMember: return ".NET SDK";
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, "No heading for this kind.");
            }
        }
    }
}
