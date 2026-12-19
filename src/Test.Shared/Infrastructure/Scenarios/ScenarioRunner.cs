namespace Test.Shared.Infrastructure.Scenarios
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Triggers;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Takes a reference organization from an empty Admiral to the end of its scenario: makes what the README asks a person to
    /// make, applies the manifest with its authority, plays each step, and checks that nothing is left running and no guard tripped.
    /// </summary>
    public sealed class ScenarioRunner : IDisposable
    {
        private const int _TimeoutMs = 150000;
        private const int _QuietMs = 2500;
        private static readonly TimeSpan _LandingWait = TimeSpan.FromSeconds(20);

        private static readonly AgentRuntimeEnum[] _ScriptedRuntimes = { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Mux, AgentRuntimeEnum.Antigravity };

        private readonly string _Name;
        private readonly OffsetTimeProvider _Clock = new OffsetTimeProvider();
        private readonly Dictionary<string, string> _Conversations = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, TriggerWriteResult> _Triggers = new Dictionary<string, TriggerWriteResult>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _GitHub = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly HashSet<string> _MadeVessels = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, VesselSetup> _Repositories = new Dictionary<string, VesselSetup>(StringComparer.Ordinal);
        private ReleaseRig? _Releases = null;
        private int _Deliveries = 0;

        /// <summary>
        /// The scenario.
        /// </summary>
        public OrganizationScenario Scenario { get; }

        /// <summary>
        /// The Admiral.
        /// </summary>
        public ScriptedAdmiral Admiral { get; private set; } = null!;

        /// <summary>
        /// Plays the parts.
        /// </summary>
        public ScenarioPlayer Player { get; private set; } = null!;

        /// <summary>
        /// The apply of the manifest.
        /// </summary>
        public ManifestApply Apply { get; private set; } = null!;

        private DatabaseDriver Db => Admiral.Server.Server!.Components.Database;

        private StubHttpHandler GitHub => (StubHttpHandler)Admiral.Server.Server!.GitHubHttpHandler!;

        private ScenarioRunner(string name)
        {
            _Name = name;
            Scenario = OrganizationLibrary.Scenario(name);
        }

        /// <summary>
        /// Start an Admiral, make what the scenario needs and apply the manifest.
        /// </summary>
        /// <param name="name">Organization, by its directory.</param>
        /// <returns>The runner.</returns>
        public static async Task<ScenarioRunner> StartAsync(string name)
        {
            ScenarioRunner runner = new ScenarioRunner(name);
            runner.Admiral = await ScriptedAdmiral.StartAsync("org-" + name, s =>
            {
                s.GitHubToken = "not-a-real-token";
                s.Publishing.LoopbackOnly = true;
                s.Publishing.SettleMinutes = 1;
                s.Publishing.ProbeBackoffSeconds = 1;
                if (runner.Scenario.LocalRepositories) s.Scaffolding.LocalRepositoryRoot = TestTemp.NewDirectory("org-remotes");
            }, runner._Clock).ConfigureAwait(false);
            try
            {
                runner.Admiral.Organization.Install(runner.Admiral.Server.Server!, _ScriptedRuntimes);
                runner.Player = new ScenarioPlayer(name, runner.Db, runner.Scenario.Captains);
                runner.Admiral.Organization.Otherwise = runner.Player.Choose;
                await runner.PrepareAsync().ConfigureAwait(false);
                foreach (string beside in runner.Scenario.Beside.Append(name)) await runner.ApplyAsync(beside).ConfigureAwait(false);
                return runner;
            }
            catch
            {
                runner.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Play every step and check the end.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task PlayAsync()
        {
            for (int index = 0; index < Scenario.Steps.Count; index++)
            {
                ScenarioStep step = Scenario.Steps[index];
                string where = _Name + " step " + (index + 1) + " (" + step.Title + ")";
                Player.Expect(step.Parts);
                if (step.Ask != null) await AskAsync(step, where).ConfigureAwait(false);
                if (step.Wake != null) await Admiral.Person.StandingOrders.WakeAsync((await OrderAsync(step.Wake).ConfigureAwait(false)).Id, step.Text).ConfigureAwait(false);
                if (step.Delivery != null) await DeliverAsync(step.Delivery).ConfigureAwait(false);
                if (step.Release != null) await ReleaseAsync(step.Release, where).ConfigureAwait(false);
                if (step.Decide != null) await DecideAsync(step.Decide, where).ConfigureAwait(false);
                await SettleAsync(where).ConfigureAwait(false);
                if (step.Ask != null && step.Answer != null) await AnsweredAsync(step, where).ConfigureAwait(false);
            }

            await CheckEndAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Clone what a repository holds now.
        /// </summary>
        /// <param name="vessel">Repository, by its name in the scenario.</param>
        /// <returns>The folder.</returns>
        public string Clone(string vessel)
        {
            string folder = Path.Combine(TestTemp.NewDirectory("org-result"), vessel);
            AssertEqual(0, LiveServerSetup.Git(null, out string output, "clone", "--branch", "main", _Repositories[vessel].BarePath, folder), output);
            return folder;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Admiral?.Dispose();
            _Releases?.Dispose();
        }

        private async Task PrepareAsync()
        {
            Dictionary<string, Fleet> fleets = new Dictionary<string, Fleet>(StringComparer.Ordinal);
            foreach (string fleet in Scenario.Fleets) fleets[fleet] = (await Admiral.Person.Fleets.CreateAsync(new Fleet { Name = fleet }).ConfigureAwait(false))!;
            foreach (ScenarioVessel row in Scenario.Vessels)
            {
                Vessel vessel = new Vessel { Name = row.Name, FleetId = fleets[row.Fleet].Id, DefaultBranch = "main", LandingMode = row.LandingMode };
                if (row.GitHub != null)
                {
                    vessel.RepoUrl = "https://github.com/" + row.GitHub + ".git";
                    _GitHub[row.Name] = row.GitHub;
                }
                else
                {
                    vessel.RepoUrl = TestGitRepoHelper.CreateBareRepoCopy();
                    vessel.WorkingDirectory = Path.Combine(TestTemp.NewDirectory("org-checkout"), "work");
                    AssertEqual(0, LiveServerSetup.Git(null, out string output, "clone", vessel.RepoUrl, vessel.WorkingDirectory), output);
                    CommitFiles(vessel.WorkingDirectory, row.FilesFrom == null ? row.Files : OrganizationLibrary.Files(_Name, row.FilesFrom));
                }

                Vessel made = (await Admiral.Person.Vessels.CreateAsync(vessel).ConfigureAwait(false))!;
                if (row.GitHub == null) _Repositories[row.Name] = new VesselSetup { Vessel = made, Fleet = fleets[row.Fleet], BarePath = vessel.RepoUrl, WorkingDirectory = vessel.WorkingDirectory! };
                _MadeVessels.Add(row.Name);
            }

            Dictionary<string, string> logins = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string name in Scenario.Logins)
                logins[name] = (await Admiral.Person.RuntimeLogins.CreateAsync(new RuntimeLoginRequest { Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = TestTemp.NewDirectory("org-login") }).ConfigureAwait(false))!.Id;
            foreach (ScenarioCaptain captain in Scenario.Captains)
            {
                Captain made = new Captain { Name = captain.Name, Runtime = captain.Runtime, LoginId = captain.Login == null ? null : logins[captain.Login] };
                if (captain.Runtime != AgentRuntimeEnum.Mux)
                {
                    await Admiral.Person.Captains.CreateAsync(made).ConfigureAwait(false);
                    continue;
                }

                // Saving a Mux captain asks the endpoint of its model, and there is none here.
                made.TenantId = Constants.DefaultTenantId;
                made.RuntimeOptionsJson = "{\"endpoint\":\"local\"}";
                await Db.Captains.CreateAsync(made).ConfigureAwait(false);
            }
            foreach (string skill in Scenario.Skills)
                await Admiral.Person.Skills.CreateAsync(new Skill { Name = skill, Content = "The rules of " + skill + "." }).ConfigureAwait(false);
        }

        private static void CommitFiles(string directory, Dictionary<string, string> files)
        {
            if (files.Count == 0) return;
            foreach (KeyValuePair<string, string> file in files)
            {
                string path = Path.Combine(directory, file.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, file.Value);
            }

            foreach (string[] args in new[] { new[] { "add", "-A" }, new[] { "-c", "user.name=rig", "-c", "user.email=rig@armada.test", "-c", "commit.gpgsign=false", "commit", "-m", "Start" }, new[] { "push", "origin", "HEAD:main" } })
                AssertEqual(0, LiveServerSetup.Git(directory, out string output, args), output);
        }

        private async Task ApplyAsync(string name)
        {
            ManifestApplyRequest request = new ManifestApplyRequest { Manifest = OrganizationLibrary.Text(name, "manifest.yaml"), GrantAuthority = true, Reason = "Try the " + name + " organization." };
            ManifestPlan plan = (await Admiral.Person.Manifest.PreviewAsync(request).ConfigureAwait(false))!;
            AssertTrue(plan.Valid, name + ": " + String.Join(" | ", plan.Errors.Select(e => e.Line + ": " + e.Message)));
            Apply = (await Admiral.Person.Manifest.ApplyAsync(request).ConfigureAwait(false))!;
            AssertEqual(ManifestApplyStatusEnum.Applied, Apply.Status, name + ": " + String.Join(" | ", Apply.Steps.Where(s => s.Outcome != ManifestStepOutcomeEnum.Applied).Select(s => s.Kind + " " + s.EmployeeName + " " + s.Outcome + " " + s.Message)));
            AssertEqual("", String.Join(" | ", Apply.Checklist.Select(i => i.Kind + ": " + i.Text)), name + ": the scenario made everything the manifest names");
            ManifestPlan again = (await Admiral.Person.Manifest.PreviewAsync(request).ConfigureAwait(false))!;
            AssertEqual("", String.Join(" | ", again.Steps.Select(s => s.Kind + " " + s.EmployeeName)), name + ": applied twice is applied once");
        }

        private async Task AskAsync(ScenarioStep step, string where)
        {
            Employee executive = (await Admiral.Person.Employees.GetByNameAsync(step.Ask!).ConfigureAwait(false)) ?? throw new InvalidOperationException(where + ": no employee " + step.Ask);
            if (!_Conversations.TryGetValue(executive.Id, out string? conversation))
            {
                conversation = (await Admiral.Person.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = executive.Id, Title = _Name, Shared = true }).ConfigureAwait(false))!.Id;
                _Conversations[executive.Id] = conversation;
            }

            await Admiral.Person.Conversations.SendMessageAsync(conversation, step.Text ?? "").ConfigureAwait(false);
        }

        private async Task AnsweredAsync(ScenarioStep step, string where)
        {
            Employee executive = (await Admiral.Person.Employees.GetByNameAsync(step.Ask!).ConfigureAwait(false))!;
            ConversationMessagePage page = (await Admiral.Person.Conversations.EnumerateMessagesAsync(_Conversations[executive.Id]).ConfigureAwait(false))!;
            List<string> answers = page.Messages.Where(m => m.Role == ConversationMessageRoleEnum.Assistant).Select(m => m.ContentText ?? "").ToList();
            AssertTrue(answers.Any(a => a.Contains(step.Answer!, StringComparison.Ordinal)), where + ": the person reads '" + step.Answer + "'. The answers: " + String.Join(" || ", answers));
        }

        private async Task<StandingOrder> OrderAsync(string title)
        {
            List<StandingOrder> orders = (await Admiral.Person.StandingOrders.EnumerateAsync(new StandingOrderEnumerateRequest { MaxResults = 100 }).ConfigureAwait(false))!.Objects;
            return orders.SingleOrDefault(o => o.Definition.Title == title) ?? throw new InvalidOperationException("no standing order " + title + " among " + String.Join(", ", orders.Select(o => o.Definition.Title)));
        }

        private async Task DeliverAsync(ScenarioDelivery delivery)
        {
            if (!_Triggers.TryGetValue(delivery.Trigger, out TriggerWriteResult? trigger))
            {
                trigger = (await Admiral.Person.Triggers.CreateAsync(new TriggerWriteRequest
                {
                    Name = delivery.Trigger, Kind = delivery.Kind, TargetKind = delivery.Target, Employee = delivery.Employee, Filter = delivery.Filter, AuthorityKinds = delivery.Authority,
                    StandingOrderId = delivery.Order == null ? null : (await OrderAsync(delivery.Order).ConfigureAwait(false)).Id
                }).ConfigureAwait(false))!;
                _Triggers[delivery.Trigger] = trigger;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(delivery.Payload?.ToJsonString() ?? "{}");
            using HttpClient sender = new HttpClient { BaseAddress = new Uri(Admiral.Server.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, trigger.Trigger.WebhookPath) { Content = new ByteArrayContent(bytes) };
            request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            if (delivery.Kind == TriggerKindEnum.GitHub)
            {
                request.Headers.Add(TriggerSignature.GitHubHeader, TriggerSignature.SignGitHub(trigger.SigningSecret!, bytes));
                request.Headers.Add(TriggerSignature.GitHubEventHeader, delivery.Event);
                request.Headers.Add(TriggerSignature.GitHubDeliveryHeader, _Name + "-" + (++_Deliveries));
            }
            else
            {
                request.Headers.Add(TriggerSignature.ArmadaHeader, TriggerSignature.SignArmada(trigger.SigningSecret!, _Clock.GetUtcNow().ToUnixTimeSeconds(), bytes));
            }

            using HttpResponseMessage response = await sender.SendAsync(request).ConfigureAwait(false);
            AssertEqual(202, (int)response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            // The trigger has been quiet long enough for its batch to start.
            _Clock.Advance(TimeSpan.FromSeconds(61));
        }

        // A person adds the registries with their keys and grants, starts the release and approves the version it proposes.
        private async Task ReleaseAsync(ScenarioRelease release, string where)
        {
            Employee publisher = (await Admiral.Person.Employees.GetByNameAsync(release.Employee).ConfigureAwait(false))!;
            _Releases = await ReleaseRig.OnAsync(Admiral, _Repositories[release.Vessel], publisher).ConfigureAwait(false);
            string vesselId = _Repositories[release.Vessel].Vessel.Id;
            Player.Special = async (run, mission) =>
            {
                if (mission.Duty != DutyEnum.Release && (mission.Duty != DutyEnum.Judge || mission.VesselId != vesselId)) return false;
                await _Releases.PlayAsync(run, mission.Duty!.Value).ConfigureAwait(false);
                return true;
            };
            foreach (RegistryKindEnum kind in release.Registries) await _Releases.RegistryAsync(kind, kind != RegistryKindEnum.NuGet).ConfigureAwait(false);
            string id = await _Releases.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await _Releases.RestAsync(id).ConfigureAwait(false);
            AssertEqual(ReleaseRunStateEnum.Completed, ended.State, where + ": " + ended.Message + " " + String.Join("; ", _Releases.Asked.Concat(Player.Errors)) + "\n" + Tale());
        }

        private async Task DecideAsync(ScenarioDecision decision, string where)
        {
            foreach (string repository in _GitHub.Values)
            {
                for (int number = 1; number <= 40; number++)
                {
                    GitHub.Json("GET", "/repos/" + repository + "/issues/" + number, "{\"number\":" + number + "}");
                    GitHub.Json("POST", "/repos/" + repository + "/issues/" + number + "/comments", "{\"id\":9,\"html_url\":\"https://github.example/c9\"}", System.Net.HttpStatusCode.Created);
                }
            }

            List<InboxItem> items = (await Admiral.Person.Inbox.GetAsync().ConfigureAwait(false))!;
            InboxItem? item = items.FirstOrDefault(i => i.Kind == decision.Kind && (decision.Contains == null || (i.Title + " " + i.Detail).Contains(decision.Contains, StringComparison.Ordinal)));
            AssertTrue(item != null, where + ": Needs You holds a " + decision.Kind + " with '" + decision.Contains + "'. It holds: " + String.Join(" || ", items.Select(i => i.Kind + ": " + i.Title + " " + i.Detail)));
            await Admiral.Person.Inbox.AnswerAsync(item!.EntityId ?? item.Id, new InboxAnswerRequest { Option = decision.Option, Reason = decision.Reason, Choice = decision.Choice, Confirm = true }).ConfigureAwait(false);
        }

        // Over when every part was played and for a while nothing runs, waits in a queue or is being dispatched.
        private async Task SettleAsync(string where)
        {
            DateTime? quietSince = null;
            string open = "";
            bool settled = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                AssertTrue(Player.Errors.IsEmpty, where + ": " + String.Join(" || ", Player.Errors) + "\n" + Tale());
                open = await OpenWorkAsync().ConfigureAwait(false);
                if (open.Length > 0) quietSince = null;
                else quietSince ??= DateTime.UtcNow;
                return quietSince != null && (DateTime.UtcNow - quietSince.Value).TotalMilliseconds > _QuietMs;
            }, _TimeoutMs).ConfigureAwait(false);
            AssertTrue(settled, where + " did not come to an end: " + open + "\n" + Tale());
        }

        private async Task<string> OpenWorkAsync()
        {
            List<string> open = Player.Waiting().Select(p => "nobody played " + p).ToList();
            if (Player.Busy) open.Add("a captain runs");
            foreach (TurnStateEnum state in new[] { TurnStateEnum.Queued, TurnStateEnum.Running })
                open.AddRange((await Db.Turns.EnumerateByStateAsync(state, 50).ConfigureAwait(false)).Select(t => "turn " + t.Id + " " + t.State));
            open.AddRange((await Db.Wakes.EnumerateOpenAsync(50).ConfigureAwait(false)).Select(w => "wake " + w.Id + " " + w.State));
            // A repository takes the next mission when the change before it has landed, and that may wait for a person.
            List<Mission> missions = await Db.Missions.EnumerateAsync().ConfigureAwait(false);
            HashSet<string?> held = missions.Where(m => m.VesselId != null && MissionEnds.IsAtRest(m.Status) && !MissionStateMachine.IsTerminal(m.Status)).Select(m => m.VesselId).ToHashSet();
            open.AddRange(missions.Where(m => !MissionEnds.IsAtRest(m.Status) && !(m.Status == MissionStatusEnum.Pending && held.Contains(m.VesselId))).Select(m => "mission " + m.Title + " of " + m.EmployeeName + " " + m.Status));
            // Finished work lands a moment later on a busy machine. Work that waits for a person stays as it is past this time.
            open.AddRange(missions.Where(m => m.Status == MissionStatusEnum.WorkProduced && DateTime.UtcNow - m.LastUpdateUtc < _LandingWait).Select(m => "mission " + m.Title + " lands"));
            return String.Join("; ", open);
        }

        private async Task CheckEndAsync()
        {
            ScenarioEnd end = Scenario.End;
            GuardEventEnumerateRequest all = new GuardEventEnumerateRequest { MaxResults = 100 };
            List<GuardEvent> trips = (await Admiral.Person.Guards.EnumerateEventsAsync(all).ConfigureAwait(false))!.Objects;
            AssertEqual("", String.Join(" | ", trips.Select(t => JsonHelper.Serialize(t))), _Name + ": no guard trips in the ordinary run (R5)");
            AssertTrue(Admiral.Organization.Errors.IsEmpty, _Name + ": " + String.Join(" | ", Admiral.Organization.Errors));

            List<string> employees = OrganizationLibrary.Manifest(_Name).Manifest!.Employees.Select(e => e.Name).ToList();
            AssertEqual(Sorted(end.Idle), Sorted(employees.Where(e => !Player.Worked.ContainsKey(e))), _Name + ": who had nothing to do. " + Tale());

            List<Mission> missions = await Db.Missions.EnumerateAsync().ConfigureAwait(false);
            AssertEqual(Counted(end.Missions), Counted(missions.Where(m => m.Status == MissionStatusEnum.Complete).GroupBy(m => m.EmployeeName ?? "Armada").ToDictionary(g => g.Key, g => g.Count())),
                _Name + ": completed missions. The rest: " + String.Join(" | ", missions.Where(m => m.Status != MissionStatusEnum.Complete).Select(m => m.Title + " of " + (m.EmployeeName ?? "Armada") + " " + m.Status + " " + m.FailureReason)));
            List<Wake> wakes = (await Admiral.Person.Wakes.EnumerateAsync(new WakeEnumerateRequest { MaxResults = 100 }).ConfigureAwait(false))!.Objects;
            AssertEqual(Counted(end.Wakes), Counted(wakes.GroupBy(w => w.Outcome?.ToString() ?? w.State.ToString()).ToDictionary(g => g.Key, g => g.Count())), _Name + ": wakes by outcome. " + String.Join(" | ", wakes.Select(w => w.Outcome + " " + w.Summary)));
            List<Report> reports = (await Admiral.Person.Reports.EnumerateAsync(new ReportEnumerateRequest { MaxResults = 100 }).ConfigureAwait(false))!.Objects;
            AssertEqual(Sorted(end.Reports), Sorted(reports.Select(r => r.Title)), _Name + ": reports");
            List<InboxItem> needsYou = (await Admiral.Person.Inbox.GetAsync().ConfigureAwait(false))!;
            AssertEqual(Counted(end.NeedsYou), Counted(needsYou.GroupBy(i => i.Kind).ToDictionary(g => g.Key, g => g.Count())), _Name + ": left in Needs You. " + String.Join(" | ", needsYou.Select(i => i.Title + " " + i.Detail)));
            AssertEqual(end.Posts, GitHub.Log.Count(r => r.Method == "POST" && r.Path.EndsWith("/comments", StringComparison.Ordinal)), _Name + ": comments posted");
            AssertEqual(Sorted(end.NewVessels), Sorted((await Db.Vessels.EnumerateAsync().ConfigureAwait(false)).Select(v => v.Name).Where(n => !_MadeVessels.Contains(n))), _Name + ": new vessels");
            foreach (AgentRuntimeEnum runtime in end.Runtimes) AssertTrue(Player.PlayedOn.ContainsKey(runtime), _Name + ": a captain on " + runtime + " did a part");
            List<PublishIntent> published = new List<PublishIntent>();
            foreach (ReleaseRun run in await AllReleasesAsync().ConfigureAwait(false)) published.AddRange(await Db.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId).ConfigureAwait(false));
            AssertEqual(Sorted(end.Published), Sorted(published.Where(i => i.State == PublishIntentStateEnum.Confirmed).Select(i => i.Package + " " + i.Version)), _Name + ": published once each");
            List<AgentTask> unfinished = await Db.AgentTasks.EnumerateUnfinishedAsync(50).ConfigureAwait(false);
            AssertEqual("", String.Join(" | ", unfinished.Select(t => t.Id + " " + t.State)), _Name + ": no assignment is left open. " + Tale());
        }

        private async Task<List<ReleaseRun>> AllReleasesAsync()
        {
            List<ReleaseRun> runs = new List<ReleaseRun>();
            foreach (Release release in await Db.Releases.EnumerateAllAsync(new ReleaseQuery()).ConfigureAwait(false))
                if (await Db.ReleaseRuns.ReadAsync(release.Id).ConfigureAwait(false) is ReleaseRun run) runs.Add(run);
            return runs;
        }

        private string Tale()
        {
            return "What ran:\n" + String.Join("\n", Player.Story);
        }

        private static string Sorted(IEnumerable<string> names)
        {
            return String.Join(", ", names.OrderBy(n => n, StringComparer.Ordinal));
        }

        private static string Counted(Dictionary<string, int> counts)
        {
            return String.Join(", ", counts.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => c.Key + " " + c.Value));
        }
    }
}
