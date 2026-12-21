namespace Test.Shared.Infrastructure.OpenApi
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Calls the routes of a running server and remembers which of them answered with success. The client it is given
    /// checks each answer against the OpenAPI document (<see cref="OpenApiAnswerHandler"/>).
    /// </summary>
    public sealed class OpenApiRouteTour
    {
        #region Public-Members

        /// <summary>
        /// Saved values by name: what path parameters and bodies are filled with.
        /// </summary>
        public Dictionary<string, string> Values { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Operations that answered with a 2xx status, as "GET /api/v1/fleets/{id}".
        /// </summary>
        public HashSet<string> Answered { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Calls that did not answer with success, or whose answer does not match the document.
        /// </summary>
        public List<string> Failures { get; } = new List<string>();

        #endregion

        #region Private-Members

        private const string _Prefix = "/api/v1/";
        private static readonly Regex _Parameter = new Regex(@"([^/{}]+)/\{[^}]+\}", RegexOptions.Compiled);
        private static readonly Regex _Placeholder = new Regex(@"\{\{([^}]+)\}\}", RegexOptions.Compiled);

        private readonly HttpClient _Client;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="client">Authenticated client that checks answers.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public OpenApiRouteTour(HttpClient client)
        {
            _Client = client ?? throw new ArgumentNullException(nameof(client));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run a step and save the value it names.
        /// </summary>
        /// <param name="step">The step.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task that ends when the answer was read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="step"/> is null.</exception>
        public async Task RunAsync(OpenApiRouteStep step, CancellationToken token = default)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            string operation = step.Method + " " + _Prefix + step.Route.Split('?')[0];
            string? path = Fill(step.Route);
            string? body = step.Body == null ? null : FillBody(step.Body);
            if (path == null || (step.Body != null && body == null))
            {
                Failures.Add(operation + ": a value it needs was not saved by an earlier step");
                return;
            }

            using (HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(step.Method), _Prefix + path))
            {
                if (body != null) request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                try
                {
                    using (HttpResponseMessage response = await _Client.SendAsync(request, token).ConfigureAwait(false))
                    {
                        string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                        if (!response.IsSuccessStatusCode)
                        {
                            Failures.Add(operation + " " + (int)response.StatusCode + ": " + text.Substring(0, Math.Min(text.Length, 300)));
                            return;
                        }

                        Answered.Add(operation);
                        if (step.SaveAs == null) return;
                        JsonNode? value = JsonNode.Parse(text);
                        foreach (string name in step.SavePath.Split('.')) value = value is JsonArray list ? list.ElementAtOrDefault(Int32.Parse(name)) : value?[name];
                        if (value == null) Failures.Add(operation + ": the answer has no " + step.SavePath);
                        else Values[step.SaveAs] = value.ToString();
                    }
                }
                catch (AssertionException mismatch)
                {
                    Failures.Add(mismatch.Message);
                }
            }
        }

        /// <summary>
        /// Call each read of the document that was not called yet and whose path parameters are saved: every GET, and
        /// every POST whose path ends in /enumerate.
        /// </summary>
        /// <param name="operations">Operations of the document, as "GET /api/v1/fleets/{id}".</param>
        /// <param name="except">Operations not to call.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task that ends when every answer was read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task ReadAllAsync(IEnumerable<string> operations, ICollection<string> except, CancellationToken token = default)
        {
            if (operations == null) throw new ArgumentNullException(nameof(operations));
            if (except == null) throw new ArgumentNullException(nameof(except));
            foreach (string operation in operations)
            {
                string[] parts = operation.Split(' ', 2);
                bool read = parts[0] == "GET" || (parts[0] == "POST" && parts[1].EndsWith("/enumerate", StringComparison.Ordinal));
                if (!read || !parts[1].StartsWith(_Prefix, StringComparison.Ordinal) || Answered.Contains(operation) || except.Contains(operation)) continue;
                string route = parts[1].Substring(_Prefix.Length);
                if (Fill(route) != null) await RunAsync(new OpenApiRouteStep(parts[0], route, parts[0] == "POST" ? "{}" : null), token).ConfigureAwait(false);
            }
        }

        #endregion

        #region Private-Methods

        /// <summary>Null when a value is missing.</summary>
        private string? Fill(string route)
        {
            bool missing = _Placeholder.Matches(route).Any(match => !Values.ContainsKey(match.Groups[1].Value));
            string path = _Parameter.Replace(route, match =>
            {
                if (Values.TryGetValue(match.Groups[1].Value, out string? value)) return match.Groups[1].Value + "/" + Uri.EscapeDataString(value);
                missing = true;
                return "";
            });
            return missing ? null : _Placeholder.Replace(path, match => Values[match.Groups[1].Value]);
        }

        /// <summary>Null when a value is missing. The values stand inside JSON strings, and a Windows path has backslashes.</summary>
        private string? FillBody(string body)
        {
            if (_Placeholder.Matches(body).Any(match => !Values.ContainsKey(match.Groups[1].Value))) return null;
            return _Placeholder.Replace(body, match => JsonEncodedText.Encode(Values[match.Groups[1].Value]).ToString());
        }

        #endregion
    }
}
