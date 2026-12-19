namespace Test.Shared.Infrastructure.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// Renders the complete lists at the end of the API references from the surface: every REST route in docs/REST_API.md, every
    /// MCP tool in docs/MCP_API.md and every event in docs/WEBSOCKET_API.md. Each list stands between two markers; everything
    /// else in those files is written by hand.
    /// </summary>
    public static class ReferenceIndexMarkdown
    {
        #region Public-Members

        /// <summary>
        /// The references that hold a list.
        /// </summary>
        public static IReadOnlyList<string> FileNames { get; } = new List<string> { "REST_API.md", "MCP_API.md", "WEBSOCKET_API.md" }.AsReadOnly();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Replace the generated list of a reference.
        /// </summary>
        /// <param name="fileName">One of <see cref="FileNames"/>.</param>
        /// <param name="document">Current text of the file.</param>
        /// <param name="surface">The surface.</param>
        /// <returns>New text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the file holds no list.</exception>
        /// <exception cref="InvalidDataException">Thrown when the markers are missing.</exception>
        public static string Apply(string fileName, string document, ApiSurfaceDocument surface)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (surface == null) throw new ArgumentNullException(nameof(surface));
            switch (fileName)
            {
                case "REST_API.md": return Splice(fileName, document, "routes", Routes(surface.Rest));
                case "MCP_API.md": return Splice(fileName, document, "tools", Tools(surface.Mcp));
                case "WEBSOCKET_API.md": return Splice(fileName, document, "events", Events(surface.WebSocket.Events));
                default: throw new ArgumentException("No list is generated for this file.", nameof(fileName));
            }
        }

        #endregion

        #region Private-Methods

        private static string Splice(string fileName, string document, string list, string body)
        {
            string beginMarker = "<!-- BEGIN GENERATED: " + list + " (scripts/common/generate-api-surface.sh) -->";
            string text = document.Replace("\r\n", "\n");
            int begin = text.IndexOf(beginMarker, StringComparison.Ordinal);
            int end = text.IndexOf("<!-- END GENERATED: " + list + " -->", StringComparison.Ordinal);
            if (begin < 0 || end < begin) throw new InvalidDataException(fileName + " has no markers for the generated " + list + ".");
            return text.Substring(0, begin + beginMarker.Length) + "\n\n" + body + "\n" + text.Substring(end);
        }

        private static string Routes(IEnumerable<ApiRestRoute> routes)
        {
            List<ApiRestRoute> ordered = routes.OrderBy(r => r.Route, StringComparer.Ordinal).ThenBy(r => r.Method, StringComparer.Ordinal).ToList();
            StringBuilder sb = new StringBuilder();
            sb.Append(ordered.Count + " routes.\n\n| Method | Route | What it does | Body | Auth |\n|---|---|---|---|---|\n");
            foreach (ApiRestRoute route in ordered)
                sb.Append("| " + route.Method + " | `" + route.Route + "` | " + Cell(route.Summary) + (route.Experimental ? " (experimental)" : "") + " | "
                    + (route.RequestType == null ? "" : "`" + route.RequestType + "`") + " | " + route.Auth + " |\n");
            return sb.ToString();
        }

        private static string Tools(IEnumerable<ApiMcpTool> tools)
        {
            List<ApiMcpTool> ordered = tools.OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
            StringBuilder sb = new StringBuilder();
            sb.Append(ordered.Count + " tools. A `*` marks an argument that is required.\n\n| Tool | What it does | Arguments | Auth |\n|---|---|---|---|\n");
            foreach (ApiMcpTool tool in ordered)
                sb.Append("| `" + tool.Name + "` | " + Cell(FirstSentence(tool.Description)) + (tool.Experimental ? " (experimental)" : "") + " | "
                    + String.Join(", ", tool.Arguments.OrderByDescending(a => a.Required).Select(a => "`" + a.Name + "`" + (a.Required ? "*" : ""))) + " | " + tool.Auth + " |\n");
            return sb.ToString();
        }

        private static string Events(IEnumerable<ApiWebSocketEvent> events)
        {
            List<ApiWebSocketEvent> ordered = events.OrderBy(e => e.Type, StringComparer.Ordinal).ToList();
            StringBuilder sb = new StringBuilder();
            sb.Append(ordered.Count + " events.\n\n| Event | Fields of `data` |\n|---|---|\n");
            foreach (ApiWebSocketEvent item in ordered)
            {
                string fields = item.Generic ? "[Generic](#generic-events)"
                    : item.PayloadType != null ? "`" + item.PayloadType + "`"
                    : String.Join(", ", item.Fields.Select(f => "`" + f + "`"));
                sb.Append("| `" + item.Type + "` | " + fields + " |\n");
            }

            return sb.ToString();
        }

        // A sentence ends at a period before a space and a capital letter, so "e.g. x" and "2.0.0" do not end one.
        private static string FirstSentence(string? text)
        {
            if (String.IsNullOrEmpty(text)) return "";
            for (int i = 0; i + 2 < text.Length; i++)
                if (text[i] == '.' && text[i + 1] == ' ' && Char.IsUpper(text[i + 2])) return text.Substring(0, i + 1);
            return text;
        }

        private static string Cell(string? text)
        {
            return (text ?? "").Replace("|", "\\|").Replace("\r", "").Replace("\n", " ").Replace("<", "&lt;");
        }

        #endregion
    }
}
