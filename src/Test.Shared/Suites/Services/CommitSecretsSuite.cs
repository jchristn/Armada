namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Nothing is pushed or merged whose commits hold the value of a secret that the work was given (AG-11.4): with real git, in each
    /// landing mode and in the merge queue. A release and a Harbor are in E2E.HarborRelease. The values open nothing.
    /// </summary>
    public sealed class CommitSecretsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.CommitSecrets";
        private static readonly string _Tenant = Constants.DefaultTenantId;

        private readonly LoggingModule _Logging = LocalLogging.Create(true);

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            _Logging.Settings.EnableConsole = false;
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (LandingModeEnum mode in new[] { LandingModeEnum.LocalMerge, LandingModeEnum.MergeAndPush, LandingModeEnum.PullRequest })
                cases.Add(Case("landing_" + mode.ToString().ToLowerInvariant(), mode + ": a value that a later commit removed stops the landing, and rewritten work lands", db => LandingAsync(db, mode)));
            cases.Add(Case("queue", "The merge queue fails an entry that holds a value, says which, and lands it once it is rewritten", QueueAsync));
            cases.Add(Case("queue_batch", "One bad entry does not stop the others of its batch", QueueBatchAsync));
            cases.Add(Case("encodings", "The value is found in each usual encoding, in a commit message, in a file name and in a merge", EncodingsAsync));
            cases.Add(Case("no_false_alarm", "A part of a value, a short value, a moved line, the value of other work and a value that is public already stop nothing", NoFalseAlarmAsync));
            cases.Add(Case("short_value", "A value as short as a Harbor or a run may be given (8 characters) is found in a commit (O-33)", ShortValueAsync));
            cases.Add(Case("other_route", "A commit that one route of a vessel was refused for stays refused for every other route of that vessel (O-32)", OtherRouteAsync));
            cases.Add(Case("replaced", "Replacing the key alone does not free a commit that was found", ReplacedAsync));
            cases.Add(Case("stopped_mission", "The work that a stop commits is kept and not pushed when it holds a value, and pushed when it does not", StoppedMissionAsync));
            cases.Add(Case("bound", "When the size or the time runs out, or a value cannot be read, nothing is pushed and the reason is told", BoundAsync));
            return new TestSuiteDescriptor(SuiteId, "Secrets in commits", cases);
        }

        private async Task LandingAsync(TestDatabase db, LandingModeEnum mode)
        {
            RealLandingFixture f = await RealLandingFixture.CreateAsync(db.Driver, mode).ConfigureAwait(false);
            f.Handler.CommitSecrets = Check(db);
            f.Git.GhExecutable = Gh();
            string value = SecretGrantFixture.Canary();
            await GiveAsync(db, "deploy-key", value, f.Mission).ConfigureAwait(false);
            string dock = f.Dock.WorktreePath!;
            await IdentityAsync(dock).ConfigureAwait(false);
            string bad = await HarborDockGitFixture.CommitFileAsync(dock, "config.env", "KEY=" + value + "\n", "Add configuration").ConfigureAwait(false);
            f.Mission.CommitHash = await HarborDockGitFixture.CommitFileAsync(dock, "config.env", "KEY=\n", "Take it out").ConfigureAwait(false);
            await db.Driver.Missions.UpdateAsync(f.Mission).ConfigureAwait(false);
            string main = f.Repos.OriginHead("main");
            string local = await HarborDockGitFixture.GitAsync(f.Repos.Work, "rev-parse", "main").ConfigureAwait(false);

            for (int i = 0; i < 2; i++)
            {
                await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock).ConfigureAwait(false);
                f.Mission = (await db.Driver.Missions.ReadAsync(f.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.LandingFailed, f.Mission.Status, f.Mission.FailureReason);
                AssertContains("deploy-key is in config.env, in commit " + bad.Substring(0, 12), f.Mission.FailureReason ?? "");
                AssertEqual(MissionFailureKindEnum.Boundary, f.Mission.FailureKind);
                AssertEqual(main, f.Repos.OriginHead("main"), "nothing was pushed");
                AssertEqual(local, await HarborDockGitFixture.GitAsync(f.Repos.Work, "rev-parse", "main").ConfigureAwait(false), "or merged");
                AssertNull(await HarborDockGitFixture.ResolveAsync(f.Repos.Origin, "refs/heads/" + f.Dock.BranchName).ConfigureAwait(false), "not the branch either");
                AssertNotNull(await HarborDockGitFixture.ResolveAsync(f.Repos.VesselRepo, "refs/heads/" + f.Dock.BranchName).ConfigureAwait(false), "the work is kept");
                InboxItem item = await NeedsYouAsync(db, f.Mission.Id).ConfigureAwait(false);
                AssertContains("Replace the key", item.Detail ?? "");
                AssertFalse(JsonHelper.Serialize(item).Contains(value, StringComparison.Ordinal), "never the value");
                // Asking again, as Retry landing does, looks again.
                f.Mission.Status = MissionStatusEnum.WorkProduced;
                await db.Driver.Missions.UpdateAsync(f.Mission).ConfigureAwait(false);
            }

            await HarborDockGitFixture.GitAsync(dock, "reset", "-q", "--hard", f.WorkCommit).ConfigureAwait(false);
            f.Mission.CommitHash = f.WorkCommit;
            await db.Driver.Missions.UpdateAsync(f.Mission).ConfigureAwait(false);
            await f.Handler.HandleMissionCompleteAsync(f.Mission, f.Dock).ConfigureAwait(false);
            f.Mission = (await db.Driver.Missions.ReadAsync(f.Mission.Id).ConfigureAwait(false))!;
            AssertEqual(mode == LandingModeEnum.PullRequest ? MissionStatusEnum.PullRequestOpen : MissionStatusEnum.Complete, f.Mission.Status, f.Mission.FailureReason);
        }

        private async Task QueueAsync(TestDatabase db)
        {
            MergeQueueRepoSet repos = MergeQueueRepoSet.Create();
            string value = SecretGrantFixture.Canary();
            repos.PushBranch("feature/x", "x.txt", "key " + value + "\n");
            string bad = repos.VesselHead("feature/x");
            repos.ExtendBranch("feature/x", "x.txt", "no key\n");
            MergeQueueService queue = Queue(db, 1);
            Mission mission = await MissionAsync(db, repos).ConfigureAwait(false);
            await GiveAsync(db, "queue-key", value, mission).ConfigureAwait(false);
            string main = repos.OriginHead("main");
            MergeEntry entry = await queue.EnqueueAsync(new MergeEntry("feature/x", "main") { TenantId = _Tenant, VesselId = repos.VesselId, MissionId = mission.Id }).ConfigureAwait(false);
            entry = (await queue.ProcessSingleAsync(entry.Id).ConfigureAwait(false))!;
            AssertEqual(MergeStatusEnum.Failed, entry.Status, entry.TestOutput);
            AssertContains("queue-key is in x.txt, in commit " + bad.Substring(0, 12), entry.TestOutput ?? "");
            AssertEqual(main, repos.OriginHead("main"));
            mission = (await db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
            AssertEqual(MissionStatusEnum.LandingFailed, mission.Status);
            AssertContains("queue-key", (await NeedsYouAsync(db, mission.Id).ConfigureAwait(false)).Detail ?? "");

            repos.PushBranch("feature/y", "x.txt", "no key\n");
            entry = await queue.EnqueueAsync(new MergeEntry("feature/y", "main") { TenantId = _Tenant, VesselId = repos.VesselId, MissionId = mission.Id }).ConfigureAwait(false);
            entry = (await queue.ProcessSingleAsync(entry.Id).ConfigureAwait(false))!;
            AssertEqual(MergeStatusEnum.Landed, entry.Status, entry.TestOutput);

            // An entry that no mission made: every key that a run on the vessel was given counts.
            repos.PushBranch("feature/z", "z.txt", "key " + value + "\n");
            entry = await queue.EnqueueAsync(new MergeEntry("feature/z", "main") { TenantId = _Tenant, VesselId = repos.VesselId }).ConfigureAwait(false);
            entry = (await queue.ProcessSingleAsync(entry.Id).ConfigureAwait(false))!;
            AssertEqual(MergeStatusEnum.Failed, entry.Status, entry.TestOutput);
            AssertContains("Nothing was pushed or merged. The value of the secret queue-key is in z.txt", (await NeedsYouAsync(db, entry.Id).ConfigureAwait(false)).Detail ?? "");
        }

        private async Task QueueBatchAsync(TestDatabase db)
        {
            MergeQueueRepoSet repos = MergeQueueRepoSet.Create();
            string value = SecretGrantFixture.Canary();
            MergeQueueService queue = Queue(db, 3);
            List<MergeEntry> entries = new List<MergeEntry>();
            foreach (string name in new[] { "a", "b", "c" })
            {
                repos.PushBranch("feature/" + name, name + ".txt", name == "b" ? value : name);
                Mission mission = await MissionAsync(db, repos).ConfigureAwait(false);
                if (name == "b") await GiveAsync(db, "batch-key", value, mission).ConfigureAwait(false);
                entries.Add(await queue.EnqueueAsync(new MergeEntry("feature/" + name, "main") { TenantId = _Tenant, VesselId = repos.VesselId, MissionId = mission.Id, Priority = entries.Count + 1, TestCommand = "check" }).ConfigureAwait(false));
            }

            queue.LocalVerificationCommands = new FakeHostCommandExecutor { Handler = _ => new HostCommandResult { ExitCode = 0 } };
            await queue.ProcessQueueAsync().ConfigureAwait(false);
            List<string> states = new List<string>();
            foreach (MergeEntry entry in entries) states.Add((await queue.GetAsync(entry.Id).ConfigureAwait(false))!.Status.ToString());
            AssertEqual("Landed Failed Landed", String.Join(" ", states));
            AssertEqual("True False True", String.Join(" ", new[] { "a", "b", "c" }.Select(n => repos.OriginHasFile("main", n + ".txt"))));
        }

        private async Task EncodingsAsync(TestDatabase db)
        {
            string value = SecretGrantFixture.Canary();
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            Mission mission = await GivenAsync(db, "key", value).ConfigureAwait(false);
            Dictionary<string, string> forms = new Dictionary<string, string>
            {
                ["plain"] = value, ["base64"] = Convert.ToBase64String(bytes), ["basic"] = Convert.ToBase64String(Encoding.UTF8.GetBytes("user:" + value)), ["hex"] = Convert.ToHexString(bytes).ToLowerInvariant(), ["url"] = Uri.EscapeDataString(value)
            };
            List<string> missed = new List<string>();
            foreach (KeyValuePair<string, string> form in forms)
            {
                string repository = await RepositoryAsync().ConfigureAwait(false);
                string start = await HarborDockGitFixture.GitAsync(repository, "rev-parse", "HEAD").ConfigureAwait(false);
                string commit = await HarborDockGitFixture.CommitFileAsync(repository, "it.txt", "a\nsaid: \"" + form.Value + "\"\nb\n", "Work").ConfigureAwait(false);
                CommitSecretHold? hold = await Check(db).FindAsync(CommitSecretWork.Of(mission), null, repository, commit, new[] { start }).ConfigureAwait(false);
                if (hold?.File != "it.txt" || hold.Commit != commit) missed.Add(form.Key);
            }

            AssertEqual("", String.Join(", ", missed), "found in each form");

            string repo = await RepositoryAsync().ConfigureAwait(false);
            string first = await HarborDockGitFixture.GitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false);
            string told = await HarborDockGitFixture.CommitFileAsync(repo, "it.txt", "a", "Use " + value).ConfigureAwait(false);
            CommitSecretHold? message = await Check(db).FindAsync(CommitSecretWork.Of(mission), null, repo, told, new[] { first }).ConfigureAwait(false);
            AssertTrue(message != null && message.File == null, "in the message");
            AssertContains("is in the message of commit", message!.ToMessage().Text);

            repo = await RepositoryAsync().ConfigureAwait(false);
            first = await HarborDockGitFixture.GitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(repo, "checkout", "-q", "-b", "side").ConfigureAwait(false);
            await HarborDockGitFixture.CommitFileAsync(repo, "both.txt", "side\n", "Side").ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(repo, "checkout", "-q", "-").ConfigureAwait(false);
            await HarborDockGitFixture.CommitFileAsync(repo, "both.txt", "main\n", "Main").ConfigureAwait(false);
            await HarborDockGitFixture.TryGitAsync(repo, "merge", "-q", "side").ConfigureAwait(false);
            string merge = await HarborDockGitFixture.CommitFileAsync(repo, "both.txt", "main\n" + value + "\nside\n", "Merge").ConfigureAwait(false);
            CommitSecretHold? merged = await Check(db).FindAsync(CommitSecretWork.Of(mission), null, repo, merge, new[] { first }).ConfigureAwait(false);
            AssertEqual(merge + " both.txt", merged?.Commit + " " + merged?.File, "what the merge itself added");

            repo = await RepositoryAsync().ConfigureAwait(false);
            first = await HarborDockGitFixture.GitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false);
            string plain = "name-" + Guid.NewGuid().ToString("N");
            mission = await GivenAsync(db, "name-key", plain).ConfigureAwait(false);
            string named = await HarborDockGitFixture.CommitFileAsync(repo, plain + ".txt", "a", "Work").ConfigureAwait(false);
            CommitSecretHold? name = await Check(db).FindAsync(CommitSecretWork.Of(mission), null, repo, named, new[] { first }).ConfigureAwait(false);
            AssertTrue(name?.File != null && !name.File.Contains(plain, StringComparison.Ordinal), "found in the name of a file, which is told without it: " + name?.File);
        }

        private async Task NoFalseAlarmAsync(TestDatabase db)
        {
            string value = SecretGrantFixture.Canary();
            string account = "{\n  \"type\": \"service_account\",\n  \"auth_uri\": \"https://accounts.example.invalid/o/oauth2/auth\",\n  \"private\": \"" + value + "\"\n}";
            Mission mission = await GivenAsync(db, "account", account).ConfigureAwait(false);
            await GiveAsync(db, "pin", "hunter2", mission).ConfigureAwait(false);
            string other = SecretGrantFixture.Canary();
            await GivenAsync(db, "other", other).ConfigureAwait(false);
            string known = SecretGrantFixture.Canary();
            await GiveAsync(db, "known", known, mission).ConfigureAwait(false);

            string repo = await RepositoryAsync().ConfigureAwait(false);
            string start = await HarborDockGitFixture.CommitFileAsync(repo, "public.txt", "one\n" + known + "\ntwo\n", "Public already").ConfigureAwait(false);
            await HarborDockGitFixture.CommitFileAsync(repo, "example.json", "{\n  \"type\": \"service_account\",\n  \"auth_uri\": \"https://accounts.example.invalid/o/oauth2/auth\",\n  \"private\": \"...\"\n}", "An example").ConfigureAwait(false);
            await HarborDockGitFixture.CommitFileAsync(repo, "words.txt", "hunter2 " + value.Substring(0, 20) + " " + other + "\n", "Words").ConfigureAwait(false);
            string head = await HarborDockGitFixture.CommitFileAsync(repo, "public.txt", "two\none\n" + known + "\n", "Move lines").ConfigureAwait(false);
            CommitSecretHold? hold = await Check(db).FindAsync(CommitSecretWork.Of(mission), null, repo, head, new[] { start }).ConfigureAwait(false);
            AssertNull(hold, hold?.ToMessage().Text);
        }

        private async Task ShortValueAsync(TestDatabase db)
        {
            string value = "Kq7#mZ2!";
            AssertEqual(DeliveredSecretForms.MinLength, value.Length, "the shortest value that is delivered");
            Mission mission = await GivenAsync(db, "short", value).ConfigureAwait(false);
            string repo = await RepositoryAsync().ConfigureAwait(false);
            string start = await HarborDockGitFixture.GitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false);
            string head = await HarborDockGitFixture.CommitFileAsync(repo, "a.txt", "token = " + value + "\n", "Work").ConfigureAwait(false);
            CommitSecretHold? hold = await Check(db).FindAsync(CommitSecretWork.Of(mission), null, repo, head, new[] { start }).ConfigureAwait(false);
            AssertNotNull(hold, "a value of " + value.Length + " characters in a commit");
            AssertEqual(head, hold!.Commit);
        }

        private async Task OtherRouteAsync(TestDatabase db)
        {
            Vessel vessel = await db.Driver.Vessels.CreateAsync(new Vessel("route-" + Guid.NewGuid().ToString("N"), "https://example.invalid/r.git") { TenantId = _Tenant, DefaultBranch = "main" }).ConfigureAwait(false);
            Mission found = await db.Driver.Missions.CreateAsync(new Mission("Found") { TenantId = _Tenant, VesselId = vessel.Id, Status = MissionStatusEnum.WorkProduced }).ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await GiveAsync(db, "route", value, found).ConfigureAwait(false);
            string repo = await RepositoryAsync().ConfigureAwait(false);
            string start = await HarborDockGitFixture.GitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false);
            string head = await HarborDockGitFixture.CommitFileAsync(repo, "a.txt", value, "Work").ConfigureAwait(false);
            AssertEqual(head, (await Check(db).FindAsync(CommitSecretWork.Of(found), null, repo, head, new[] { start }).ConfigureAwait(false))?.Commit, "the route that was given the value");

            Mission other = await db.Driver.Missions.CreateAsync(new Mission("Other") { TenantId = _Tenant, VesselId = vessel.Id, Status = MissionStatusEnum.WorkProduced }).ConfigureAwait(false);
            CommitSecretHold? hold = await Check(db).FindAsync(CommitSecretWork.Of(other), null, repo, head, new[] { start }).ConfigureAwait(false);
            AssertEqual(head, hold?.Commit, "another mission of the vessel, which was given nothing, pushing the same commit");
            AssertEqual("route", hold!.SecretName);
            Vessel second = await db.Driver.Vessels.CreateAsync(new Vessel("route-" + Guid.NewGuid().ToString("N"), "https://example.invalid/s.git") { TenantId = _Tenant, DefaultBranch = "main" }).ConfigureAwait(false);
            Mission elsewhere = await db.Driver.Missions.CreateAsync(new Mission("Elsewhere") { TenantId = _Tenant, VesselId = second.Id, Status = MissionStatusEnum.WorkProduced }).ConfigureAwait(false);
            AssertNull(await Check(db).FindAsync(CommitSecretWork.Of(elsewhere), null, repo, head, new[] { start }).ConfigureAwait(false), "a mission of another vessel is not held by it");
        }

        private async Task ReplacedAsync(TestDatabase db)
        {
            string value = SecretGrantFixture.Canary();
            Mission mission = await GivenAsync(db, "key", value).ConfigureAwait(false);
            Secret secret = (await Vault(db).ReadAsync(_Tenant, "key").ConfigureAwait(false))!;
            string repo = await RepositoryAsync().ConfigureAwait(false);
            string start = await HarborDockGitFixture.GitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false);
            string head = await HarborDockGitFixture.CommitFileAsync(repo, "a.txt", value, "Work").ConfigureAwait(false);
            CommitSecretWork work = CommitSecretWork.Of(mission);
            AssertNotNull(await Check(db).FindAsync(work, null, repo, head, new[] { start }).ConfigureAwait(false));
            await Vault(db).UpdateAsync(secret, null, null, SecretGrantFixture.Canary(), Constants.DefaultUserId).ConfigureAwait(false);
            AssertEqual(head, (await Check(db).FindAsync(work, null, repo, head, new[] { start }).ConfigureAwait(false))?.Commit, "the commit still holds the old key");
            await HarborDockGitFixture.GitAsync(repo, "reset", "-q", "--hard", start).ConfigureAwait(false);
            head = await HarborDockGitFixture.CommitFileAsync(repo, "a.txt", "clean", "Work").ConfigureAwait(false);
            AssertNull(await Check(db).FindAsync(work, null, repo, head, new[] { start }).ConfigureAwait(false), "rewritten");
        }

        private async Task StoppedMissionAsync(TestDatabase db)
        {
            string value = SecretGrantFixture.Canary();
            string origin = TestTemp.NewDirectory("commit-secrets-origin");
            await HarborDockGitFixture.GitAsync(origin, "init", "-q", "--bare").ConfigureAwait(false);
            Vessel vessel = await db.Driver.Vessels.CreateAsync(new Vessel("stop-" + Guid.NewGuid().ToString("N"), origin) { TenantId = _Tenant, DefaultBranch = "main" }).ConfigureAwait(false);
            string repository = await RepositoryAsync().ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(repository, "branch", "-M", "main").ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(repository, "remote", "add", "origin", origin).ConfigureAwait(false);
            await HarborDockGitFixture.GitAsync(repository, "push", "-q", "origin", "main").ConfigureAwait(false);
            foreach (bool holds in new[] { true, false })
            {
                // The dock is a worktree, which the stop reclaims; the branch stays in the repository.
                string branch = "armada/stop-" + (holds ? "holds" : "clean");
                string dock = Path.Combine(TestTemp.NewDirectory("commit-secrets-dock"), "dock");
                await HarborDockGitFixture.GitAsync(repository, "worktree", "add", "-q", "-b", branch, dock).ConfigureAwait(false);
                File.WriteAllText(Path.Combine(dock, "wip.txt"), holds ? "token=" + value + "\n" : "half done\n");

                Mission mission = await db.Driver.Missions.CreateAsync(new Mission("Stopped") { TenantId = _Tenant, VesselId = vessel.Id, Status = MissionStatusEnum.InProgress, EmployeeName = "Worker" }).ConfigureAwait(false);
                if (holds) await GiveAsync(db, "stop-key", value, mission).ConfigureAwait(false);
                Dock record = await db.Driver.Docks.CreateAsync(new Dock(vessel.Id) { TenantId = _Tenant, WorktreePath = dock, BranchName = branch, Active = true }).ConfigureAwait(false);
                Captain captain = await CaptainAssignmentFixture.CreateAsync(db.Driver, new Captain("stopper-" + holds) { TenantId = _Tenant, State = CaptainStateEnum.Working, Assignment = new Mission { Id = mission.Id, DockId = record.Id } }).ConfigureAwait(false);
                mission.DockId = record.Id;
                mission.CaptainId = captain.Id;
                await db.Driver.Missions.UpdateAsync(mission).ConfigureAwait(false);

                ArmadaSettings settings = new ArmadaSettings { DocksDirectory = TestTemp.NewDirectory("stop_docks"), ReposDirectory = TestTemp.NewDirectory("stop_repos"), LogDirectory = TestTemp.NewDirectory("stop_logs") };
                using RecordingDockService docks = new RecordingDockService(db.Driver);
                CaptainService captains = new CaptainService(_Logging, db.Driver, settings, new GitService(_Logging), docks) { CommitSecrets = Check(db) };
                await captains.RecallAsync(captain.Id, null, new OperatorStopContext(OperatorStopContext.SourceRestStopCaptain, "usr_stop")).ConfigureAwait(false);

                Mission stopped = (await db.Driver.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertEqual(1, docks.Reclaimed.Count, "the dock is reclaimed");
                string wip = (await HarborDockGitFixture.ResolveAsync(repository, "refs/heads/" + branch).ConfigureAwait(false))!;
                AssertTrue(await HarborDockGitFixture.TreeHasFileAsync(repository, wip, "wip.txt").ConfigureAwait(false), "the work is kept on its branch");
                ArmadaEvent evt = (await db.Driver.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false)).Single(e => e.EventType == "mission.stopped_by_operator");
                OperatorStopEventPayload payload = JsonHelper.Deserialize<OperatorStopEventPayload>(evt.Payload!)!;
                AssertEqual(wip, payload.WipCommitHash);
                string? pushed = await HarborDockGitFixture.ResolveAsync(origin, "refs/heads/" + branch).ConfigureAwait(false);
                if (holds)
                {
                    AssertNull(pushed, "not pushed");
                    AssertFalse(payload.WipPushed, "the payload says it was not pushed");
                    AssertContains("stop-key is in wip.txt, in commit " + wip.Substring(0, 12), payload.PushRefusal ?? "");
                    AssertContains("(not pushed). Nothing was pushed or merged.", stopped.FailureReason ?? "");
                    AssertFalse((stopped.FailureReason ?? "").Contains(value, StringComparison.Ordinal) || evt.Payload!.Contains(value, StringComparison.Ordinal), "never the value");
                }
                else
                {
                    AssertEqual(wip, pushed, "pushed");
                    AssertTrue(payload.WipPushed);
                    AssertNull(payload.PushRefusal);
                }
            }
        }

        private async Task BoundAsync(TestDatabase db)
        {
            Mission mission = await GivenAsync(db, "key", SecretGrantFixture.Canary()).ConfigureAwait(false);
            CommitSecretWork work = CommitSecretWork.Of(mission);
            string repo = await RepositoryAsync().ConfigureAwait(false);
            string start = await HarborDockGitFixture.GitAsync(repo, "rev-parse", "HEAD").ConfigureAwait(false);
            string head = await HarborDockGitFixture.CommitFileAsync(repo, "a.txt", new string('x', 200000), "Large").ConfigureAwait(false);
            CommitSecretCheck small = Check(db);
            small.MaxCharacters = 1000;
            AssertContains("too large to look through", (await small.FindAsync(work, null, repo, head, new[] { start }).ConfigureAwait(false))?.ToMessage().Text ?? "");
            CommitSecretCheck brief = Check(db);
            brief.Seconds = 0;
            AssertContains("too large to look through", (await brief.FindAsync(work, null, repo, head, new[] { start }).ConfigureAwait(false))?.ToMessage().Text ?? "");
            AssertNull(await Check(db).FindAsync(work, null, repo, head, new[] { start }).ConfigureAwait(false), "asked again with time enough");

            Secret held = await Vault(db).CreateAsync(new Secret { TenantId = _Tenant, Name = "held", Kind = SecretKindEnum.Token, HarborId = "hbr_away" }, null, Constants.DefaultUserId).ConfigureAwait(false);
            await UseAsync(db, held, mission).ConfigureAwait(false);
            AssertContains("could not look for the value of the secret held", (await Check(db).FindAsync(work, null, repo, head, new[] { start }).ConfigureAwait(false))?.ToMessage().Text ?? "");
            await AssertThrowsAsync<InvalidOperationException>(() => Check(db).FindAsync(work, null, repo, new string('a', 40), new[] { start }), "commits that are not there").ConfigureAwait(false);
        }

        private static SecretStore Vault(TestDatabase db)
        {
            return new SecretStore(db.Driver, new SecretProtector(new MasterKeyProvider(null, "vault", Path.Combine(_Keys.Value, "master.key"))));
        }

        private static readonly Lazy<string> _Keys = new Lazy<string>(() => TestTemp.NewDirectory("commit-secrets-vault"));

        private CommitSecretCheck Check(TestDatabase db)
        {
            return new CommitSecretCheck(db.Driver, _Logging, new StoredSecretProvider(Vault(db)), null);
        }

        private MergeQueueService Queue(TestDatabase db, int batch)
        {
            ArmadaSettings settings = new ArmadaSettings { DocksDirectory = TestTemp.NewDirectory("mq_docks"), ReposDirectory = TestTemp.NewDirectory("mq_repos"), MergeQueueBatchSize = batch };
            return new MergeQueueService(_Logging, db.Driver, settings, new GitService(_Logging)) { CommitSecrets = Check(db) };
        }

        private static async Task<Mission> MissionAsync(TestDatabase db, MergeQueueRepoSet repos)
        {
            repos.VesselId ??= (await db.Driver.Vessels.CreateAsync(new Vessel("mq-" + Guid.NewGuid().ToString("N"), repos.Origin) { TenantId = _Tenant, LocalPath = repos.VesselRepo, DefaultBranch = "main" }).ConfigureAwait(false)).Id;
            return await db.Driver.Missions.CreateAsync(new Mission("Queued") { TenantId = _Tenant, VesselId = repos.VesselId, Status = MissionStatusEnum.WorkProduced }).ConfigureAwait(false);
        }

        private static async Task<Mission> GivenAsync(TestDatabase db, string name, string value)
        {
            Mission mission = new Mission("Work") { TenantId = _Tenant };
            await GiveAsync(db, name, value, mission).ConfigureAwait(false);
            return mission;
        }

        private static async Task GiveAsync(TestDatabase db, string name, string value, Mission mission)
        {
            await UseAsync(db, await Vault(db).CreateAsync(_Tenant, name, SecretKindEnum.Token, value, null, Constants.DefaultUserId).ConfigureAwait(false), mission).ConfigureAwait(false);
        }

        private static Task UseAsync(TestDatabase db, Secret secret, Mission mission)
        {
            return db.Driver.SecretUses.CreateAsync(new SecretUse { TenantId = _Tenant, GrantId = "sgr_x", SecretId = secret.Id, SecretName = secret.Name, RunId = mission.Id, MissionId = mission.Id, VesselId = mission.VesselId });
        }

        private async Task<InboxItem> NeedsYouAsync(TestDatabase db, string entityId)
        {
            AuthContext admin = AuthContext.Authenticated(_Tenant, Constants.DefaultUserId, true, true, "Test");
            return (await new InboxService(db.Driver, _Logging).EnumerateAsync(admin, new EnumerationQuery()).ConfigureAwait(false)).Objects.First(i => i.EntityId == entityId);
        }

        private static async Task<string> RepositoryAsync()
        {
            string repository = TestTemp.NewDirectory("commit-secrets");
            await HarborDockGitFixture.GitAsync(repository, "init", "-q").ConfigureAwait(false);
            await IdentityAsync(repository).ConfigureAwait(false);
            await HarborDockGitFixture.CommitFileAsync(repository, "start.txt", "start\n", "Start").ConfigureAwait(false);
            return repository;
        }

        private static async Task IdentityAsync(string repository)
        {
            foreach (string[] setting in new[] { new[] { "user.name", "Test" }, new[] { "user.email", "test@example.invalid" }, new[] { "commit.gpgsign", "false" } })
                await HarborDockGitFixture.GitAsync(repository, "config", setting[0], setting[1]).ConfigureAwait(false);
        }

        private static string Gh()
        {
            string directory = TestTemp.NewDirectory("commit-secrets-gh");
            if (OperatingSystem.IsWindows())
            {
                string script = Path.Combine(directory, "gh.cmd");
                File.WriteAllText(script, "@echo off\r\nif \"%2\"==\"create\" echo https://example.invalid/pulls/1\r\nif \"%2\"==\"view\" echo {\"url\":\"https://example.invalid/pulls/1\"}\r\n");
                return script;
            }

            string path = Path.Combine(directory, "gh");
            File.WriteAllText(path, "#!/bin/sh\ncase \"$2\" in\n  create) echo https://example.invalid/pulls/1 ;;\n  view) echo '{\"url\":\"https://example.invalid/pulls/1\"}' ;;\nesac\n");
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            return path;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<TestDatabase, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await body(db).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Negative, TestTags.Process });
        }
    }
}
