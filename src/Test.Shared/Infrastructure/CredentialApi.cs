namespace Test.Shared.Infrastructure
{
    using System;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The sign-in, elevation and credential calls the credential suites share.
    /// </summary>
    public static class CredentialApi
    {
        /// <summary>
        /// Send one request with exactly the credentials given.
        /// </summary>
        /// <param name="client">Client without a credential of its own.</param>
        /// <param name="method">Method.</param>
        /// <param name="path">Path.</param>
        /// <param name="body">Body, or null.</param>
        /// <param name="token">A session, sent as X-Token, or any other token, sent as Bearer; null for none.</param>
        /// <param name="elevation">Elevation, or null.</param>
        /// <returns>The response.</returns>
        public static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? body, string? token, string? elevation = null)
        {
            HttpRequestMessage message = new HttpRequestMessage(method, path);
            if (body != null) message.Content = JsonHelper.ToJsonContent(body);
            if (CredentialTokens.IsSession(token)) message.Headers.Add("X-Token", token);
            else if (!String.IsNullOrEmpty(token)) message.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
            if (!String.IsNullOrEmpty(elevation)) message.Headers.Add(ElevationService.HeaderName, elevation);
            return await client.SendAsync(message).ConfigureAwait(false);
        }

        /// <summary>
        /// Sign in as the default administrator.
        /// </summary>
        /// <param name="client">Client without a credential of its own.</param>
        /// <param name="password">Password.</param>
        /// <param name="kind">Client that signs in.</param>
        /// <returns>The answer.</returns>
        public static async Task<AuthenticateResult> SignInAsync(HttpClient client, string password, CredentialClientEnum kind = CredentialClientEnum.Dashboard)
        {
            HttpResponseMessage response = await SendAsync(client, HttpMethod.Post, "/api/v1/authenticate",
                new { TenantId = Constants.DefaultTenantId, Email = Constants.DefaultUserEmail, Password = password, Client = kind.ToString() }, null).ConfigureAwait(false);
            return JsonHelper.Deserialize<AuthenticateResult>(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        /// <summary>
        /// Elevate a session.
        /// </summary>
        /// <param name="client">Client without a credential of its own.</param>
        /// <param name="session">Session token.</param>
        /// <param name="password">Password.</param>
        /// <returns>The elevation.</returns>
        public static async Task<string> ElevateAsync(HttpClient client, string session, string password)
        {
            HttpResponseMessage response = await SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { Password = password }, session).ConfigureAwait(false);
            AssertStatus(200, response, "elevate");
            return (await JsonHelper.DeserializeAsync<ElevationResult>(response).ConfigureAwait(false)).Elevation;
        }

        /// <summary>
        /// Assert a status and show the body when it differs.
        /// </summary>
        /// <param name="expected">Status.</param>
        /// <param name="response">Response.</param>
        /// <param name="label">What was done.</param>
        public static void AssertStatus(int expected, HttpResponseMessage response, string label)
        {
            if ((int)response.StatusCode == expected) return;
            AssertEqual(expected, (int)response.StatusCode, label + ": " + response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        }

        /// <summary>
        /// Assert a refusal that names its code.
        /// </summary>
        /// <param name="code">Code, such as ElevationRequired.</param>
        /// <param name="status">Status.</param>
        /// <param name="response">Response.</param>
        /// <param name="label">What was done.</param>
        /// <returns>A task.</returns>
        public static async Task AssertRefusedAsync(string code, int status, HttpResponseMessage response, string label)
        {
            AssertStatus(status, response, label);
            AssertContains("\"" + code + "\"", await response.Content.ReadAsStringAsync().ConfigureAwait(false), label);
        }
    }
}
