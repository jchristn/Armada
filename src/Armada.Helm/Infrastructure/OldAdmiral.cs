namespace Armada.Helm.Infrastructure
{
    using System;
    using System.IO;
    using System.Net.Http;
    using System.Net.Http.Json;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Stops a 1.x Admiral on this machine. It takes the API key of its settings file, which this CLI no longer sends
    /// otherwise, and an operator who installed the 2.0 CLI first has nothing else to stop it with.
    /// </summary>
    internal static class OldAdmiral
    {
        /// <summary>
        /// Ask the Admiral of this machine to stop when it is a 1.x one.
        /// </summary>
        /// <param name="baseUrl">Its address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it took the request.</returns>
        internal static async Task<bool> StopAsync(string baseUrl, CancellationToken token = default)
        {
            using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            return await StopAsync(client, baseUrl, ArmadaSettings.DefaultSettingsPath, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask the Admiral to stop when it is a 1.x one.
        /// </summary>
        /// <param name="client">Client, without a credential of its own.</param>
        /// <param name="baseUrl">Address of the Admiral of this machine.</param>
        /// <param name="settingsPath">Its settings file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it took the request. False for a later Admiral, which is never sent the key, or without a key.</returns>
        internal static async Task<bool> StopAsync(HttpClient client, string baseUrl, string settingsPath, CancellationToken token = default)
        {
            HealthResponse? health = await client.GetFromJsonAsync<HealthResponse>(baseUrl + "/api/v1/status/health", token).ConfigureAwait(false);
            if (health?.Version == null || !health.Version.TrimStart('v').StartsWith("1.", StringComparison.Ordinal)) return false;
            string? key = ReadKey(settingsPath);
            if (key == null) return false;
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/api/v1/server/stop");
            request.Headers.TryAddWithoutValidation("X-Api-Key", key);
            using HttpResponseMessage response = await client.SendAsync(request, token).ConfigureAwait(false);
            return response.IsSuccessStatusCode;
        }

        private static string? ReadKey(string settingsPath)
        {
            try
            {
                JsonObject? file = JsonNode.Parse(File.ReadAllText(settingsPath), new JsonNodeOptions { PropertyNameCaseInsensitive = true }, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
                string? key = file?["apiKey"]?.ToString();
                return String.IsNullOrWhiteSpace(key) ? null : key.Trim();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                return null;
            }
        }
    }
}
