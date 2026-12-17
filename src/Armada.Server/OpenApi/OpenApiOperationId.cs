namespace Armada.Server.OpenApi
{
    using System;
    using System.Text;

    /// <summary>
    /// Operation ids of the served OpenAPI document. An id is computed from the method and the route template alone, so it
    /// changes only when the route does: GET /api/v1/missions/{id}/captain-selection is getMissionsByIdCaptainSelection.
    /// </summary>
    public static class OpenApiOperationId
    {
        private const string _VersionPrefix = "/api/v1/";

        /// <summary>
        /// The operation id of a route.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template.</param>
        /// <returns>The id, in camelCase.</returns>
        /// <exception cref="ArgumentException">Thrown when an argument is null or empty.</exception>
        public static string For(string method, string template)
        {
            ArgumentException.ThrowIfNullOrEmpty(method);
            ArgumentException.ThrowIfNullOrEmpty(template);

            string path = template.StartsWith(_VersionPrefix, StringComparison.Ordinal) ? template.Substring(_VersionPrefix.Length) : template;
            StringBuilder id = new StringBuilder(method.ToLowerInvariant());
            foreach (string segment in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                string name = segment;
                if (segment[0] == '{')
                {
                    id.Append("By");
                    name = segment.Trim('{', '}', '*');
                }

                AppendWords(id, name);
            }

            return id.ToString();
        }

        private static void AppendWords(StringBuilder id, string name)
        {
            bool upper = true;
            foreach (char c in name)
            {
                if (!Char.IsAsciiLetterOrDigit(c))
                {
                    upper = true;
                    continue;
                }

                id.Append(upper ? Char.ToUpperInvariant(c) : c);
                upper = false;
            }
        }
    }
}
