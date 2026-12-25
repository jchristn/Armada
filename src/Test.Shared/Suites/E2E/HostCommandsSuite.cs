namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// O-26: a command that a person chooses to run on a host (a Harbor probe, a workspace command, a check with a command
    /// override and its retry, a fleet action that runs a command) is the act of a signed-in person with an elevation, waits
    /// while somebody outside the tenant changed the account, and on the Admiral host of several tenants is a server admin's.
    /// The relayed side is in Services.RelayedTraffic.
    /// </summary>
    public sealed class HostCommandsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.HostCommands";
        private const string AdminHostCode = "AdmiralHostAdminOnly";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Commands on hosts (O-26)", new List<TestCaseDescriptor>
            {
                Case("token_and_session_need_an_elevation", "A token is refused, a session without an elevation is asked for one, and an elevated session runs the command; a check or a fleet action that runs no chosen command is not held", TestTags.Negative, ElevationAsync),
                Case("held_account_waits", "An account that somebody outside the tenant changed runs no command on a host until its hold ends", TestTags.Negative, HeldAsync),
                Case("admiral_host_is_for_server_admins_with_several_tenants", "A tenant admin runs a command on the Admiral host of one tenant, not once a second tenant exists; a server admin still does", TestTags.Negative, AdmiralHostAsync),
                Case("socket_commands_carry_the_elevation", "run_workspace_command and probe_harbor on the WebSocket need the elevation with the command", TestTags.Negative, SocketAsync),
                Case("server_rebuild_and_settings", "A rebuild of the Admiral and the vessel it rebuilds from are a person's acts with an elevation; a token that sends the stored permissions back still cannot lower a detection rate, and the settings as read go back with a token", TestTags.Negative, ServerSourceAsync)
            });
        }

        #endregion

        #region Private-Methods

        private static async Task ElevationAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            string harborId = await CreateHarborAsync(server).ConfigureAwait(false);
            TestAdmin admin = await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false);

            HttpResponseMessage checkRun = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/check-runs", CheckBody(vesselId), admin.Session, admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, checkRun, "an elevated session runs a check with a command override");
            CheckRun run = await JsonHelper.DeserializeAsync<CheckRun>(checkRun).ConfigureAwait(false);

            await AssertActAsync(client, admin, "workspace command", "/api/v1/workspace/vessels/" + vesselId + "/exec", new { Command = "echo host-command", TimeoutSeconds = 30 }, 200).ConfigureAwait(false);
            await AssertActAsync(client, admin, "check with a command override", "/api/v1/check-runs", CheckBody(vesselId), 201).ConfigureAwait(false);
            await AssertActAsync(client, admin, "retry of a check with a command override", "/api/v1/check-runs/" + run.Id + "/retry", null, 201).ConfigureAwait(false);
            await AssertActAsync(client, admin, "fleet action that runs a command", "/api/v1/fleet-actions/run", FleetBody(vesselId), 202).ConfigureAwait(false);
            await AssertActAsync(client, admin, "Harbor probe", "/api/v1/harbors/" + harborId + "/probe", new { }, 409).ConfigureAwait(false);

            // What runs no command the caller chose stays with the role.
            HttpResponseMessage profileCheck = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/check-runs", new { VesselId = vesselId, Type = "Build" }, admin.Token).ConfigureAwait(false);
            AssertFalse(IsHostRefusal(await profileCheck.Content.ReadAsStringAsync().ConfigureAwait(false)), "a check of the profile's own command is not a person's act: " + (int)profileCheck.StatusCode);
            HttpResponseMessage missionAction = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/fleet-actions/run",
                new { VesselIds = new[] { vesselId }, Definition = new { Name = "Mission action", Kind = "Mission", PromptTemplate = "Look at {{vessel.name}}" } }, admin.Token).ConfigureAwait(false);
            AssertFalse(IsHostRefusal(await missionAction.Content.ReadAsStringAsync().ConfigureAwait(false)), "a Mission fleet action is not a person's act: " + (int)missionAction.StatusCode);
        }

        private static async Task HeldAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            E2ETenantUser planted = await E2ETenantUser.CreateAsync(server.Client, "planted", true, Constants.DefaultTenantId).ConfigureAwait(false);
            await server.Server!.Database.AccountNotices.CreateAsync(new AccountNotice
            {
                TenantId = Constants.DefaultTenantId,
                UserId = planted.UserId,
                Email = "planted@x.test",
                Change = AccountChangeEnum.Created,
                ChangedByUserId = Constants.DefaultUserId,
                HeldUntilUtc = DateTime.UtcNow.AddHours(24),
                CreatedUtc = DateTime.UtcNow
            }, ct).ConfigureAwait(false);
            TestAdmin held = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, planted.UserId).ConfigureAwait(false);

            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/workspace/vessels/" + vesselId + "/exec", new { Command = "echo held", TimeoutSeconds = 30 }, held.Session, held.Elevation).ConfigureAwait(false), "a workspace command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/check-runs", CheckBody(vesselId), held.Session, held.Elevation).ConfigureAwait(false), "a check with a command override").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/fleet-actions/run", FleetBody(vesselId), held.Session, held.Elevation).ConfigureAwait(false), "a fleet action that runs a command").ConfigureAwait(false);

            TestAdmin other = await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/workspace/vessels/" + vesselId + "/exec", new { Command = "echo other", TimeoutSeconds = 30 }, other.Session, other.Elevation).ConfigureAwait(false), "another administrator does not wait");
        }

        private static async Task AdmiralHostAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            E2ETenantUser tenantAdmin = await E2ETenantUser.CreateAsync(server.Client, "host", true, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin person = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, tenantAdmin.UserId).ConfigureAwait(false);
            string exec = "/api/v1/workspace/vessels/" + vesselId + "/exec";
            object command = new { Command = "echo one-tenant", TimeoutSeconds = 30 };

            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, exec, command, person.Session, person.Elevation).ConfigureAwait(false), "one tenant: its admin runs a command on the Admiral host");

            CredentialApi.AssertStatus(201, await server.Client.PostAsync("/api/v1/tenants", JsonHelper.ToJsonContent(new { Name = "second-" + Guid.NewGuid().ToString("N").Substring(0, 8) }), ct).ConfigureAwait(false), "a second tenant");
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, exec, command, person.Session, person.Elevation).ConfigureAwait(false), "a workspace command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/check-runs", CheckBody(vesselId), person.Session, person.Elevation).ConfigureAwait(false), "a check with a command override").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/fleet-actions/run", FleetBody(vesselId), person.Session, person.Elevation).ConfigureAwait(false), "a fleet action that runs a command").ConfigureAwait(false);

            TestAdmin admin = await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, exec, command, admin.Session, admin.Elevation).ConfigureAwait(false), "a server admin still runs it");
        }

        private static async Task SocketAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            string harborId = await CreateHarborAsync(server).ConfigureAwait(false);
            TestAdmin admin = await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, admin.Session).ConfigureAwait(false);

            Dictionary<string, object> exec = new Dictionary<string, object> { ["id"] = vesselId, ["data"] = new { Command = "echo socket", TimeoutSeconds = 30 } };
            CommandReplyFrame refused = await CommandReplyFrame.CallAsync(socket, "run_workspace_command", exec).ConfigureAwait(false);
            AssertEqual("command.error", refused.Type, refused.Error ?? "");
            AssertEqual(ActRefusal.ElevationRequired, (string?)refused.Data?["code"], "run_workspace_command without the elevation: " + refused.Error);
            CommandReplyFrame probe = await CommandReplyFrame.CallAsync(socket, "probe_harbor", new Dictionary<string, object> { ["id"] = harborId, ["data"] = new { } }).ConfigureAwait(false);
            AssertEqual(ActRefusal.ElevationRequired, (string?)probe.Data?["code"], "probe_harbor without the elevation");

            exec["elevation"] = admin.Elevation;
            CommandReplyFrame accepted = await CommandReplyFrame.CallAsync(socket, "run_workspace_command", exec).ConfigureAwait(false);
            AssertEqual("command.result", accepted.Type, accepted.Error ?? "");
        }

        private static async Task ServerSourceAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            TestAdmin admin = await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false);

            // Code built and run on the Admiral host as the Admiral. The elevated case is not run: it would rebuild.
            object rebuild = new { SourcePath = server.Settings.DataDirectory };
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/server/rebuild", rebuild, admin.Token).ConfigureAwait(false), "a rebuild with a token").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/server/rebuild", rebuild, admin.Session).ConfigureAwait(false), "a rebuild without an elevation").ConfigureAwait(false);

            object source = new { SelfVesselId = vesselId };
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", source, admin.Token).ConfigureAwait(false), "the vessel to rebuild from, with a token").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", source, admin.Session).ConfigureAwait(false), "the vessel to rebuild from, without an elevation").ConfigureAwait(false);
            AssertNull(server.Settings.SelfVesselId, "nothing stored");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", source, admin.Session, admin.Elevation).ConfigureAwait(false), "an elevated session sets it");
            AssertEqual(vesselId, server.Settings.SelfVesselId);

            object lower = new { Permissions = server.Settings.Permissions, Verification = new { MinDetectionRate = new { Premium = 0.1 } } };
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", lower, admin.Token).ConfigureAwait(false), "a detection rate next to the stored permissions").ConfigureAwait(false);
            AssertNull(server.Settings.Verification.MinDetectionRate.Premium, "the rate is unchanged");
            object records = new { BlackBox = new { Enabled = true, Storage = new { Target = "Disk", Disk = new { Directory = Path.Combine(server.Settings.DataDirectory, "elsewhere") } } } };
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", records, admin.Token).ConfigureAwait(false), "another place for the black box records").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", new { Weathertop = new { Enabled = server.Settings.Weathertop.Enabled, BaseUrl = "https://prices.example" } }, admin.Token).ConfigureAwait(false), "turning off the prices of cost budgets").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", new { RuntimeLogins = new { Launch = new { InheritedCredentialVariables = new string[0] } } }, admin.Token).ConfigureAwait(false), "host keys no longer stripped").ConfigureAwait(false);

            // What a client reads goes back unchanged with a token: no group of it is an act.
            HttpResponseMessage read = await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/settings", null, admin.Token).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, read, "read");
            JsonObject back = JsonNode.Parse(await read.Content.ReadAsStringAsync().ConfigureAwait(false))!.AsObject();
            foreach (string coordinated in new[] { "usageSelection", "UsageSelection", "concurrency", "Concurrency" }) back.Remove(coordinated);
            HttpResponseMessage saved = await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/settings", back, admin.Token).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, saved, "the settings as read, with a token: " + await saved.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        private static async Task AssertActAsync(HttpClient client, TestAdmin admin, string name, string path, object? body, int status)
        {
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, path, body, admin.Token).ConfigureAwait(false), name + " with a token").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, path, body, admin.Session).ConfigureAwait(false), name + " without an elevation").ConfigureAwait(false);
            CredentialApi.AssertStatus(status, await CredentialApi.SendAsync(client, HttpMethod.Post, path, body, admin.Session, admin.Elevation).ConfigureAwait(false), name + " with an elevation");
        }

        private static object CheckBody(string vesselId)
        {
            return new { VesselId = vesselId, Type = "Build", CommandOverride = "echo override" };
        }

        private static object FleetBody(string vesselId)
        {
            return new { VesselIds = new[] { vesselId }, Definition = new { Name = "Echo", Kind = "Command", CommandText = "echo fleet" } };
        }

        private static bool IsHostRefusal(string body)
        {
            return body.Contains("\"" + ActRefusal.PersonOnly + "\"", StringComparison.Ordinal) || body.Contains("\"" + ActRefusal.ElevationRequired + "\"", StringComparison.Ordinal);
        }

        private static async Task<string> CreateVesselAsync(InProcessArmadaServer server)
        {
            string workDir = Path.Combine(server.Settings.DataDirectory, "host-vessel");
            Directory.CreateDirectory(workDir);
            HttpResponseMessage response = await server.Client.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new
            {
                Name = "Host Vessel",
                RepoUrl = "file:///tmp/host-vessel.git",
                WorkingDirectory = workDir,
                DefaultBranch = "main"
            })).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, response, "vessel");
            return (await JsonHelper.DeserializeAsync<Vessel>(response).ConfigureAwait(false)).Id;
        }

        private static async Task<string> CreateHarborAsync(InProcessArmadaServer server)
        {
            HttpResponseMessage response = await server.Client.PostAsync("/api/v1/harbors", JsonHelper.ToJsonContent(new { Name = "Probe Rig", MaxConcurrentJobs = 1 })).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, response, "Harbor");
            return (await JsonHelper.DeserializeAsync<Harbor>(response).ConfigureAwait(false)).Id;
        }

        private static HttpClient Anonymous(InProcessArmadaServer server)
        {
            return new HttpClient { BaseAddress = new Uri(server.BaseUrl), Timeout = TimeSpan.FromSeconds(60) };
        }

        private static async Task<InProcessArmadaServer> StartAsync()
        {
            string data = TestTemp.NewDirectory("host-commands");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
            return await InProcessArmadaServer.StartAsync(data, database, null).ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag, TestTags.EndToEnd });
        }

        #endregion
    }
}
