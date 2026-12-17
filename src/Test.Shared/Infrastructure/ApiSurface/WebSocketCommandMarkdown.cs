namespace Test.Shared.Infrastructure.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Renders the command reference of docs/WEBSOCKET_API.md from <see cref="WebSocketSurface"/> and the REST surface. The
    /// text stands between two markers; everything else in the file is written by hand.
    /// </summary>
    public static class WebSocketCommandMarkdown
    {
        #region Public-Members

        /// <summary>
        /// File that holds the reference.
        /// </summary>
        public const string FileName = "WEBSOCKET_API.md";

        /// <summary>
        /// Line before the generated text.
        /// </summary>
        public const string BeginMarker = "<!-- BEGIN GENERATED: commands (scripts/common/generate-api-surface.sh) -->";

        /// <summary>
        /// Line after the generated text.
        /// </summary>
        public const string EndMarker = "<!-- END GENERATED: commands -->";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Replace the generated part of the document.
        /// </summary>
        /// <param name="document">Current text of the file.</param>
        /// <param name="rest">REST routes of the surface.</param>
        /// <returns>New text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="InvalidDataException">Thrown when the markers are missing.</exception>
        public static string Apply(string document, IReadOnlyList<ApiRestRoute> rest)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (rest == null) throw new ArgumentNullException(nameof(rest));
            string text = document.Replace("\r\n", "\n");
            int begin = text.IndexOf(BeginMarker, StringComparison.Ordinal);
            int end = text.IndexOf(EndMarker, StringComparison.Ordinal);
            if (begin < 0 || end < begin) throw new InvalidDataException(FileName + " has no markers for the generated commands.");
            return text.Substring(0, begin + BeginMarker.Length) + "\n\n" + Render(rest) + text.Substring(end);
        }

        /// <summary>
        /// Render the reference.
        /// </summary>
        /// <param name="rest">REST routes of the surface.</param>
        /// <returns>Markdown.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="rest"/> is null.</exception>
        public static string Render(IReadOnlyList<ApiRestRoute> rest)
        {
            if (rest == null) throw new ArgumentNullException(nameof(rest));
            Dictionary<string, ApiRestRoute> routes = rest.ToDictionary(r => r.Method + " " + r.Route, StringComparer.Ordinal);
            StringBuilder sb = new StringBuilder();
            sb.Append(WebSocketSurface.Commands.Count + " commands. **Fields** names what fills the path; **Body** is the type of `data`, or of `query` for a command that lists. **Who** is the lowest role the route accepts.\n\n");
            foreach (IGrouping<string, WebSocketCommandDescriptor> area in WebSocketSurface.Commands.GroupBy(c => c.Area))
            {
                sb.Append("### " + area.Key + "\n\n| Command | Route | Fields | Body | Who |\n|---|---|---|---|---|\n");
                foreach (WebSocketCommandDescriptor command in area) AppendCommand(sb, command, routes);
                sb.Append('\n');
            }

            sb.Append("### Entity types of enumerate\n\n| entityType | Also accepted | Route | Fields |\n|---|---|---|---|\n");
            foreach (WebSocketEnumerateType type in WebSocketSurface.EnumerateTypes)
                sb.Append("| `" + type.Name + "` | " + String.Join(", ", type.Aliases.Select(Code)) + " | `POST " + type.Route + "` | " + Fields(type.Route, null) + " |\n");

            sb.Append("\n### Routes with no command\n\n| Route | Why |\n|---|---|\n");
            foreach (WebSocketRouteException exception in WebSocketSurface.RouteExceptions)
                sb.Append("| `" + exception.Route + "` | " + exception.Reason + " |\n");
            sb.Append('\n');
            return sb.ToString();
        }

        #endregion

        #region Private-Methods

        private static void AppendCommand(StringBuilder sb, WebSocketCommandDescriptor command, Dictionary<string, ApiRestRoute> routes)
        {
            if (command.Route == null)
            {
                string fields = command.Name == "enumerate" ? "`entityType`, `query`, and `id` where the type's route has one"
                    : command.Name == "restore" ? "`filePath`" : "`outputPath` (optional)";
                string who = command.Name == "enumerate" ? "As the type's route" : "AdminOnly, with a session";
                sb.Append("| `" + command.Name + "` | None. " + command.NoRouteReason + " | " + fields + " | | " + who + " |\n");
                return;
            }

            string key = command.Method + " " + command.Route;
            routes.TryGetValue(key, out ApiRestRoute? route);
            string target = Code(key) + String.Concat(command.Alternates.Select(a => "; " + Code(command.Method + " " + a.Route) + " for an id that starts with `" + a.IdPrefix + "`"));
            string body = route?.RequestType == null ? "" : Code(route.RequestType);
            sb.Append("| `" + command.Name + "` | " + target + " | " + Fields(command.Route, command) + " | " + body + " | " + (route?.Auth ?? "") + " |\n");
        }

        private static string Fields(string route, WebSocketCommandDescriptor? command)
        {
            List<string> fields = new List<string>();
            IReadOnlyList<string> parameters = WebSocketCommandDescriptor.ParametersOf(route);
            for (int i = 0; i < parameters.Count; i++) fields.Add(i == 0 ? "`id`" : Code("path." + parameters[i]));
            if (command != null)
            {
                // The route without an id lists, and an alternate takes the id.
                if (fields.Count == 0 && command.Alternates.Count > 0) fields.Add("`id` (optional)");
                if (command.IdField != null) fields[0] += " or " + Code(command.IdField);
                foreach (WebSocketCommandRoute alternate in command.Alternates) fields[0] += " or " + Code("data." + alternate.DataField);
                fields.AddRange(command.ToBody.Concat(command.ToQuery).Select(Code));
            }

            return String.Join(", ", fields);
        }

        private static string Code(string text)
        {
            return "`" + text + "`";
        }

        #endregion
    }
}
