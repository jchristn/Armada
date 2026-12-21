namespace Test.Shared.Infrastructure.Docs
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using Test.Shared.Infrastructure.ApiSurface;

    /// <summary>
    /// The request a curl command of a document sends.
    /// </summary>
    internal sealed class DocRequest
    {
        /// <summary>
        /// HTTP method.
        /// </summary>
        internal string Method { get; private set; } = "GET";

        /// <summary>
        /// Path and query as they are written.
        /// </summary>
        internal string PathAndQuery { get; private set; } = String.Empty;

        /// <summary>
        /// Path without the query.
        /// </summary>
        internal string Path
        {
            get { return PathAndQuery.Split('?')[0]; }
        }

        /// <summary>
        /// Body, or null.
        /// </summary>
        internal string? Body { get; set; } = null;

        /// <summary>
        /// Whether the body is a form or a file.
        /// </summary>
        internal bool IsForm { get; private set; } = false;

        /// <summary>
        /// Read a curl command.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <returns>The request, or null when the command names no address.</returns>
        internal static DocRequest? From(DocCommand command)
        {
            DocRequest request = new DocRequest();
            string? method = null;
            string? address = null;
            for (int i = 1; i < command.Words.Count; i++)
            {
                string word = command.Words[i];
                string next = command.Words.ElementAtOrDefault(i + 1) ?? "";
                if (word == "--request" || Regex.IsMatch(word, "^-[a-zA-Z]*X$")) { method = next; i++; }
                else if (word == "-d" || word.StartsWith("--data", StringComparison.Ordinal)) { request.Body = next; i++; }
                else if (word == "-F" || word == "--form") { request.Body = next; request.IsForm = true; i++; }
                else if (word == "-H" || word == "--header" || word == "-o" || word == "-u" || word == "-w") i++;
                else if (Regex.IsMatch(word, @"^(https?://|\$)")) address = word;
            }

            if (address == null) return null;
            request.PathAndQuery = Regex.Replace(address, @"^(https?://[^/]+|\$\{?\w+\}?)", "");
            request.Method = method ?? (request.Body != null ? "POST" : "GET");
            return request;
        }

        /// <summary>
        /// Write the example paths under /Users as paths of a Windows machine, where a path without a drive is not a full one:
        /// in the body, and in the base64url of a path parameter.
        /// </summary>
        internal void UseWindowsPaths()
        {
            Body = Body?.Replace("\"/Users/", "\"C:/Users/", StringComparison.Ordinal);
            PathAndQuery = Regex.Replace(PathAndQuery, "(?<=[?&]path=)[A-Za-z0-9_-]+", match =>
            {
                string encoded = match.Value.Replace('-', '+').Replace('_', '/');
                string path = Encoding.UTF8.GetString(Convert.FromBase64String(encoded.PadRight((encoded.Length + 3) / 4 * 4, '=')));
                if (!path.StartsWith("/Users/", StringComparison.Ordinal)) return match.Value;
                return Convert.ToBase64String(Encoding.UTF8.GetBytes("C:" + path)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            });
        }

        /// <summary>
        /// The route that answers it.
        /// </summary>
        /// <param name="surface">Surface.</param>
        /// <returns>The template, or null when there is none.</returns>
        internal string? Route(ApiSurfaceDocument surface)
        {
            string[] sent = Path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            foreach (string route in surface.Rest.Where(r => r.Method == Method).Select(r => r.Route).OrderBy(r => r.Count(c => c == '{')))
            {
                string[] parts = route.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == sent.Length && parts.Zip(sent, (a, b) => a == b || a.StartsWith('{')).All(x => x)) return route;
            }

            return null;
        }
    }
}
