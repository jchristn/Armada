namespace Test.Shared.Infrastructure.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Errors;

    /// <summary>
    /// Renders docs/ERRORS.md from <see cref="ErrorCodeRegistry"/>.
    /// </summary>
    public static class ErrorCodeMarkdown
    {
        /// <summary>
        /// File name of the page.
        /// </summary>
        public const string FileName = "ERRORS.md";

        /// <summary>
        /// Render the page.
        /// </summary>
        /// <returns>Markdown with LF line endings.</returns>
        public static string Render()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# Error codes\n\n");
            sb.Append("Every code that Armada sends when an act is refused or work waits, and what to do about it. Read the code in a program and\n");
            sb.Append("show the message to a person: messages change between releases, codes do not.\n\n");
            sb.Append("This page is generated from `src/Armada.Core/Errors/ErrorCodeRegistry.cs` by `scripts/common/generate-api-surface.sh`.\n");
            sb.Append("`Docs.ApiReferences` fails when it is out of date.\n\n");
            sb.Append("## Where the code is\n\n");
            sb.Append("There are three kinds of code. Each has its own field, and one answer can carry a category and a refusal together.\n\n");
            sb.Append("| Kind | REST | MCP | WebSocket | A2A |\n|---|---|---|---|---|\n");
            foreach (ErrorCodeKindEnum kind in Enum.GetValues<ErrorCodeKindEnum>())
            {
                sb.Append("| [" + Title(kind) + "](#" + Title(kind).ToLowerInvariant() + ") |");
                foreach (ErrorSurfaceEnum surface in new[] { ErrorSurfaceEnum.Rest, ErrorSurfaceEnum.Mcp, ErrorSurfaceEnum.WebSocket, ErrorSurfaceEnum.A2A })
                    sb.Append(" `" + ErrorCodeRegistry.FieldFor(kind, surface) + "` |");
                sb.Append('\n');
            }

            sb.Append("\nThe shape of a whole answer is in [REST_API.md](REST_API.md#error-responses), [MCP_API.md](MCP_API.md),\n");
            sb.Append("[WEBSOCKET_API.md](WEBSOCKET_API.md) and [A2A_API.md](A2A_API.md). Codes that only explain a result, such as why a captain was\n");
            sb.Append("chosen, are described with the route that returns them and are not listed here.\n");
            foreach (ErrorCodeKindEnum kind in Enum.GetValues<ErrorCodeKindEnum>())
            {
                List<ErrorCodeEntry> entries = ErrorCodeRegistry.Entries.Where(e => e.Kind == kind && e.PlannedBy == null).OrderBy(e => e.Code, StringComparer.Ordinal).ToList();
                sb.Append("\n## " + Title(kind) + "\n\n" + Intro(kind) + "\n\n| Code | When it is sent | What to do |\n|---|---|---|\n");
                foreach (ErrorCodeEntry entry in entries)
                    sb.Append("| `" + entry.Code + "` | " + Cell(entry.Meaning) + (entry.AlsoWait ? " Work that waits for the same reason carries this code too." : "") + " | " + Cell(entry.CallerAction) + " |\n");
            }

            return sb.ToString();
        }

        private static string Title(ErrorCodeKindEnum kind)
        {
            return kind switch { ErrorCodeKindEnum.Category => "Categories", ErrorCodeKindEnum.Refusal => "Refusals", _ => "Waits" };
        }

        private static string Intro(ErrorCodeKindEnum kind)
        {
            return kind switch
            {
                ErrorCodeKindEnum.Category => "The broad class of a failure, close to an HTTP status. Every failed call has one.",
                ErrorCodeKindEnum.Refusal => "The exact reason an act was refused. A program that can act on the reason reads this code before the category.",
                _ => "Why a mission or a voyage that was accepted has not started or finished yet. Nothing failed, and the work goes on when the\nreason is gone."
            };
        }

        private static string Cell(string text)
        {
            return text.Replace("|", "\\|").Replace("<", "&lt;");
        }
    }
}
