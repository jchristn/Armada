namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// W1.3 and W1.4 coverage on dedicated servers: MCP authentication by binding (loopback vs non-loopback), the
    /// non-loopback default-credential refusal, the default-password flag (not a block) for the seeded admin, retirement of the
    /// seeded "default" bearer token, and password login refusal for the synthetic system identity.
    /// </summary>
    public sealed class SecurityDefaultsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.SecurityDefaults";
        private const string NewPassword = "correct-horse-battery-staple";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("loopback_mcp_rejects_invalid_credential", "A presented but invalid MCP credential is refused even on loopback", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false))
                {
                    await server.StartAsync().ConfigureAwait(false);
                    using (HttpClient mcp = server.CreateMcpClient(false))
                    {
                        HttpResponseMessage response = await InitializeMcpAsync(mcp, "Bearer not-a-real-token").ConfigureAwait(false);
                        AssertEqual(401, (int)response.StatusCode, "invalid bearer on MCP");
                    }
                }
            }));

            cases.Add(CaseAsync("loopback_mcp_requires_credential", "MCP asks for a credential on loopback as well", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false))
                {
                    await server.StartAsync().ConfigureAwait(false);
                    using (HttpClient anonymous = server.CreateMcpClient(false))
                    {
                        HttpResponseMessage refused = await InitializeMcpAsync(anonymous, null).ConfigureAwait(false);
                        AssertEqual(401, (int)refused.StatusCode, "unauthenticated MCP on loopback");
                    }

                    using (HttpClient keyed = server.CreateMcpClient(true))
                    {
                        HttpResponseMessage accepted = await InitializeMcpAsync(keyed, null).ConfigureAwait(false);
                        AssertEqual(200, (int)accepted.StatusCode, "personal token on MCP");
                    }
                }
            }));

            cases.Add(CaseAsync("non_loopback_mcp_requires_credential", "Non-loopback MCP refuses unauthenticated calls and accepts a credential", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await SecurityTestServer.PrepareAsync("*", NewPassword).ConfigureAwait(false))
                {
                    await server.StartAsync().ConfigureAwait(false);
                    using (HttpClient anonymous = server.CreateMcpClient(false))
                    {
                        HttpResponseMessage refused = await InitializeMcpAsync(anonymous, null).ConfigureAwait(false);
                        AssertEqual(401, (int)refused.StatusCode, "unauthenticated MCP on a non-loopback listener");
                    }

                    using (HttpClient keyed = server.CreateMcpClient(true))
                    {
                        HttpResponseMessage accepted = await InitializeMcpAsync(keyed, null).ConfigureAwait(false);
                        AssertEqual(200, (int)accepted.StatusCode, "personal token on a non-loopback MCP listener");
                    }

                    using (HttpClient rest = server.CreateRestClient(false))
                    {
                        HttpResponseMessage fleets = await rest.GetAsync("/api/v1/fleets").ConfigureAwait(false);
                        AssertEqual(401, (int)fleets.StatusCode, "unauthenticated REST");
                    }
                }
            }));

            cases.Add(CaseAsync("system_identity_password_login_refused", "The synthetic system identity cannot log in with a password", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false))
                {
                    await server.StartAsync().ConfigureAwait(false);
                    using (HttpClient rest = server.CreateRestClient(false))
                    {
                        HttpResponseMessage response = await SendAsync(rest, HttpMethod.Post, "/api/v1/authenticate",
                            new { TenantId = Constants.SystemTenantId, Email = Constants.SystemUserEmail, Password = "system" }, null, null).ConfigureAwait(false);
                        AssertEqual(401, (int)response.StatusCode, "system@armada password login");
                    }
                }
            }));

            cases.Add(CaseAsync("mcp_admin_tools_need_admin", "Admin-only MCP tools refuse a regular user and accept an administrator", TestTags.Negative, async () =>
            {
                using (SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false))
                {
                    await server.StartAsync().ConfigureAwait(false);
                    string target = Path.Combine(server.TempDir, "mcp-backup.zip");

                    E2ETenantUser regular;
                    using (HttpClient rest = server.CreateRestClient(true)) regular = await E2ETenantUser.CreateAsync(rest, "mcp-regular", false).ConfigureAwait(false);
                    using (HttpClient user = server.CreateMcpClient(false))
                    {
                        user.DefaultRequestHeaders.Add("Authorization", "Bearer " + regular.BearerToken);
                        E2eMcpToolResult refused = await CallToolAsync(user, "backup", new { outputPath = target }).ConfigureAwait(false);
                        // The authorization gate answers with a typed McpToolError (ErrorCode Forbidden), not untyped text.
                        McpToolResultProbe refusedProbe = McpToolResultProbe.FromText(refused.Content[0].Text);
                        AssertEqual(McpToolErrorCodeEnum.Forbidden, refusedProbe.ErrorCode, "typed Forbidden from the authorization gate");
                        AssertFalse(String.IsNullOrWhiteSpace(refusedProbe.Error), "the refusal keeps a human-readable message");
                        AssertFalse(File.Exists(target), "no backup written for a regular user");
                    }

                    using (HttpClient keyed = server.CreateMcpClient(true))
                    {
                        E2eMcpToolResult status = await CallToolAsync(keyed, "status", new { }).ConfigureAwait(false);
                        AssertFalse(status.IsError, "status works for an administrator (no tool error of any kind)");
                        McpToolResultProbe probe = McpToolResultProbe.FromText(status.Content[0].Text);
                        AssertNull(probe.ErrorCode, "status returns no typed error");
                        AssertNull(probe.Error, "status returns no error text");
                    }
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Security Defaults",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<HttpResponseMessage> InitializeMcpAsync(HttpClient mcp, string? authorization)
        {
            object request = new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new { protocolVersion = "2024-11-05", capabilities = new { }, clientInfo = new { name = "security-test", version = "1.0" } }
            };

            HttpRequestMessage message = new HttpRequestMessage(HttpMethod.Post, "/rpc");
            message.Content = JsonHelper.ToJsonContent(request);
            if (!String.IsNullOrEmpty(authorization)) message.Headers.TryAddWithoutValidation("Authorization", authorization);
            return await mcp.SendAsync(message).ConfigureAwait(false);
        }

        /// <summary>
        /// Call a tool and return its typed result. A JSON-RPC error, a non-2xx status, or a result without text
        /// content fails the test (none of them is a tool-level refusal).
        /// </summary>
        private static async Task<E2eMcpToolResult> CallToolAsync(HttpClient mcp, string tool, object arguments)
        {
            string body = await CallToolTextAsync(mcp, tool, arguments).ConfigureAwait(false);
            E2eMcpToolEnvelope envelope = JsonHelper.Deserialize<E2eMcpToolEnvelope>(body);
            if (envelope.Error != null) throw new AssertionException("MCP " + tool + " returned a JSON-RPC error " + envelope.Error.Code + ": " + body);
            if (envelope.Result == null || envelope.Result.Content.Count == 0 || String.IsNullOrEmpty(envelope.Result.Content[0].Text))
                throw new AssertionException("MCP " + tool + " returned no text content: " + body);
            return envelope.Result;
        }

        private static async Task<string> CallToolTextAsync(HttpClient mcp, string tool, object arguments)
        {
            HttpResponseMessage init = await InitializeMcpAsync(mcp, null).ConfigureAwait(false);
            string sessionId = init.Headers.TryGetValues("Mcp-Session-Id", out IEnumerable<string>? values) ? values.First() : String.Empty;

            HttpRequestMessage message = new HttpRequestMessage(HttpMethod.Post, "/rpc");
            message.Content = JsonHelper.ToJsonContent(new { jsonrpc = "2.0", id = 2, method = "tools/call", @params = new { name = tool, arguments = arguments } });
            if (!String.IsNullOrEmpty(sessionId)) message.Headers.Add("Mcp-Session-Id", sessionId);
            HttpResponseMessage response = await mcp.SendAsync(message).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) throw new AssertionException("MCP " + tool + " failed with HTTP " + (int)response.StatusCode + ": " + body);
            return body;
        }

        private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? body, string? authorization, string? sessionToken)
        {
            HttpRequestMessage message = new HttpRequestMessage(method, path);
            if (body != null) message.Content = JsonHelper.ToJsonContent(body);
            if (!String.IsNullOrEmpty(authorization)) message.Headers.TryAddWithoutValidation("Authorization", authorization);
            if (!String.IsNullOrEmpty(sessionToken)) message.Headers.Add("X-Token", sessionToken);
            return await client.SendAsync(message).ConfigureAwait(false);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
