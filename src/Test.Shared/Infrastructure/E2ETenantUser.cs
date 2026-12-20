namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// A tenant, a user in it, and a bearer credential for that user, provisioned through the REST API by an admin
    /// client. Used by end-to-end suites that need a second, isolated identity.
    /// </summary>
    public sealed class E2ETenantUser
    {
        #region Public-Members

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// User identifier.
        /// </summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>
        /// Bearer token of the user's credential.
        /// </summary>
        public string BearerToken { get; set; } = String.Empty;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Provision a tenant (or reuse one) with a new user and credential.
        /// </summary>
        /// <param name="adminClient">Client authenticated as a global admin.</param>
        /// <param name="label">Short label used in generated names.</param>
        /// <param name="isTenantAdmin">Whether the user is a tenant admin.</param>
        /// <param name="existingTenantId">Optional existing tenant to add the user to.</param>
        /// <returns>The provisioned identity.</returns>
        public static async Task<E2ETenantUser> CreateAsync(HttpClient adminClient, string label, bool isTenantAdmin = true, string? existingTenantId = null)
        {
            if (adminClient == null) throw new ArgumentNullException(nameof(adminClient));

            string tenantId = existingTenantId ?? String.Empty;
            if (String.IsNullOrEmpty(tenantId))
            {
                string tenantName = "ws-" + label + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                HttpResponseMessage tenantResp = await adminClient.PostAsync("/api/v1/tenants", JsonHelper.ToJsonContent(new { Name = tenantName })).ConfigureAwait(false);
                tenantResp.EnsureSuccessStatusCode();
                TenantMetadata tenant = await JsonHelper.DeserializeAsync<TenantMetadata>(tenantResp).ConfigureAwait(false);
                tenantId = tenant.Id;
            }

            string email = label + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@ws.armada";
            HttpResponseMessage userResp = await adminClient.PostAsync("/api/v1/users", JsonHelper.ToJsonContent(new
            {
                TenantId = tenantId,
                Email = email,
                PasswordSha256 = UserMaster.ComputePasswordHash("testpass"),
                IsTenantAdmin = isTenantAdmin
            })).ConfigureAwait(false);
            userResp.EnsureSuccessStatusCode();
            UserMaster user = await JsonHelper.DeserializeAsync<UserMaster>(userResp).ConfigureAwait(false);

            HttpResponseMessage credResp = await adminClient.PostAsync("/api/v1/credentials", JsonHelper.ToJsonContent(new
            {
                TenantId = tenantId,
                UserId = user.Id,
                Name = label + "-cred"
            })).ConfigureAwait(false);
            credResp.EnsureSuccessStatusCode();
            Credential credential = await JsonHelper.DeserializeAsync<Credential>(credResp).ConfigureAwait(false);

            E2ETenantUser result = new E2ETenantUser();
            result.TenantId = tenantId;
            result.UserId = user.Id;
            result.BearerToken = credential.BearerToken!;
            return result;
        }

        /// <summary>
        /// Create an HTTP client authenticated with this identity's bearer token.
        /// </summary>
        /// <param name="baseUrl">REST base URL.</param>
        /// <returns>A new client; the caller disposes it.</returns>
        public HttpClient CreateClient(string baseUrl)
        {
            HttpClient client = new HttpClient(new OpenApi.OpenApiAnswerHandler());
            client.BaseAddress = new Uri(baseUrl);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", BearerToken);
            client.Timeout = TimeSpan.FromSeconds(30);
            return client;
        }

        /// <summary>
        /// Create a REST client that is this user signed in, for the acts only a person may do. The caller disposes it.
        /// </summary>
        /// <param name="fixture">Fixture that runs the server.</param>
        /// <returns>Client with a session.</returns>
        public HttpClient CreateSessionClient(E2EServerFixture fixture)
        {
            if (fixture == null) throw new ArgumentNullException(nameof(fixture));
            HttpClient client = CreateClient(fixture.BaseUrl);
            client.DefaultRequestHeaders.Authorization = null;
            TestAdmin.SignInAsync(fixture.Server, TenantId, UserId).GetAwaiter().GetResult().SignIn(client);
            return client;
        }

        /// <summary>
        /// Make the user a server admin. A command stored where it can run on the Admiral's own host of several tenants is a
        /// server admin's act (O-26), and the E2E fixture holds several tenants.
        /// </summary>
        /// <param name="fixture">Fixture.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the fixture is null.</exception>
        public async Task MakeServerAdminAsync(E2EServerFixture fixture)
        {
            if (fixture == null) throw new ArgumentNullException(nameof(fixture));
            UserMaster stored = (await fixture.Server.Components.Database.Users.ReadByIdAsync(UserId).ConfigureAwait(false))!;
            stored.IsAdmin = true;
            await fixture.Server.Components.Database.Users.UpdateAsync(stored).ConfigureAwait(false);
        }

        /// <summary>
        /// Make the user a server admin and create a client that sends its elevated session: the caller that stores a command
        /// that runs on a host (O-26). The caller disposes it.
        /// </summary>
        /// <param name="fixture">Fixture.</param>
        /// <returns>The client.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the fixture is null.</exception>
        public async Task<HttpClient> CreateCommandPersonClientAsync(E2EServerFixture fixture)
        {
            if (fixture == null) throw new ArgumentNullException(nameof(fixture));
            await MakeServerAdminAsync(fixture).ConfigureAwait(false);
            return CreateSessionClient(fixture);
        }

        /// <summary>
        /// Give the user a harness token, which then is the token that <see cref="BearerToken"/> holds.
        /// </summary>
        /// <param name="fixture">Fixture.</param>
        /// <returns>The credential id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the fixture is null.</exception>
        public async Task<string> UseHarnessTokenAsync(E2EServerFixture fixture)
        {
            if (fixture == null) throw new ArgumentNullException(nameof(fixture));
            Credential harness = await fixture.Server.Components.Credentials.CreateAsync(TenantId, UserId, Armada.Core.Enums.CredentialKindEnum.Harness, "harness", null, null).ConfigureAwait(false);
            BearerToken = harness.BearerToken!;
            return harness.Id;
        }

        /// <summary>
        /// Create an MCP client that presents this user's token. The caller disposes it.
        /// </summary>
        /// <param name="fixture">Fixture that runs the server.</param>
        /// <returns>Client, not initialized.</returns>
        public McpToolClient CreateMcpClient(E2EServerFixture fixture)
        {
            if (fixture == null) throw new ArgumentNullException(nameof(fixture));
            return new McpToolClient("http://127.0.0.1:" + fixture.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + BearerToken });
        }

        #endregion
    }
}
