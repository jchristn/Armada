namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Scaffolding;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// New repositories (AG-6.16) against bare repositories under the test's data directory: what a person and an employee
    /// may create, the proposal when authority falls short, the scaffolding mission, and the GitHub calls against a stub.
    /// </summary>
    public sealed class VesselScaffoldSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.VesselScaffold";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("person_from_template", "A tenant admin scaffolds from a template: created, pushed and registered, without the template's .git", TestTags.Positive, TemplateAsync),
                Case("refusals", "Bad names, an unknown template or fleet, an existing repository and a person who is no admin are refused, and nothing is made", TestTags.Negative, RefusalsAsync),
                Case("employee_allowed", "An employee with CreateVessel for the account and Dispatch to the fleet creates it, under the item", TestTags.Positive, EmployeeAllowedAsync),
                Case("employee_proposes", "Without the authority the gate refuses, and in front of it the call becomes one proposal that names the repository; approving it creates it", TestTags.Negative, EmployeeProposesAsync),
                Case("public_needs_naming", "A public repository needs an item that names its visibility; an item for the account alone proposes", TestTags.Negative, PublicAsync),
                Case("fleet_needs_dispatch", "Without Dispatch to the fleet, CreateVessel alone proposes", TestTags.Negative, FleetAsync),
                Case("mission_publishes_once", "A scaffolding mission's result is published once, without the captain's hooks, and a link is not followed", TestTags.Positive, MissionAsync),
                Case("mission_fails", "When the scaffolding mission fails, nothing is created", TestTags.Negative, MissionFailsAsync),
                new TestCaseDescriptor(SuiteId, "github_calls", "GitHub: the repository is created in the organization or the user's account with the visibility, and the token stays out of the remote", ct => GitHubAsync(), tags: new List<string> { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "New repositories", cases);
        }

        private static async Task TemplateAsync(Rig rig)
        {
            string template = Path.Combine(rig.Settings.Scaffolding.TemplateDirectory!, "service");
            Directory.CreateDirectory(Path.Combine(template, "src"));
            Directory.CreateDirectory(Path.Combine(template, ".git"));
            File.WriteAllText(Path.Combine(template, "src", "main.txt"), "hello");
            File.WriteAllText(Path.Combine(template, ".git", "config"), "not a git directory");
            VesselScaffoldRequest request = rig.Request("from-template", RepositoryVisibilityEnum.Private);
            request.Template = "service";
            request.DefaultBranch = "trunk";

            VesselScaffoldPreview preview = await rig.Scaffolds.PreviewAsync(rig.Fx.Admin, request);
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, preview.Outcome, preview.Message);
            AssertFalse(Directory.Exists(preview.RemoteUrl!), "a preview creates nothing");

            VesselScaffoldResult result = await rig.Scaffolds.ScaffoldAsync(rig.Fx.Admin, request);
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, result.Outcome, result.Message);
            Vessel vessel = (await rig.Fx.Db.Vessels.ReadAsync(result.Vessel!.Id))!;
            AssertEqual(preview.RemoteUrl, vessel.RepoUrl);
            AssertEqual("trunk", vessel.DefaultBranch);
            AssertEqual(rig.Fx.Fleet2.Id, vessel.FleetId);
            AssertEqual("src/main.txt", await rig.FilesAsync(vessel.RepoUrl!, "trunk"));
            VesselScaffold stored = (await rig.Fx.Db.VesselScaffolds.ReadAsync(result.Scaffold!.Id))!;
            AssertEqual(VesselScaffoldStateEnum.Registered, stored.State);
            AssertEqual(vessel.Id, stored.VesselId);
            AssertNotNull(stored.CompletedUtc);
            AssertFalse(Directory.Exists(stored.Directory!), "the working directory is removed");
        }

        private static async Task RefusalsAsync(Rig rig)
        {
            await RefusedAsync(rig, rig.Fx.Admin, "name must be", r => r.Name = "../escape");
            await RefusedAsync(rig, rig.Fx.Admin, "account must be", r => r.Account = "a/b");
            await RefusedAsync(rig, rig.Fx.Admin, "defaultBranch", r => r.DefaultBranch = "--upload-pack=x");
            await RefusedAsync(rig, rig.Fx.Admin, "Fleet not found", r => r.FleetId = "flt_missing");
            await RefusedAsync(rig, rig.Fx.Admin, "No template is named", r => r.Template = "../service");
            await RefusedAsync(rig, rig.Fx.Admin, "scaffolding mission", r => r.Instructions = "Write a service.");
            await RefusedAsync(rig, AuthorityFixture.AsPerson(rig.Fx.Employees.UserA), "tenant admin", r => { });
            AssertFalse(Directory.Exists(rig.Settings.Scaffolding.LocalRepositoryRoot!) && Directory.EnumerateFileSystemEntries(rig.Settings.Scaffolding.LocalRepositoryRoot!).Any(), "nothing was created");
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, (await rig.Scaffolds.ScaffoldAsync(rig.Fx.Admin, rig.Request("twice", RepositoryVisibilityEnum.Private))).Outcome);
            await RefusedAsync(rig, rig.Fx.Admin, "exists already", r => r.Name = "twice");
            rig.Settings.Scaffolding.LocalRepositoryRoot = null;
            await RefusedAsync(rig, rig.Fx.Admin, "nowhere to create", r => { });
        }

        private static async Task EmployeeAllowedAsync(Rig rig)
        {
            AuthorityItem item = await rig.Fx.GrantAsync(rig.Fx.Vp, AuthorityKindEnum.CreateVessel, null, new AuthorityScope(AuthorityScopeKindEnum.Account, "acme"));
            await rig.Fx.GrantAsync(rig.Fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Fleet, rig.Fx.Fleet2.Id));
            VesselScaffoldResult result = await rig.Scaffolds.ScaffoldAsync(rig.Fx.RunOf(rig.Fx.Vp), rig.Request("by-employee", RepositoryVisibilityEnum.Private));
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, result.Outcome, result.Message);
            AssertEqual(item.Id, result.Scaffold!.AuthorityItemId);
            AssertEqual(rig.Fx.Vp.Id, result.Scaffold.EmployeeId);
            VesselScaffoldRequest elsewhere = rig.Request("elsewhere", RepositoryVisibilityEnum.Private);
            elsewhere.Account = "other-account";
            AssertEqual(VesselScaffoldOutcomeEnum.Proposed, (await rig.Scaffolds.PreviewAsync(rig.Fx.RunOf(rig.Fx.Vp), elsewhere)).Outcome, "another account");
        }

        private static async Task EmployeeProposesAsync(Rig rig)
        {
            Dictionary<string, Func<JsonElement?, Task<object>>> handlers = new Dictionary<string, Func<JsonElement?, Task<object>>>();
            McpVesselScaffoldTools.Register((name, description, schema, body) => handlers[name] = body, rig.Scaffolds);
            McpAuthorityGate gate = new McpAuthorityGate(rig.Fx.Db, rig.Fx.Authority);
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            AskActionService actions = new AskActionService(rig.Fx.Db, new ConversationService(rig.Fx.Db, rig.Settings, quiet), rig.Settings, quiet) { Authority = rig.Fx.Authority };
            Func<JsonElement?, Task<object>> tool = actions.WrapTool(VesselScaffoldService.Tool, gate.Wrap(VesselScaffoldService.Tool, handlers[VesselScaffoldService.Tool]));
            JsonElement args = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(new { name = "asked-for", account = "acme", visibility = "Public", fleetId = rig.Fx.Fleet2.Id }));
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            using (RpcCallContext.Push(new RpcCallContext(run.UserId, McpCallerClaims.From(run))))
            {
                AssertTrue(await gate.Wrap(VesselScaffoldService.Tool, handlers[VesselScaffoldService.Tool])(args) is McpToolError, "the gate alone refuses");
                AssertContains("Proposed as", JsonSerializer.Serialize(await tool(args)));
            }

            Proposal proposal = (await rig.Fx.Db.Proposals.EnumerateAsync(new ProposalQuery { TenantId = EmployeeFixture.TenantA, Status = ProposalStatusEnum.Pending })).Objects.Single();
            AssertEqual(VesselScaffoldService.Tool, proposal.ToolName);
            AssertEqual(rig.Fx.Vp.Id, proposal.EmployeeId);
            AssertEqual(AuthorityKindEnum.CreateVessel, proposal.MissingKind);
            AssertContains("Create the public repository acme/asked-for", proposal.SummaryText);
            AssertFalse(Directory.Exists(rig.RemoteOf("asked-for")), "nothing is created");
            AssertEqual(200, (await actions.Decisions.ApproveAsync(rig.Fx.Grantor, null, proposal.Id)).StatusCode);
            AssertTrue(Directory.Exists(rig.RemoteOf("asked-for")), "created on approval");
            AssertNotNull(await rig.Fx.Db.Vessels.ReadByNameAsync(EmployeeFixture.TenantA, "asked-for"), "and registered");
        }

        private static async Task PublicAsync(Rig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            await rig.Fx.GrantAsync(rig.Fx.Vp, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Fleet, rig.Fx.Fleet2.Id));
            await rig.Fx.GrantAsync(rig.Fx.Vp, AuthorityKindEnum.CreateVessel, null, new AuthorityScope(AuthorityScopeKindEnum.Account, "acme"));
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, (await rig.Scaffolds.PreviewAsync(run, rig.Request("open", RepositoryVisibilityEnum.Private))).Outcome);
            AssertEqual(VesselScaffoldOutcomeEnum.Proposed, (await rig.Scaffolds.PreviewAsync(run, rig.Request("open", RepositoryVisibilityEnum.Public))).Outcome);
            await rig.Fx.GrantAsync(rig.Fx.Vp, AuthorityKindEnum.CreateVessel, null, new AuthorityScope(AuthorityScopeKindEnum.Account, "acme"), new AuthorityScope(AuthorityScopeKindEnum.Visibility, "Public"));
            VesselScaffoldPreview named = await rig.Scaffolds.PreviewAsync(run, rig.Request("open", RepositoryVisibilityEnum.Public));
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, named.Outcome, named.Message);
        }

        private static async Task FleetAsync(Rig rig)
        {
            await rig.Fx.GrantAsync(rig.Fx.Vp, AuthorityKindEnum.CreateVessel, null, new AuthorityScope(AuthorityScopeKindEnum.Account, "acme"));
            VesselScaffoldPreview preview = await rig.Scaffolds.PreviewAsync(rig.Fx.RunOf(rig.Fx.Vp), rig.Request("no-fleet", RepositoryVisibilityEnum.Private));
            AssertEqual(VesselScaffoldOutcomeEnum.Proposed, preview.Outcome);
            AssertContains("Dispatch authority does not reach fleet", preview.Message);
            VesselScaffoldResult asked = await rig.Scaffolds.ScaffoldAsync(rig.Fx.RunOf(rig.Fx.Vp), rig.Request("no-fleet", RepositoryVisibilityEnum.Private));
            Proposal proposal = (await rig.Fx.Db.Proposals.ReadAsync(EmployeeFixture.TenantA, asked.ProposalId!))!;
            AssertContains("private repository acme/no-fleet", proposal.SummaryText);
            AssertContains(rig.Fx.Fleet2.Id, proposal.SummaryText);
            AssertFalse(Directory.Exists(rig.RemoteOf("no-fleet")), "nothing is created");

            // Whether a repository exists is told only to a caller who may create it.
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, (await rig.Scaffolds.ScaffoldAsync(rig.Fx.Admin, rig.Request("no-fleet", RepositoryVisibilityEnum.Private))).Outcome);
            await rig.Fx.Db.Vessels.DeleteAsync((await rig.Fx.Db.Vessels.ReadByNameAsync(EmployeeFixture.TenantA, "no-fleet"))!.Id);
            AssertEqual(VesselScaffoldOutcomeEnum.Proposed, (await rig.Scaffolds.PreviewAsync(rig.Fx.RunOf(rig.Fx.Vp), rig.Request("no-fleet", RepositoryVisibilityEnum.Private))).Outcome, "an existing repository is not given away");
        }

        private static async Task MissionAsync(Rig rig)
        {
            StubMissions missions = new StubMissions(rig);
            rig.Scaffolds.Missions = missions;
            VesselScaffoldRequest request = rig.Request("written", RepositoryVisibilityEnum.Private);
            request.Instructions = "Write a service.";
            VesselScaffoldResult started = await rig.Scaffolds.ScaffoldAsync(rig.Fx.Admin, request);
            AssertEqual(VesselScaffoldOutcomeEnum.Scaffolding, started.Outcome, started.Message);
            AssertFalse(Directory.Exists(rig.RemoteOf("written")), "nothing is created while the mission writes");
            AssertNull(await rig.Scaffolds.OnMissionEndedAsync(started.Scaffold!.MissionId), "the mission still runs");

            // What a hostile captain could leave: a hook that would run with the push credential, and a link out of the directory.
            string directory = started.Scaffold.Directory!;
            string marker = Path.Combine(rig.Settings.DataDirectory, "hook-ran");
            string outside = Path.Combine(rig.Settings.DataDirectory, "outside.txt");
            File.WriteAllText(outside, "private");
            File.WriteAllText(Path.Combine(directory, "app.txt"), "app");
            File.CreateSymbolicLink(Path.Combine(directory, "link.txt"), outside);
            await rig.GitAsync(directory, "init", "--quiet");
            string hooks = Path.Combine(directory, ".git", "hooks");
            Directory.CreateDirectory(hooks);
            foreach (string hook in new[] { "pre-commit", "pre-push" })
            {
                string path = Path.Combine(hooks, hook);
                File.WriteAllText(path, "#!/bin/sh\ntouch '" + marker + "'\n");
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            await missions.EndAsync(started.Scaffold.MissionId!, MissionStatusEnum.Complete);
            Vessel?[] ended = await Task.WhenAll(Enumerable.Range(0, 3).Select(i => rig.Scaffolds.OnMissionEndedAsync(started.Scaffold.MissionId)));
            VesselScaffold stored = (await rig.Fx.Db.VesselScaffolds.ReadAsync(started.Scaffold.Id))!;
            AssertEqual(VesselScaffoldStateEnum.Registered, stored.State, stored.ErrorText);
            AssertEqual(1, ended.Count(v => v != null), "published once");
            AssertFalse(File.Exists(marker), "the captain's hooks did not run");
            AssertContains("app.txt", await rig.FilesAsync(stored.RemoteUrl!, "main"));
            // Git for Windows stores the target of a link with forward slashes.
            AssertEqual(OperatingSystem.IsWindows() ? outside.Replace('\\', '/') : outside, (await rig.GitAsync(stored.RemoteUrl!, "show", "main:link.txt")).Trim(), "the link is stored as a link");
            AssertFalse(Directory.Exists(directory + "-publish"), "the copy is removed");
        }

        private static async Task MissionFailsAsync(Rig rig)
        {
            StubMissions missions = new StubMissions(rig);
            rig.Scaffolds.Missions = missions;
            VesselScaffoldRequest request = rig.Request("never", RepositoryVisibilityEnum.Private);
            request.Instructions = "Write a service.";
            VesselScaffoldResult started = await rig.Scaffolds.ScaffoldAsync(rig.Fx.Admin, request);
            await missions.EndAsync(started.Scaffold!.MissionId!, MissionStatusEnum.Failed);
            AssertNull(await rig.Scaffolds.OnMissionEndedAsync(started.Scaffold.MissionId));
            VesselScaffold stored = (await rig.Fx.Db.VesselScaffolds.ReadAsync(started.Scaffold.Id))!;
            AssertEqual(VesselScaffoldStateEnum.Failed, stored.State);
            AssertContains("Failed", stored.ErrorText ?? "");
            AssertFalse(Directory.Exists(rig.RemoteOf("never")));
        }

        private static async Task GitHubAsync()
        {
            const string secret = "stub-token-value";
            StubHttpHandler http = new StubHttpHandler()
                .Json("GET", "/user", "{\"login\":\"me\"}")
                .Json("POST", "/orgs/acme/repos", "{\"clone_url\":\"https://github.com/acme/app.git\",\"html_url\":\"https://github.com/acme/app\"}", System.Net.HttpStatusCode.Created)
                .Json("POST", "/user/repos", "{\"message\":\"name already exists\"}", System.Net.HttpStatusCode.UnprocessableEntity);
            GitHubRepositoryHost host = new GitHubRepositoryHost(secret, http);
            RepositoryHostRepository created = await host.CreateAsync("acme", "app", RepositoryVisibilityEnum.Internal, "An app");
            AssertEqual("https://github.com/acme/app.git", created.RemoteUrl);
            string body = http.Log.Single(r => r.Is("POST", "/orgs/acme/repos")).Body;
            AssertContains("\"visibility\":\"internal\"", body);
            AssertContains("\"private\":true", body);
            await AssertThrowsAsync<InvalidOperationException>(() => host.CreateAsync("me", "app", RepositoryVisibilityEnum.Private, null));
            await AssertThrowsAsync<InvalidOperationException>(() => host.CreateAsync("me", "app", RepositoryVisibilityEnum.Internal, null));
            AssertFalse(host.RemoteOf("acme", "app").Contains(secret, StringComparison.Ordinal));
            AssertEqual("http.https://github.com/.extraheader", host.PushEnvironment()["GIT_CONFIG_KEY_0"], "sent to GitHub only");
        }

        private static async Task RefusedAsync(Rig rig, AuthContext caller, string says, Action<VesselScaffoldRequest> change)
        {
            VesselScaffoldRequest request = rig.Request("refused", RepositoryVisibilityEnum.Private);
            change(request);
            VesselScaffoldResult result = await rig.Scaffolds.ScaffoldAsync(caller, request);
            AssertEqual(VesselScaffoldOutcomeEnum.Refused, result.Outcome, says);
            AssertContains(says, result.Message);
            AssertNull(result.Vessel);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                Rig rig = new Rig(fx);
                try { await body(rig).ConfigureAwait(false); }
                finally { TestTemp.TryDelete(rig.Settings.DataDirectory); }
            }, tags: new List<string> { tag });
        }

        private sealed class Rig
        {
            internal AuthorityFixture Fx { get; }

            internal ArmadaSettings Settings { get; } = new ArmadaSettings();

            internal VesselScaffoldService Scaffolds { get; }

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                Settings.DataDirectory = TestTemp.NewDirectory("scaffold");
                Settings.Scaffolding.LocalRepositoryRoot = Path.Combine(Settings.DataDirectory, "remotes");
                Settings.Scaffolding.TemplateDirectory = Path.Combine(Settings.DataDirectory, "templates");
                Directory.CreateDirectory(Settings.Scaffolding.TemplateDirectory);
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                Scaffolds = new VesselScaffoldService(fx.Db, Settings, fx.Authority, new VesselService(fx.Db), logging);
            }

            internal VesselScaffoldRequest Request(string name, RepositoryVisibilityEnum visibility)
            {
                return new VesselScaffoldRequest { Name = name, Account = "acme", Visibility = visibility, FleetId = Fx.Fleet2.Id };
            }

            internal string RemoteOf(string name)
            {
                return Path.Combine(Settings.Scaffolding.LocalRepositoryRoot!, "acme", name + ".git");
            }

            internal async Task<string> FilesAsync(string remote, string branch)
            {
                return (await GitAsync(remote, "ls-tree", "-r", "--name-only", branch)).Trim();
            }

            internal async Task<string> GitAsync(string directory, params string[] arguments)
            {
                HostCommandResult result = await new LocalHostCommandExecutor().RunAsync(new HostCommandRequest { Executable = "git", Arguments = new List<string>(arguments), WorkingDirectory = directory, TimeoutMs = 60000 });
                AssertTrue(result.Success, "git " + arguments[0] + ": " + result.StandardError);
                return result.StandardOutput;
            }
        }

        private sealed class StubMissions : IScaffoldMissions
        {
            private readonly Rig _Rig;

            internal StubMissions(Rig rig)
            {
                _Rig = rig;
            }

            public async Task<string> DispatchAsync(AuthContext caller, VesselScaffold scaffold, CancellationToken token = default)
            {
                Mission mission = await _Rig.Fx.Db.Missions.CreateAsync(new Mission("scaffold", scaffold.Instructions) { TenantId = scaffold.TenantId, UserId = scaffold.UserId, Status = MissionStatusEnum.InProgress }, token).ConfigureAwait(false);
                return mission.Id;
            }

            public Task<string?> ResultDirectoryAsync(VesselScaffold scaffold, Mission mission, CancellationToken token = default)
            {
                return Task.FromResult(scaffold.Directory);
            }

            internal async Task EndAsync(string missionId, MissionStatusEnum status)
            {
                Mission mission = (await _Rig.Fx.Db.Missions.ReadAsync(missionId).ConfigureAwait(false))!;
                mission.Status = status;
                await _Rig.Fx.Db.Missions.UpdateAsync(mission).ConfigureAwait(false);
            }
        }
    }
}
