namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.16 to AG-8.21 over REST, MCP, the .NET client and the command line. GitHub is a stub inside the server, so no
    /// request leaves the machine.
    /// </summary>
    public sealed class PublishingSurfaceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Publishing";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Publishing over REST and MCP", new List<TestCaseDescriptor>
            {
                Case("client", "A tenant admin posts, reads protection, toolchains and the audit record with the client", TestTags.Positive, ClientAsync),
                Case("who_may", "Another tenant finds nothing, a user changes nothing, and a draft opens no updates", TestTags.Negative, WhoAsync),
                Case("an_employee_proposes", "An employee's outward post waits for a person, and leaves after the approval", TestTags.Negative, ProposalAsync),
                Case("command_line", "armada deps, toolchain and release audit show and export", TestTags.Positive, CommandLineAsync)
            });
        }

        private static async Task ClientAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "publish-a").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            Vessel vessel = await VesselAsync(fx, admin, "gadgets").ConfigureAwait(false);
            Release release = (await mine.Releases.CreateAsync(new ReleaseUpsertRequest { VesselId = vessel.Id, Title = "Gadgets 1.0.0", Version = "1.0.0" }).ConfigureAwait(false))!;
            Issue(fx, "gadgets");
            OutwardPost post = (await mine.Releases.PostOutwardAsync(Comment(vessel, release.Id)).ConfigureAwait(false))!;
            AssertEqual(OutwardPostStateEnum.Posted, post.State, post.Message);
            AssertEqual(post.Text, (await mine.Releases.GetOutwardPostAsync(post.Id).ConfigureAwait(false))!.Text);
            AssertEqual(1, (await mine.Releases.ListOutwardPostsAsync(release.Id).ConfigureAwait(false))!.Objects.Count);
            AssertEqual(0, (await mine.Releases.ListOutwardPostsAsync("rel_none").ConfigureAwait(false))!.Objects.Count);
            RemoteProtection protection = (await mine.Vessels.GetRemoteProtectionAsync(vessel.Id).ConfigureAwait(false))!;
            AssertEqual("acme/gadgets False", protection.Repository + " " + protection.ReadyToPublish);
            AssertFalse(JsonHelper.Serialize(protection).Contains(PublishingFixture.Canary, StringComparison.Ordinal), "the token stays inside");
            AssertTrue((await mine.Harbors.ProbeToolchainsAsync().ConfigureAwait(false))!.Objects.Any(t => t.HostId == "admiral"));
            AssertTrue((await mine.Harbors.ListToolchainsAsync("admiral").ConfigureAwait(false))!.Objects.All(t => t.HostId == "admiral"));
            ReleaseAudit audit = (await mine.Releases.GetAuditAsync(release.Id).ConfigureAwait(false))!;
            AssertEqual(post.Id, audit.Acts.Single(a => a.Kind == ReleaseAuditActKindEnum.OutwardPost).ReferenceId);
            AssertContains("No approval", String.Join(" ", audit.Missing));
            await ExpectAsync(400, () => mine.Releases.StartWorkflowAsync(release.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => mine.Releases.GetWorkflowAsync(release.Id)).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            await db.ReleaseWorkflows.TryClaimAsync(new ReleaseWorkflow { ReleaseId = release.Id, TenantId = admin.TenantId, VesselId = vessel.Id, Workflow = "release.yml", Version = "1.0.0", Commit = PublishingFixture.Commit, TagName = "v1.0.0", ApprovalId = "apr" }).ConfigureAwait(false);
            AssertEqual("release.yml", (await mine.Releases.GetWorkflowAsync(release.Id).ConfigureAwait(false))!.Workflow);

            await mine.Releases.UpdateAsync(release.Id, new ReleaseUpsertRequest { Status = ReleaseStatusEnum.Shipped }).ConfigureAwait(false);
            Propagation opened = (await mine.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = release.Id }).ConfigureAwait(false))!;
            AssertEqual(opened.Id, (await mine.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = release.Id }).ConfigureAwait(false))!.Id, "one for each release");
            AssertEqual(opened.Id, (await mine.Releases.GetPropagationAsync(opened.Id).ConfigureAwait(false))!.Id);
            AssertEqual(1, (await mine.Releases.ListPropagationsAsync(release.Id).ConfigureAwait(false))!.Objects.Count);
        }

        private static async Task WhoAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "publish-b").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "publish-c").ConfigureAwait(false);
            E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "publish-d", false, admin.TenantId).ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            using ArmadaClient other = Client(fx, stranger);
            using ArmadaClient low = Client(fx, user);
            Fleet fleet = (await mine.Fleets.CreateAsync(new Fleet { Name = "publish fleet" }).ConfigureAwait(false))!;
            Vessel vessel = await VesselAsync(fx, admin, "closed").ConfigureAwait(false);
            Release release = (await mine.Releases.CreateAsync(new ReleaseUpsertRequest { VesselId = vessel.Id, Title = "Closed", Version = "1.0.0" }).ConfigureAwait(false))!;
            Issue(fx, "closed");
            OutwardPost post = (await mine.Releases.PostOutwardAsync(Comment(vessel, release.Id)).ConfigureAwait(false))!;
            int sent = fx.GitHub.Log.Count;
            await ExpectAsync(404, () => other.Releases.GetOutwardPostAsync(post.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Releases.PostOutwardAsync(Comment(vessel, null))).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Releases.GetAuditAsync(release.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Releases.StartWorkflowAsync(release.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Vessels.GetRemoteProtectionAsync(vessel.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Fleets.ListDependenciesAsync(fleet.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = release.Id })).ConfigureAwait(false);
            AssertEqual(0, (await other.Releases.ListOutwardPostsAsync().ConfigureAwait(false))!.Objects.Count);
            await ExpectAsync(403, () => low.Releases.PostOutwardAsync(Comment(vessel, null))).ConfigureAwait(false);
            await ExpectAsync(403, () => low.Releases.StartWorkflowAsync(release.Id)).ConfigureAwait(false);
            await ExpectAsync(403, () => low.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = release.Id })).ConfigureAwait(false);
            await ExpectAsync(403, () => low.Harbors.ProbeToolchainsAsync()).ConfigureAwait(false);
            await ExpectAsync(409, () => mine.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = release.Id })).ConfigureAwait(false);
            AssertEqual(0, (await mine.Releases.ListPropagationsAsync().ConfigureAwait(false))!.Objects.Count);
            AssertEqual(sent, fx.GitHub.Log.Count, "nothing was asked of GitHub");
        }

        private static async Task ProposalAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "publish-e").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, owner);
            Vessel vessel = await VesselAsync(fx, owner, "proposed").ConfigureAwait(false);
            Issue(fx, "proposed");
            using HttpClient person = owner.CreateSessionClient(fx);
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
            string token = await RunTokenFixture.ForThreadAsync(fx, owner, thread.Id).ConfigureAwait(false);
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
            using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", token);
            await run.InitializeAsync().ConfigureAwait(false);
            string comments = "/repos/acme/proposed/issues/4/comments";
            await run.CallToolAsync("post_outward", JsonHelper.Serialize(new { kind = "IssueComment", vesselId = vessel.Id, target = "4", text = "Thanks for the report." })).ConfigureAwait(false);
            AssertEqual(0, fx.GitHub.CountFor("POST", comments), "the call posts nothing");
            Proposal proposal = (await db.Proposals.EnumerateByConversationAsync(owner.TenantId, thread.Id, ProposalStatusEnum.Pending).ConfigureAwait(false)).Single();
            foreach (string part in new[] { "Thanks for the report.", "4" }) AssertContains(part, proposal.SummaryText ?? "");
            using HttpResponseMessage approved = await person.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/" + proposal.Id + "/approve", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertTrue(approved.IsSuccessStatusCode, await approved.Content.ReadAsStringAsync().ConfigureAwait(false));
            AssertEqual(1, fx.GitHub.CountFor("POST", comments), "the approval posts it once");
            AssertEqual(OutwardPostStateEnum.Posted, (await mine.Releases.ListOutwardPostsAsync().ConfigureAwait(false))!.Objects.Single().State);
        }

        private static async Task CommandLineAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "publish-f").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            await mine.Fleets.CreateAsync(new Fleet { Name = "Cli fleet" }).ConfigureAwait(false);
            Vessel vessel = await VesselAsync(fx, admin, "cli").ConfigureAwait(false);
            Release release = (await mine.Releases.CreateAsync(new ReleaseUpsertRequest { VesselId = vessel.Id, Title = "Cli", Version = "1.0.0" }).ConfigureAwait(false))!;
            AssertContains("No vessel of this fleet uses", await CliAsync(fx, admin, 0, "deps", "show", "Cli fleet").ConfigureAwait(false));
            AssertContains("not found", await CliAsync(fx, admin, 1, "deps", "show", "No such fleet").ConfigureAwait(false));
            AssertContains("dotnet", await CliAsync(fx, admin, 0, "toolchain", "list", "--probe").ConfigureAwait(false));
            string file = Path.Combine(Path.GetTempPath(), "armada-audit-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                AssertContains("No approval", (await CliAsync(fx, admin, 0, "release", "audit", release.Id, "--output", file).ConfigureAwait(false)).Replace("\n", " "));
                AssertEqual(release.Id, JsonHelper.Deserialize<ReleaseAudit>(await File.ReadAllTextAsync(file).ConfigureAwait(false)).ReleaseId);
            }
            finally
            {
                File.Delete(file);
            }
        }

        private static async Task<string> CliAsync(E2EServerFixture fx, E2ETenantUser user, int exitCode, params string[] args)
        {
            HelmCliRun run = await HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", fx.BaseUrl, "--token", user.BearerToken }).ToArray()).ConfigureAwait(false);
            string output = run.Output + run.StandardOutput + run.StandardError;
            AssertEqual(exitCode, run.ExitCode, String.Join(" ", args) + ": " + output);
            return output;
        }

        // The token is write-only, so the client's model does not send it.
        private static async Task<Vessel> VesselAsync(E2EServerFixture fx, E2ETenantUser admin, string name)
        {
            using HttpClient http = admin.CreateClient(fx.BaseUrl);
            using HttpResponseMessage made = await http.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = name, RepoUrl = "https://github.com/acme/" + name + ".git", gitHubTokenOverride = PublishingFixture.Canary })).ConfigureAwait(false);
            AssertTrue(made.IsSuccessStatusCode, await made.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<Vessel>(made).ConfigureAwait(false);
        }

        private static void Issue(E2EServerFixture fx, string repository)
        {
            string path = "/repos/acme/" + repository + "/issues/4";
            fx.GitHub.Json("GET", path, "{\"number\":4}");
            fx.GitHub.Json("POST", path + "/comments", "{\"id\":9,\"html_url\":\"https://github.example/c9\"}", HttpStatusCode.Created);
        }

        private static OutwardPostRequest Comment(Vessel vessel, string? releaseId)
        {
            return new OutwardPostRequest { Kind = OutwardPostKindEnum.IssueComment, VesselId = vessel.Id, ReleaseId = releaseId, Target = "4", Text = "Out now." };
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static async Task ExpectAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException e)
            {
                AssertEqual(status, e.StatusCode, e.Method + " " + e.Path + ": " + e.Message);
                return;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
