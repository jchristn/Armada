namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// POST /api/v1/harbors/{id}/probe through a private Admiral: a tenant admin who does not own the Harbor is refused
    /// (403), a probe with a timeout over 60000 ms or a command off the list is refused (400) before anything runs, the
    /// owner's valid probe passes both checks (409 while the Harbor is not linked), and a server admin's probe runs
    /// git --version on a linked Harbor.
    /// </summary>
    public sealed class HarborProbeApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.HarborProbeApi";
        private const string LinkedHarborId = "hbr_e2e_probe";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "probe_is_for_owner_or_server_admin_with_listed_commands",
                displayName: "Harbor probe: a colleague is refused, an unbounded timeout and an unlisted command are refused, the owner and a server admin may probe",
                executeAsync: async (CancellationToken ct) =>
                {
                    string dataDir = TestTemp.NewDirectory("harbor_probe_api");
                    DatabaseSettings dbSettings = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
                    using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, dbSettings).ConfigureAwait(false))
                    using (CancellationTokenSource session = new CancellationTokenSource())
                    {
                        E2ETenantUser owner = await E2ETenantUser.CreateAsync(server.Client, "probe-owner", true).ConfigureAwait(false);
                        E2ETenantUser colleague = await E2ETenantUser.CreateAsync(server.Client, "probe-colleague", true, owner.TenantId).ConfigureAwait(false);
                        using HttpClient ownerClient = owner.CreateClient(server.BaseUrl);
                        using HttpClient colleagueClient = colleague.CreateClient(server.BaseUrl);

                        HttpResponseMessage created = await ownerClient.PostAsync("/api/v1/harbors", JsonHelper.ToJsonContent(new { Name = "Owner Rig", MaxConcurrentJobs = 1 }), ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.Created, created, "the owner registers a Harbor");
                        Harbor harbor = await JsonHelper.DeserializeAsync<Harbor>(created).ConfigureAwait(false);
                        string probe = "/api/v1/harbors/" + harbor.Id + "/probe";

                        // A probe runs a command on the Harbor, a signed-in person's act with an elevation (O-26): the owner's token is
                        // refused, and the rest goes through sessions.
                        HttpResponseMessage byToken = await ownerClient.PostAsync(probe, JsonHelper.ToJsonContent(new { }), ct).ConfigureAwait(false);
                        string byTokenText = await byToken.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.Forbidden, byToken, "the owner's token (body: " + byTokenText + ")");
                        AssertContains("PersonOnly", byTokenText);
                        ownerClient.DefaultRequestHeaders.Authorization = null;
                        (await TestAdmin.SignInAsync(server.Server!, owner.TenantId, owner.UserId).ConfigureAwait(false)).SignIn(ownerClient);
                        colleagueClient.DefaultRequestHeaders.Authorization = null;
                        (await TestAdmin.SignInAsync(server.Server!, colleague.TenantId, colleague.UserId).ConfigureAwait(false)).SignIn(colleagueClient);

                        HttpResponseMessage foreign = await colleagueClient.PostAsync(probe, JsonHelper.ToJsonContent(new { }), ct).ConfigureAwait(false);
                        string foreignText = await foreign.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.Forbidden, foreign, "a tenant admin who does not own the Harbor (body: " + foreignText + ")");
                        AssertContains("owns this Harbor", foreignText);

                        HttpResponseMessage longTimeout = await ownerClient.PostAsync(probe, JsonHelper.ToJsonContent(new { TimeoutMs = 60001 }), ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.BadRequest, longTimeout, "a timeout over the limit");
                        HttpResponseMessage noTimeout = await ownerClient.PostAsync(probe, JsonHelper.ToJsonContent(new { TimeoutMs = 0 }), ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.BadRequest, noTimeout, "a timeout of zero, which would never end");
                        HttpResponseMessage unlisted = await ownerClient.PostAsync(probe, JsonHelper.ToJsonContent(new { Executable = "sh", Arguments = new[] { "-c", "id" } }), ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.BadRequest, unlisted, "a command off the list");

                        HttpResponseMessage offline = await ownerClient.PostAsync(probe, JsonHelper.ToJsonContent(new { Executable = "git", Arguments = new[] { "--version" }, TimeoutMs = 15000 }), ct).ConfigureAwait(false);
                        AssertStatusCode(HttpStatusCode.Conflict, offline, "the owner's valid probe passes both checks and finds no link");

                        Task harborSession = await ConnectHarborAsync(server, session.Token).ConfigureAwait(false);
                        try
                        {
                            HttpResponseMessage ran = await server.Client.PostAsync("/api/v1/harbors/" + LinkedHarborId + "/probe", JsonHelper.ToJsonContent(new { }), ct).ConfigureAwait(false);
                            string ranText = await ran.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                            AssertStatusCode(HttpStatusCode.OK, ran, "a server admin probes a linked Harbor (body: " + ranText + ")");
                            HostCommandResult result = JsonHelper.Deserialize<HostCommandResult>(ranText);
                            AssertEqual(0, result.ExitCode, ranText);
                            AssertContains("git version", result.StandardOutput);
                        }
                        finally
                        {
                            session.Cancel();
                            try { await harborSession.ConfigureAwait(false); }
                            catch { }
                        }
                    }
                },
                tags: new List<string> { TestTags.Negative, TestTags.EndToEnd }));

            return new TestSuiteDescriptor(SuiteId, "Harbor Probe API", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<Task> ConnectHarborAsync(InProcessArmadaServer server, CancellationToken token)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            List<HarborCapability> capabilities = new List<HarborCapability> { new HarborCapability { Name = "git", Available = true } };
            HarborLinkClient client = new HarborLinkClient(LinkedHarborId, "Probe Rig", capabilities, 1, new LocalHostCommandExecutor(), logging, 0);
            Uri link = new Uri("ws://127.0.0.1:" + server.Settings.AdmiralPort + server.Settings.Harbor.LinkPath);
            WebSocketHarborTransport transport = new WebSocketHarborTransport(link);

            TaskCompletionSource<bool> connected = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Task session = Task.Run(() => client.RunSessionAsync(transport, token, () => connected.TrySetResult(true)));
            Task finished = await Task.WhenAny(connected.Task, session, Task.Delay(TimeSpan.FromSeconds(30))).ConfigureAwait(false);
            if (finished != connected.Task) throw new AssertionException("the Harbor did not link to the Admiral");
            return session;
        }

        #endregion
    }
}
