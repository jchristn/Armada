namespace Test.Shared.Infrastructure.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;

    /// <summary>
    /// Renders docs/REMOVED_IN_2.0.md from <see cref="RetiredSurface"/>.
    /// </summary>
    public static class RemovedNamesMarkdown
    {
        /// <summary>
        /// File name of the page.
        /// </summary>
        public const string FileName = "REMOVED_IN_2.0.md";

        /// <summary>
        /// Render the page.
        /// </summary>
        /// <returns>Markdown with LF line endings.</returns>
        public static string Render()
        {
            RetiredSurfaceKindEnum[] kinds = new[]
            {
                RetiredSurfaceKindEnum.Route, RetiredSurfaceKindEnum.Field, RetiredSurfaceKindEnum.Tool, RetiredSurfaceKindEnum.WebSocketCommand,
                RetiredSurfaceKindEnum.Event, RetiredSurfaceKindEnum.CliCommand, RetiredSurfaceKindEnum.Setting, RetiredSurfaceKindEnum.SdkMember
            };
            StringBuilder sb = new StringBuilder();
            sb.Append("# Names removed in 2.0.0\n\n");
            sb.Append("Every public name of 1.x that a 2.0.0 Admiral, CLI or client no longer has, and what to use in its place. Search this page for\n");
            sb.Append("the name that your script or program uses. [UPGRADING.md](UPGRADING.md#changes-to-act-on-when-coming-to-200) explains the\n");
            sb.Append("changes behind the names and the order in which to make them.\n\n");
            sb.Append("This page is generated from `src/Armada.Core/ApiSurface/RetiredSurface.cs` by `scripts/common/generate-api-surface.sh`.\n");
            sb.Append("`Docs.ApiReferences` fails when it is out of date.\n\n");
            sb.Append("| Kind | Names | What an old caller sees |\n|---|---|---|\n");
            foreach (RetiredSurfaceKindEnum kind in kinds)
                sb.Append("| [" + Title(kind) + "](#" + Title(kind).ToLowerInvariant().Replace(' ', '-') + ") | " + Of(kind).Count + " | " + Answer(kind) + " |\n");
            foreach (RetiredSurfaceKindEnum kind in kinds)
            {
                sb.Append("\n## " + Title(kind) + "\n\n| Removed | What to use |\n|---|---|\n");
                foreach (RetiredSurfaceEntry entry in Of(kind))
                    sb.Append("| `" + entry.Name + "` | " + Cell(entry.Replacement) + (entry.RetiredIn == "2.0.0" ? "" : " (removed in " + entry.RetiredIn + ")") + " |\n");
            }

            return sb.ToString();
        }

        private static List<RetiredSurfaceEntry> Of(RetiredSurfaceKindEnum kind)
        {
            return RetiredSurface.Entries.Where(e => e.InEffect && e.Kind == kind).OrderBy(e => Key(e), StringComparer.Ordinal).ToList();
        }

        private static string Key(RetiredSurfaceEntry entry)
        {
            int space = entry.Name.IndexOf(' ');
            return entry.Kind == RetiredSurfaceKindEnum.Route && space > 0 ? entry.Name.Substring(space + 1) + " " + entry.Name.Substring(0, space) : entry.Name;
        }

        private static string Title(RetiredSurfaceKindEnum kind)
        {
            return kind switch
            {
                RetiredSurfaceKindEnum.Route => "REST routes",
                RetiredSurfaceKindEnum.Field => "Fields and arguments",
                RetiredSurfaceKindEnum.Tool => "MCP tools",
                RetiredSurfaceKindEnum.WebSocketCommand => "WebSocket commands",
                RetiredSurfaceKindEnum.Event => "Events",
                RetiredSurfaceKindEnum.CliCommand => "CLI commands and options",
                RetiredSurfaceKindEnum.Setting => "Settings",
                RetiredSurfaceKindEnum.SdkMember => "SDK members",
                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "No title for this kind.")
            };
        }

        private static string Answer(RetiredSurfaceKindEnum kind)
        {
            return kind switch
            {
                RetiredSurfaceKindEnum.Route => "`410` with the code `Removed` and the replacement",
                RetiredSurfaceKindEnum.Field => "The code `Removed` for an MCP argument, a page number, a persona name and an auto-approve switch (`400` over REST). Another member of a REST body is ignored, as every unknown one is. A field of an answer is absent",
                RetiredSurfaceKindEnum.Tool => "An error result with the code `Removed` and the replacement",
                RetiredSurfaceKindEnum.WebSocketCommand => "`command.error` with the code `Removed` and the replacement",
                RetiredSurfaceKindEnum.Event => "Nothing: an event of that name never arrives",
                RetiredSurfaceKindEnum.CliCommand => "The replacement on standard error, and a non-zero exit code",
                RetiredSurfaceKindEnum.Setting => "`armada config set` prints the notice. In `settings.json` the key is moved or ignored",
                _ => "A compile error, or a missing attribute in Python"
            };
        }

        private static string Cell(string text)
        {
            string cell = text.Replace("|", "\\|").Replace("<", "&lt;");
            return Char.ToUpperInvariant(cell[0]) == cell[0] || !cell.StartsWith("nothing", StringComparison.Ordinal) ? cell : "Nothing" + cell.Substring("nothing".Length);
        }
    }
}
