namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Commands;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <c>armada status --work</c>: one row for each unfinished mission, with what the Admiral recorded and no guess.
    /// </summary>
    public sealed class ClientOpenWorkCliSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.OpenWorkCli";
        private const string ListPath = "/api/v1/missions/summaries/enumerate";
        private const string Remote = "https://example.com/team/web.git";

        private static readonly DateTime _Start = new DateTime(2026, 12, 19, 9, 30, 0, DateTimeKind.Utc);

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Open work in the CLI", cases: new List<TestCaseDescriptor>
            {
                Case("statuses", "Every status but the finished ones is listed, each with a next step", TestTags.Positive, StatusesAsync),
                Case("waiting", "A waiting mission shows the reason and the advice of the Admiral, its vessel and its start", TestTags.Positive, WaitingAsync),
                Case("landing_failed", "A failed landing shows its reason, Harbor, dock and the command that retries it", TestTags.Positive, LandingFailedAsync),
                Case("no_reason", "A mission without a recorded reason says so, in the table and in JSON", TestTags.Positive, NoReasonAsync),
                Case("nothing_open", "No open work is one clear line, and an empty list in JSON", TestTags.Positive, NothingAsync),
                Case("scope", "Inside a repository only its vessel is listed, with --all everything", TestTags.Positive, ScopeAsync),
                Case("pages", "Pages do not overlap, leave nothing out, and say when more exist", TestTags.Positive, PagesAsync),
                Case("changed", "A mission that ends or changes its status while the list is read is not shown twice or as open", TestTags.Positive, ChangedAsync),
                Case("standing", "The answer of the Admiral is printed when it is sent, and the rules of the CLI answer when it is not", TestTags.Positive, StandingAsync),
                Case("commands", "Each command of the rules is one the CLI runs, against the mission it names", TestTags.Positive, CommandsAsync),
                Case("unreadable", "A list that cannot be read fails, and never says that no work is open", TestTags.Negative, UnreadableAsync),
                Case("without_work", "Without --work the dashboard and its JSON are as before, and paging options are refused", TestTags.Positive, WithoutAsync),
                Case("since", "Since is the start of the state where the Admiral records one, else the last change", TestTags.Positive, SinceAsync),
                Case("every_status", "The command lists each open status, and the finished ones not", TestTags.Positive, EveryStatusAsync),
                Case("reasons", "A blank reason counts as none, and a long one is cut in the table only", TestTags.Positive, ReasonsAsync),
                Case("deep_page", "A page past the largest page of the Admiral is read through, and is right", TestTags.Positive, DeepPageAsync),
                Case("row_unreadable", "A mission that cannot be read fails the list instead of being left out", TestTags.Negative, RowUnreadableAsync),
                Case("without_work_scope", "Without --work the dashboard in a repository names its vessel as before", TestTags.Positive, WithoutScopeAsync),
                new TestCaseDescriptor(Suite, "admiral", "Against an Admiral each open mission of the database is listed once", AdmiralAsync, new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static Task StatusesAsync()
        {
            List<MissionStatusEnum> finished = Enum.GetValues<MissionStatusEnum>().Except(StatusWorkRules.Statuses).ToList();
            AssertEqual("Complete, Failed, Cancelled", String.Join(", ", finished), "what is left out");
            foreach (MissionStatusEnum status in StatusWorkRules.Statuses)
            {
                StatusWorkRow item = StatusWorkRules.Describe(Open("msn_a", status, 0));
                AssertTrue(item.Next.Length > 0, status + " has a next step");
                AssertTrue(item.Next != "See the mission" || status == MissionStatusEnum.Blocked, status + " has a next step of its own");
                AssertNull(item.Reason, status + " guesses no reason");
            }

            Mission full = Open("msn_b", MissionStatusEnum.WorkProduced, 0);
            full.LandingHeld = true;
            AssertContains("held until someone allows it", StatusWorkRules.Describe(full).Reason);
            full.LandingReleasedUtc = _Start;
            AssertNull(StatusWorkRules.Describe(full).Reason, "released");
            full = Open("msn_c", MissionStatusEnum.Blocked, 0);
            full.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
            AssertContains("MaxRuntimeExceeded", StatusWorkRules.Describe(full).Reason);
            AssertEqual("armada mission restart msn_c --stage-budget <minutes>", StatusWorkRules.Describe(full).NextCommand);
            full = Open("msn_d", MissionStatusEnum.Blocked, 0);
            full.DependsOnMissionId = "msn_c";
            AssertEqual("armada mission show msn_c", StatusWorkRules.Describe(full).NextCommand);
            full = Open("msn_e", MissionStatusEnum.PullRequestOpen, 0);
            full.PrUrl = "https://github.com/team/web/pull/17";
            AssertContains(full.PrUrl, StatusWorkRules.Describe(full).Next);
            return Task.CompletedTask;
        }

        private static async Task WaitingAsync()
        {
            Mission mission = Open("msn_wait", MissionStatusEnum.Pending, 0);
            mission.ReadyUtc = _Start.AddMinutes(4);
            mission.AssignmentBlocker = new MissionAssignmentBlocker { Summary = "Every captain is busy.", Advice = new List<AssignmentBlockerAdvice> { new AssignmentBlockerAdvice { Text = "Add a captain." } } };
            StubHttpHandler stub = Stub(mission);
            using HelmStubServer server = new HelmStubServer(stub);
            StatusWorkRow row = (await JsonAsync(server, "--all").ConfigureAwait(false)).Objects.Single();
            AssertEqual("msn_wait", row.MissionId);
            AssertEqual(MissionStatusEnum.Pending, row.State);
            AssertEqual("web", row.VesselName);
            AssertEqual(_Start.AddMinutes(4), row.SinceUtc);
            AssertEqual("Every captain is busy.", row.Reason);
            AssertEqual("Add a captain.", row.Next);
            string shown = await TextAsync(server, "--all").ConfigureAwait(false);
            foreach (string word in new[] { "Work", "State", "Where", "Since", "Reason", "Next", "Pending", "web", "captain", "busy." }) AssertContains(word, shown);
            AssertFalse(shown.Contains("No reason", StringComparison.Ordinal), shown);
        }

        private static async Task LandingFailedAsync()
        {
            Mission mission = Open("msn_landing", MissionStatusEnum.LandingFailed, 0);
            mission.FailureReason = "Conflict in [src/app.ts]";
            mission.AssignedHarborId = "hbr_one";
            mission.DockId = "dck_one";
            StubHttpHandler stub = Stub(mission);
            stub.Json("GET", "/api/v1/harbors/hbr_one", ArmadaJson.Serialize(new Harbor { Id = "hbr_one", Name = "workstation" }));
            using HelmStubServer server = new HelmStubServer(stub);
            StatusWorkRow row = (await JsonAsync(server, "--all").ConfigureAwait(false)).Objects.Single();
            AssertEqual("Conflict in [src/app.ts]", row.Reason);
            AssertEqual("workstation", row.HarborName);
            AssertEqual("dck_one", row.DockId);
            AssertContains("armada mission retry-landing msn_landing\n", await TextAsync(server, "--all").ConfigureAwait(false), "a command that can be copied");

            // Who may not read the Harbor sees its ID.
            stub.Json("GET", "/api/v1/harbors/hbr_one", "{\"Message\":\"You do not have permission to perform this action\"}", HttpStatusCode.Forbidden);
            row = (await JsonAsync(server, "--all").ConfigureAwait(false)).Objects.Single();
            AssertEqual("hbr_one", row.HarborId);
            AssertNull(row.HarborName);
        }

        private static async Task StandingAsync()
        {
            Mission told = Open("msn_told", MissionStatusEnum.WorkProduced, 1);
            told.FailureReason = "not this one";
            told.Standing = new MissionStanding { Reason = "The stage after it was cancelled.", NextStep = "Restart that stage", Command = "armada mission restart msn_next" };
            Mission bare = Open("msn_bare", MissionStatusEnum.LandingFailed, 0);
            bare.Standing = new MissionStanding { NextStep = "Ask a tenant admin" };
            using (HelmStubServer server = new HelmStubServer(Stub(told, bare)))
            {
                List<StatusWorkRow> rows = (await JsonAsync(server, "--all").ConfigureAwait(false)).Objects;
                AssertEqual("The stage after it was cancelled.|Restart that stage|armada mission restart msn_next", rows[0].Reason + "|" + rows[0].Next + "|" + rows[0].NextCommand);
                AssertEqual("Ask a tenant admin", rows[1].Next);
                AssertNull(rows[1].Reason, "the CLI adds no reason of its own");
                AssertNull(rows[1].NextCommand, "the CLI adds no command that the Admiral left out");
                string shown = await TextAsync(server, "--all").ConfigureAwait(false);
                AssertContains("  armada mission restart msn_next\n", shown);
                AssertFalse(shown.Contains("retry-landing", StringComparison.Ordinal), shown);
            }

            // Text of the server is shown as it is, never read as markup.
            told.Standing = new MissionStanding { Reason = "[red]odd[/] [", NextStep = "Do [this]", Command = "armada mission restart msn_[x]" };
            using (HelmStubServer server = new HelmStubServer(Stub(told)))
            {
                string shown = await TextAsync(server, "--all").ConfigureAwait(false);
                AssertContains("[red]odd[/]", shown);
                AssertContains("  armada mission restart msn_[x]\n", shown);
            }

            told.Standing = null;
            using (HelmStubServer server = new HelmStubServer(Stub(told)))
            {
                StatusWorkRow row = (await JsonAsync(server, "--all").ConfigureAwait(false)).Objects.Single();
                AssertEqual("not this one|Land the work, if it does not land by itself|armada mission retry-landing msn_told", row.Reason + "|" + row.Next + "|" + row.NextCommand, "an older Admiral");
            }
        }

        // A command that is misspelled, or that the mission's state refuses, would only show when a person copies it.
        private static async Task CommandsAsync()
        {
            Mission cancelled = Open("msn_cancelled", MissionStatusEnum.Cancelled, 0);
            Mission held = Open("msn_held", MissionStatusEnum.Blocked, 0);
            held.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
            Mission landing = Open("msn_landing", MissionStatusEnum.LandingFailed, 0);
            Mission pending = Open("msn_pending", MissionStatusEnum.Pending, 0);
            foreach (Mission after in new[] { cancelled, held, landing, pending })
            {
                after.DependsOnMissionId = "msn_rests";
                string command = MissionStandingRules.Describe(Open("msn_rests", MissionStatusEnum.WorkProduced, 0), new MissionStandingView { Stages = new List<Mission> { after } })!.Command!;
                StubHttpHandler stub = Stub(after);
                string path = "/api/v1/missions/" + after.Id;
                stub.Json("POST", path + "/restart", ArmadaJson.Serialize(after));
                stub.Json("GET", path + "/log", "{\"Log\":\"\",\"TotalLines\":0}");
                stub.Json("POST", path + "/retry-landing", ArmadaJson.Serialize(new Armada.Server.Responses.MissionLandingResult { MissionId = after.Id, Status = "landed", MissionStatus = MissionStatusEnum.Complete }));
                using HelmStubServer server = new HelmStubServer(stub);
                List<string> arguments = command.Replace("<minutes>", "90", StringComparison.Ordinal).Split(' ').Skip(1).ToList();
                if (after != pending) arguments.Add("--yes");
                HelmCliRun run = await server.RunAsync("open-work-command", arguments.ToArray()).ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, command + ": " + run.Output + run.StandardError);
                AssertEqual(after == cancelled || after == held ? 1 : 0, stub.CountFor("POST", path + "/restart"), command);
                AssertEqual(after == landing ? 1 : 0, stub.CountFor("POST", path + "/retry-landing"), command);
                if (after == held) AssertEqual(90, stub.LastBody<Armada.Server.MissionRestartRequest>("POST", path + "/restart").StageBudgetMinutes);
                if (after == pending) AssertContains("Work of msn_pending", run.Output);
            }
        }

        private static async Task NoReasonAsync()
        {
            using HelmStubServer server = new HelmStubServer(Stub(Open("msn_quiet", MissionStatusEnum.InProgress, 0)));
            HelmCliRun run = await server.RunAsync("work-no-reason", "status", "--work", "--all", "--json").ConfigureAwait(false);
            AssertContains("\"Reason\": null", run.StandardOutput);
            string shown = await TextAsync(server, "--all").ConfigureAwait(false);
            AssertContains("No reason", shown);
            AssertContains("recorded", shown, "the cell wraps");
        }

        private static async Task NothingAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            string shown = await server.FitsAsync("work-none", "status", "--work", "--all").ConfigureAwait(false);
            AssertEqual("No work is open.", shown.Trim());
            AssertEqual(String.Join(",", StatusWorkRules.Statuses.Order()), String.Join(",", stub.BodiesFor<EnumerationQuery>("POST", ListPath).Select(q => Enum.Parse<MissionStatusEnum>(q.Status!)).Order()), "each open status was asked for once");
            EnumerationResult<StatusWorkRow> page = await JsonAsync(server, "--all").ConfigureAwait(false);
            AssertEqual(0L, page.TotalRecords);
            AssertEqual(0, page.Objects.Count);
        }

        private static async Task ScopeAsync()
        {
            Mission here = Open("msn_here", MissionStatusEnum.InProgress, 0);
            Mission there = Open("msn_there", MissionStatusEnum.InProgress, 1);
            there.VesselId = "vsl_other";
            StubHttpHandler stub = Stub(here, there);
            using HelmStubServer server = new HelmStubServer(stub);
            string repository = TestTemp.NewDirectory("helm-open-work");
            await GitAsync(repository, "init", "-q").ConfigureAwait(false);
            await GitAsync(repository, "remote", "add", "origin", Remote).ConfigureAwait(false);
            string previous = Directory.GetCurrentDirectory();
            try
            {
                Directory.SetCurrentDirectory(repository);
                AssertEqual("msn_here", String.Join(",", (await JsonAsync(server).ConfigureAwait(false)).Objects.Select(r => r.MissionId)), "only this vessel");
                AssertTrue(stub.BodiesFor<EnumerationQuery>("POST", ListPath).All(q => q.VesselId == "vsl_web"), "the Admiral filters");
                AssertContains("use --all for everything", await TextAsync(server).ConfigureAwait(false));
                AssertEqual("msn_there,msn_here", String.Join(",", (await JsonAsync(server, "--all").ConfigureAwait(false)).Objects.Select(r => r.MissionId)), "--all: everything, newest first");

                await GitAsync(repository, "remote", "set-url", "origin", "https://example.com/team/unregistered.git").ConfigureAwait(false);
                AssertEqual(2, (await JsonAsync(server).ConfigureAwait(false)).Objects.Count, "a repository that is not registered shows everything, as armada status does");
            }
            finally
            {
                Directory.SetCurrentDirectory(previous);
            }
        }

        private static async Task PagesAsync()
        {
            MissionStatusEnum[] statuses = new[] { MissionStatusEnum.Pending, MissionStatusEnum.InProgress, MissionStatusEnum.LandingFailed };
            Mission[] missions = Enumerable.Range(0, 7).Select(i => Open("msn_" + i, statuses[i % statuses.Length], i)).ToArray();
            using HelmStubServer server = new HelmStubServer(Stub(missions));
            List<string> seen = new List<string>();
            for (int skip = 0; skip < 9; skip += 3)
            {
                EnumerationResult<StatusWorkRow> page = await JsonAsync(server, "--all", "--max-results", "3", "--skip", skip.ToString()).ConfigureAwait(false);
                AssertEqual(7L, page.TotalRecords);
                seen.AddRange(page.Objects.Select(r => r.MissionId));
            }

            AssertEqual("msn_6,msn_5,msn_4,msn_3,msn_2,msn_1,msn_0", String.Join(",", seen));
            string first = await TextAsync(server, "--all", "--max-results", "3").ConfigureAwait(false);
            AssertContains("3 of 7 total records", first);
            AssertContains("Next records: --skip 3", first);
            string last = await TextAsync(server, "--all", "--max-results", "3", "--skip", "6").ConfigureAwait(false);
            AssertFalse(last.Contains("Next records", StringComparison.Ordinal), last);
            AssertContains("Nothing more to list: 7 open, 9 skipped.", await TextAsync(server, "--all", "--skip", "9").ConfigureAwait(false));
        }

        private static async Task ChangedAsync()
        {
            Mission moved = Open("msn_moved", MissionStatusEnum.Pending, 0);
            Mission ended = Open("msn_ended", MissionStatusEnum.InProgress, 1);
            Mission gone = Open("msn_gone", MissionStatusEnum.InProgress, 2);
            StubHttpHandler stub = Stub(moved, ended, gone);
            stub.On("POST", ListPath, body =>
            {
                // Taken by a captain between the read of Pending and the read of Assigned.
                string? status = ArmadaJson.Deserialize<EnumerationQuery>(body)!.Status;
                return Page(status == "Pending" || status == "Assigned" ? new[] { moved } : status == "InProgress" ? new[] { ended, gone } : Array.Empty<Mission>(), 10, 0);
            });
            ended.Status = MissionStatusEnum.Complete;
            stub.Json("GET", "/api/v1/missions/msn_ended", ArmadaJson.Serialize(ended));
            stub.Json("GET", "/api/v1/missions/msn_gone", "{\"Error\":\"NotFound\",\"Message\":\"Mission not found\"}", HttpStatusCode.NotFound);
            using HelmStubServer server = new HelmStubServer(stub);
            EnumerationResult<StatusWorkRow> page = await JsonAsync(server, "--all").ConfigureAwait(false);
            AssertEqual("msn_moved", String.Join(",", page.Objects.Select(r => r.MissionId)));
            AssertEqual(1L, page.TotalRecords);
        }

        private static async Task UnreadableAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (string body in new[] { "null", "{\"Message\":\"The database is busy\"}" })
            {
                stub.Json("POST", ListPath, body, body == "null" ? HttpStatusCode.OK : HttpStatusCode.InternalServerError);
                HelmCliRun run = await server.RunAsync("work-unreadable", "status", "--work", "--all").ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, body);
                AssertFalse(run.Output.Contains("No work is open", StringComparison.Ordinal), run.Output);
                AssertContains(body == "null" ? "returned no list" : "The database is busy", run.StandardError.ReplaceLineEndings(" "));
            }
        }

        private static async Task WithoutAsync()
        {
            ArmadaStatus status = new ArmadaStatus { TotalCaptains = 3, IdleCaptains = 1, WorkingCaptains = 2, TimestampUtc = _Start };
            status.MissionsByStatus["LandingFailed"] = 4;
            StubHttpHandler stub = Stub(Open("msn_a", MissionStatusEnum.LandingFailed, 0));
            stub.Json("GET", "/api/v1/status", ArmadaJson.Serialize(status));
            stub.Page("/api/v1/freezes/enumerate", "[]");
            using HelmStubServer server = new HelmStubServer(stub);
            HelmCliRun json = await server.RunAsync("status-json", "status", "--all", "--json").ConfigureAwait(false);
            AssertEqual(0, json.ExitCode, json.StandardError);
            AssertEqual("", json.Output.Trim());
            AssertEqual(ArmadaJson.Serialize(status), ArmadaJson.Serialize(ArmadaJson.Deserialize<ArmadaStatus>(json.StandardOutput)!), "the snapshot of the Admiral");

            HelmCliRun text = await server.RunAsync("status-text", "status", "--all").ConfigureAwait(false);
            string expected = "Multi-Agent Orchestration System\n\nCaptains\n| Total | Idle | Working | Stalled |\n| 3 | 1 | 2 | 0 |\n\nMissions\n| Status | Count |\n| LandingFailed | 4 |\n\n\nRemote Tunnel\n| State | URL | Latency | Error |\n| Disabled | - | - | - |\n\nSnapshot: 2026-12-19 09:30:00 UTC";
            AssertEqual(expected, Plain(text.Output), "the dashboard");
            AssertEqual(0, stub.CountFor("POST", ListPath), "no list of work is read");

            foreach (string option in new[] { "--max-results", "--skip" })
                AssertTrue((await server.RunAsync("status-paging", "status", "--all", option, "5").ConfigureAwait(false)).ExitCode != 0, option + " needs --work");
            foreach (string wrong in new[] { "--max-results=0", "--max-results=1001", "--skip=-1" })
                AssertTrue((await server.RunAsync("status-range", "status", "--work", wrong).ConfigureAwait(false)).ExitCode != 0, wrong + " is refused");
        }

        private static Task SinceAsync()
        {
            foreach (MissionStatusEnum status in StatusWorkRules.Statuses)
            {
                Mission mission = Open("msn_since", status, 0);
                mission.LastUpdateUtc = _Start.AddMinutes(50);
                DateTime bare = status == MissionStatusEnum.Pending ? _Start : _Start.AddMinutes(50);
                AssertEqual(bare, StatusWorkRules.Describe(mission).SinceUtc, status + " without a recorded start");
                mission.ReadyUtc = _Start.AddMinutes(1);
                mission.AssignedUtc = _Start.AddMinutes(2);
                mission.StartedUtc = _Start.AddMinutes(3);
                mission.ReviewRequestedUtc = _Start.AddMinutes(4);
                int minute = status switch
                {
                    MissionStatusEnum.Pending => 1,
                    MissionStatusEnum.Assigned => 2,
                    MissionStatusEnum.InProgress => 3,
                    MissionStatusEnum.Review => 4,
                    _ => 50
                };
                AssertEqual(_Start.AddMinutes(minute), StatusWorkRules.Describe(mission).SinceUtc, status + " with recorded starts");
            }

            return Task.CompletedTask;
        }

        private static async Task EveryStatusAsync()
        {
            Mission[] missions = Enum.GetValues<MissionStatusEnum>().Select((s, i) => Open("msn_" + s, s, i)).ToArray();
            using HelmStubServer server = new HelmStubServer(Stub(missions));
            EnumerationResult<StatusWorkRow> page = await JsonAsync(server, "--all").ConfigureAwait(false);
            string expected = String.Join(",", Enum.GetValues<MissionStatusEnum>().Where(s => s != MissionStatusEnum.Complete && s != MissionStatusEnum.Failed && s != MissionStatusEnum.Cancelled).Order());
            AssertEqual(expected, String.Join(",", page.Objects.Select(r => r.State).Order()));
            AssertEqual((long)missions.Length - 3, page.TotalRecords);
            string shown = await TextAsync(server, "--all").ConfigureAwait(false);
            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.WorkProduced, MissionStatusEnum.LandingFailed }) AssertContains("  armada mission retry-landing msn_" + status + "\n", shown);
            AssertFalse(shown.Contains("msn_Complete", StringComparison.Ordinal), shown);
        }

        private static async Task ReasonsAsync()
        {
            Mission blank = Open("msn_blank", MissionStatusEnum.LandingFailed, 0);
            blank.FailureReason = "  \n ";
            using (HelmStubServer server = new HelmStubServer(Stub(blank)))
            {
                AssertNull((await JsonAsync(server, "--all").ConfigureAwait(false)).Objects.Single().Reason);
                AssertContains("No reason", await TextAsync(server, "--all").ConfigureAwait(false));
            }

            Mission wordy = Open("msn_wordy", MissionStatusEnum.LandingFailed, 0);
            wordy.FailureReason = "[begin] " + String.Concat(Enumerable.Repeat("word ", 100)) + "finish";
            using (HelmStubServer server = new HelmStubServer(Stub(wordy)))
            {
                AssertEqual(wordy.FailureReason, (await JsonAsync(server, "--all").ConfigureAwait(false)).Objects.Single().Reason, "all of it in JSON");
                string shown = await TextAsync(server, "--all").ConfigureAwait(false);
                AssertContains("[begin]", shown);
                AssertContains("...", shown, "the cut is marked");
                AssertFalse(shown.Contains("finish", StringComparison.Ordinal), shown);
            }
        }

        private static async Task DeepPageAsync()
        {
            // The last record of the first read and the first of the second are both on the page.
            Mission[] missions = Enumerable.Range(0, 1010).Select(i => Open("msn_" + i.ToString("D4"), MissionStatusEnum.InProgress, i)).ToArray();
            StubHttpHandler stub = Stub(missions);
            using HelmStubServer server = new HelmStubServer(stub);
            EnumerationResult<StatusWorkRow> page = await JsonAsync(server, "--all", "--skip", "998", "--max-results", "4").ConfigureAwait(false);
            AssertEqual("msn_0011,msn_0010,msn_0009,msn_0008", String.Join(",", page.Objects.Select(r => r.MissionId)));
            AssertEqual(1010L, page.TotalRecords, "counted once");
            AssertEqual(2, stub.BodiesFor<EnumerationQuery>("POST", ListPath).Count(q => q.Status == "InProgress"), "read through the second page");
        }

        private static async Task RowUnreadableAsync()
        {
            StubHttpHandler stub = Stub(Open("msn_good", MissionStatusEnum.InProgress, 0), Open("msn_bad", MissionStatusEnum.LandingFailed, 1));
            stub.Json("GET", "/api/v1/missions/msn_bad", "{\"Message\":\"The database is busy\"}", HttpStatusCode.InternalServerError);
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (string[] args in new[] { new[] { "status", "--work", "--all" }, new[] { "status", "--work", "--all", "--json" } })
            {
                HelmCliRun run = await server.RunAsync("work-row-unreadable", args).ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, run.Output);
                AssertContains("The database is busy", run.StandardError.ReplaceLineEndings(" "));
                AssertEqual("", (run.Output + run.StandardOutput).Trim(), "no list that leaves it out");
            }

            AssertEqual(2, stub.CountFor("GET", "/api/v1/missions/msn_bad"), "it was asked for");
        }

        private static async Task WithoutScopeAsync()
        {
            StubHttpHandler stub = Stub();
            stub.Json("GET", "/api/v1/status", ArmadaJson.Serialize(new ArmadaStatus { TotalCaptains = 1, IdleCaptains = 1, TimestampUtc = _Start }));
            stub.Page("/api/v1/freezes/enumerate", "[]");
            using HelmStubServer server = new HelmStubServer(stub);
            string repository = TestTemp.NewDirectory("helm-status-scope");
            await GitAsync(repository, "init", "-q").ConfigureAwait(false);
            await GitAsync(repository, "remote", "add", "origin", Remote).ConfigureAwait(false);
            string previous = Directory.GetCurrentDirectory();
            try
            {
                Directory.SetCurrentDirectory(repository);
                HelmCliRun run = await server.RunAsync("status-scope", "status").ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError);
                AssertContains("Status for web  (use --all for global view)", run.Output);
                AssertFalse(run.Output.Contains("Multi-Agent Orchestration System", StringComparison.Ordinal), run.Output);

                int vessels = stub.CountFor("GET", "/api/v1/vessels");
                run = await server.RunAsync("status-scope-all", "status", "--all").ConfigureAwait(false);
                AssertContains("Multi-Agent Orchestration System", run.Output);
                AssertEqual(vessels, stub.CountFor("GET", "/api/v1/vessels"), "--all looks no vessel up");
                run = await server.RunAsync("status-scope-json", "status", "--json").ConfigureAwait(false);
                AssertEqual(1, ArmadaJson.Deserialize<ArmadaStatus>(run.StandardOutput)!.TotalCaptains);
                AssertEqual(vessels, stub.CountFor("GET", "/api/v1/vessels"), "--json looks no vessel up");
            }
            finally
            {
                Directory.SetCurrentDirectory(previous);
            }
        }

        private async Task AdmiralAsync(CancellationToken token)
        {
            E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            Vessel vessel = await server.Server.Database.Vessels.CreateAsync(new Vessel("open-work", "https://example.com/team/open-work.git") { TenantId = "default" }, token).ConfigureAwait(false);
            Dictionary<string, MissionStatusEnum> seeded = new Dictionary<string, MissionStatusEnum>(StringComparer.Ordinal);
            foreach (MissionStatusEnum status in Enum.GetValues<MissionStatusEnum>())
            {
                Mission mission = await server.Server.Database.Missions.CreateAsync(new Mission("Work " + status, "text") { TenantId = "default", VesselId = vessel.Id, Status = status }, token).ConfigureAwait(false);
                seeded[mission.Id] = status;
            }

            List<StatusWorkRow> rows = new List<StatusWorkRow>();
            for (int skip = 0; ; skip += 5)
            {
                HelmCliRun run = await HelmCliHarness.RunHandledAsync("status", "--work", "--all", "--json", "--max-results", "5", "--skip", skip.ToString(), "--server", server.BaseUrl, "--token", server.AdminToken).ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.StandardError);
                EnumerationResult<StatusWorkRow> page = ArmadaJson.Deserialize<EnumerationResult<StatusWorkRow>>(run.StandardOutput)!;
                rows.AddRange(page.Objects);
                if (skip + 5 >= page.TotalRecords) break;
            }

            AssertEqual(rows.Count, rows.Select(r => r.MissionId).Distinct().Count(), "no mission twice");
            foreach (KeyValuePair<string, MissionStatusEnum> pair in seeded.Where(p => !MissionStateMachine.IsTerminal(p.Value)))
            {
                // The Admiral runs, and may have ended or moved one of them.
                Mission now = (await server.Server.Database.Missions.ReadAsync(pair.Key, token).ConfigureAwait(false))!;
                if (MissionStateMachine.IsTerminal(now.Status)) continue;
                StatusWorkRow? row = rows.FirstOrDefault(r => r.MissionId == pair.Key);
                AssertNotNull(row, pair.Value + " is listed");
                AssertEqual("open-work", row!.VesselName);
                if (now.Status == MissionStatusEnum.Pending) AssertNotNull(row.Reason, "the Admiral explains a waiting mission");
            }

            AssertFalse(rows.Any(r => seeded.TryGetValue(r.MissionId, out MissionStatusEnum was) && MissionStateMachine.IsTerminal(was)), "no finished mission");
        }

        private static async Task<EnumerationResult<StatusWorkRow>> JsonAsync(HelmStubServer server, params string[] args)
        {
            HelmCliRun run = await server.RunAsync("work-json", new[] { "status", "--work", "--json" }.Concat(args).ToArray()).ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            AssertEqual("", run.Output.Trim(), "nothing but JSON");
            return ArmadaJson.Deserialize<EnumerationResult<StatusWorkRow>>(run.StandardOutput)!;
        }

        private static async Task<string> TextAsync(HelmStubServer server, params string[] args)
        {
            HelmCliRun run = await server.RunAsync("work-text", new[] { "status", "--work" }.Concat(args).ToArray()).ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            return run.Output;
        }

        // The text after the banner, with the table borders and the padding taken out.
        private static string Plain(string output)
        {
            string text = output.Substring(output.IndexOf("Multi-Agent Orchestration System", StringComparison.Ordinal));
            IEnumerable<string> lines = text.Split('\n').Select(l => Regex.Replace(l.Replace('\u2502', '|'), " +", " ").Trim()).Where(l => l.Length == 0 || l[0] < '\u2500' || l[0] > '\u257F');
            return String.Join("\n", lines).Trim();
        }

        // Lists by status and vessel, newest first and one page at a time, as the Admiral does.
        private static StubHttpHandler Stub(params Mission[] missions)
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.On("POST", ListPath, body =>
            {
                EnumerationQuery query = ArmadaJson.Deserialize<EnumerationQuery>(body)!;
                Mission[] found = missions.Where(m => m.Status.ToString() == query.Status && (query.VesselId == null || m.VesselId == query.VesselId)).OrderByDescending(m => m.CreatedUtc).ToArray();
                return Page(found, query.Limit, query.ContinuationToken == null ? 0 : Int32.Parse(query.ContinuationToken));
            });
            foreach (Mission mission in missions) stub.Json("GET", "/api/v1/missions/" + mission.Id, ArmadaJson.Serialize(mission));
            List<Vessel> vessels = new List<Vessel> { new Vessel("web", Remote) { Id = "vsl_web" }, new Vessel("other", "https://example.com/team/other.git") { Id = "vsl_other" } };
            stub.Json("GET", "/api/v1/vessels", ArmadaJson.Serialize(new EnumerationResult<Vessel> { Objects = vessels, TotalRecords = 2 }));
            return stub;
        }

        private static System.Net.Http.HttpResponseMessage Page(Mission[] found, int limit, int offset)
        {
            List<MissionSummary> rows = found.Skip(offset).Take(limit).Select(m => new MissionSummary { Id = m.Id, Title = m.Title, Status = m.Status, VesselId = m.VesselId, CreatedUtc = m.CreatedUtc }).ToList();
            return StubHttpHandler.Response(HttpStatusCode.OK, ArmadaJson.Serialize(new EnumerationResult<MissionSummary>
            {
                Objects = rows, TotalRecords = found.Length, MaxResults = limit, ContinuationToken = offset + rows.Count < found.Length ? (offset + rows.Count).ToString() : null
            }));
        }

        private static Mission Open(string id, MissionStatusEnum status, int minute)
        {
            return new Mission("Work of " + id, "text") { Id = id, Status = status, VesselId = "vsl_web", CreatedUtc = _Start.AddMinutes(minute), LastUpdateUtc = _Start.AddMinutes(minute) };
        }

        private static async Task GitAsync(string directory, params string[] args)
        {
            ProcessStartInfo info = new ProcessStartInfo("git") { WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string arg in args) info.ArgumentList.Add(arg);
            using Process process = Process.Start(info) ?? throw new InvalidOperationException("git did not start");
            await process.WaitForExitAsync().ConfigureAwait(false);
            AssertEqual(0, process.ExitCode, "git " + String.Join(" ", args));
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, (CancellationToken _) => body(), new List<string> { tag });
        }

        #endregion
    }
}
