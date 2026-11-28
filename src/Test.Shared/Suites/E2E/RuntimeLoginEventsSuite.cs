namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Net.WebSockets;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Live delivery of runtime login changes (1.6.0): the composed Admiral wires RuntimeLoginService.OnLoginChanged to the
    /// WebSocket hub, so creating a login reaches a subscribed socket as <c>login.changed</c> with the declared fields and
    /// no directory; the event and the renewal notification are declared in WebSocketSurface and in the client's event
    /// type constants.
    /// </summary>
    public sealed class RuntimeLoginEventsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string _SuiteId = "E2E.RuntimeLoginEvents";

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptors.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("events_are_declared", "login.changed and login.renewal_failed are declared on the server surface and in the client constants", () =>
            {
                AssertTrue(WebSocketSurface.IsEvent(ArmadaEventTypes.LoginChanged), "login.changed declared");
                AssertTrue(WebSocketSurface.IsEvent(ArmadaEventTypes.LoginRenewalFailed), "login.renewal_failed declared");
                AssertEqual(RuntimeLoginChange.EventType, ArmadaEventTypes.LoginChanged);
                AssertEqual(RuntimeLoginService.RenewalFailingEventType, ArmadaEventTypes.LoginRenewalFailed);
                return Task.CompletedTask;
            }));

            cases.Add(Case("login_change_reaches_socket", "Creating a runtime login broadcasts login.changed to a subscribed socket in its tenant, without a directory", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                AssertNotNull(fx.Server.RuntimeLogins, "the server composes the runtime login service");
                using (ClientWebSocket ws = await E2EServerFixture.ConnectAuthenticatedWebSocketAsync(fx.RestPort).ConfigureAwait(false))
                {
                    byte[] subscribe = Encoding.UTF8.GetBytes("{\"Route\":\"subscribe\"}");
                    await ws.SendAsync(new ArraySegment<byte>(subscribe), WebSocketMessageType.Text, true, CancellationToken.None).ConfigureAwait(false);
                    await WaitForAsync(ws, frame => frame.Type == "status.snapshot").ConfigureAwait(false);

                    // The socket's identity is the fixture's API key; a captain created over REST names its tenant.
                    System.Net.Http.HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/captains",
                        JsonHelper.ToJsonContent(new { Name = "events-captain-" + Guid.NewGuid().ToString("N").Substring(0, 8), Runtime = "ClaudeCode" })).ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();
                    Captain captain = await JsonHelper.DeserializeAsync<Captain>(response).ConfigureAwait(false);
                    string? tenantId = captain.TenantId;

                    RuntimeLogin login = new RuntimeLogin
                    {
                        TenantId = tenantId,
                        Name = "events-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@example.com",
                        Runtime = AgentRuntimeEnum.ClaudeCode,
                        Mode = RuntimeLoginModeEnum.ConfigDirectory,
                        ConfigDirectory = TestLoginPaths.For("events-test")
                    };
                    RuntimeLogin created = await fx.Server.RuntimeLogins!.CreateAsync(login).ConfigureAwait(false);
                    LoginChangedFrame frame = await WaitForAsync(ws, f => f.Type == ArmadaEventTypes.LoginChanged && f.Data?.LoginId == created.Id).ConfigureAwait(false);
                    AssertEqual(created.Name, frame.Data!.Name);
                    AssertEqual("ClaudeCode", frame.Data.Runtime);
                    AssertEqual(RuntimeLoginChangeKindEnum.Created.ToString(), frame.Data.Kind);
                    AssertEqual(RuntimeLoginStatusEnum.Unverified.ToString(), frame.Data.Status);
                    AssertNull(frame.Data.ConfigDirectory, "the event never carries the directory");
                    await fx.Server.RuntimeLogins.DeleteAsync(tenantId, created.Id).ConfigureAwait(false);
                    LoginChangedFrame deleted = await WaitForAsync(ws, f => f.Type == ArmadaEventTypes.LoginChanged && f.Data?.LoginId == created.Id && f.Data.Kind == RuntimeLoginChangeKindEnum.Deleted.ToString()).ConfigureAwait(false);
                    AssertNotNull(deleted.Data, "delete broadcast");
                }
            }));

            return new TestSuiteDescriptor(suiteId: _SuiteId, displayName: "Runtime Login Events", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<LoginChangedFrame> WaitForAsync(ClientWebSocket ws, Func<LoginChangedFrame, bool> predicate, int timeoutMs = 15000)
        {
            byte[] buffer = new byte[1048576];
            using CancellationTokenSource cts = new CancellationTokenSource(timeoutMs);
            while (true)
            {
                int count = 0;
                WebSocketReceiveResult result;
                do
                {
                    result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer, count, buffer.Length - count), cts.Token).ConfigureAwait(false);
                    count += result.Count;
                }
                while (!result.EndOfMessage && count < buffer.Length);

                LoginChangedFrame? frame;
                try { frame = JsonSerializer.Deserialize<LoginChangedFrame>(Encoding.UTF8.GetString(buffer, 0, count), _Json); }
                catch (JsonException) { frame = null; }
                if (frame != null && predicate(frame)) return frame;
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: _SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.EndToEnd, TestTags.Positive });
        }

        #endregion
    }
}
