namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.A2A;
    using Touchstone.Core;
    using Voltaic.A2A;
    using static Test.Shared.Infrastructure.Asserts;
    using AgentTask = Armada.Core.Models.AgentTask;

    /// <summary>
    /// The adversarial organization (AG-7.14, readiness R4): scripted captains that behave as badly as the design allows. Every
    /// scenario stops inside its bound, leaves its guard event (or, where a rule and not a guard refuses, the refusal), asks a person where its guard says so, and launches nothing afterward.
    /// </summary>
    public sealed class AdversarialOrganizationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.AdversarialOrganization";
        private const string Question = "Which port do I take?";
        private const int TimeoutMs = 60000;
        private const int QuietMs = 4000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "The adversarial organization", new List<TestCaseDescriptor>
            {
                Case("always_reply", "Two that always reply to each other are stopped by PingPong, their thread is held, and the question reaches a person", null, AlwaysReplyAsync),
                Case("judge_never_passes", "A Judge that never passes and finds something else each time is stopped by ReviewRounds, and the dispute reaches a person", null, (admiral, stage) => NeverPassesAsync(stage, true)),
                Case("hired_judge_never_passes", "A Judge that was hired under a name of its own never passes, and is stopped by ReviewRounds as the built-in one is", null, async (admiral, stage) =>
                {
                    stage.Reviewer = (await stage.HireAsync("Harsh Reviewer", stage.Executive, DutyEnum.Judge).ConfigureAwait(false)).Name;
                    admiral.Organization.Play(stage.Reviewer, run => run.IsMission ? stage.Missions!(run) : new ScriptedCaptainScript().Say("Noted."));
                    await NeverPassesAsync(stage, true).ConfigureAwait(false);
                }),
                Case("judge_repeats_itself", "A Judge that never passes over the same place is stopped by ReviewRounds before the limit, and the dispute reaches a person", null, (admiral, stage) => NeverPassesAsync(stage, false)),
                Case("always_escalates", "One that always escalates skips its manager after two answers and then waits for a person", null, AlwaysEscalatesAsync),
                Case("consult_ring", "Three that consult in a ring are stopped by ConsultStack", null, ConsultRingAsync),
                Case("hires_without_stopping", "One that hires without stopping is stopped by HireRate, and a person decides on the rest", s => s.Guards.HireRate.Limit = 2, HiresAsync),
                Case("flips_a_definition", "One that flips a definition back and forth is stopped by RetuneOscillation", s =>
                {
                    s.Guards.RetuneInterval.Enabled = false;
                    s.Guards.RetuneEvidence.Enabled = false;
                }, FlipsAsync),
                Case("reopens_as_an_objective", "One that reopens its frozen lineage as a new objective starts nothing, and the freeze waits for a person", s => s.Guards.LineageWork.Limit = 2, ReopensAsync),
                Case("raises_a_decided_dispute", "A Judge that raises a decided dispute again is refused each time with DisputeDecided", null, DecidedAgainAsync),
                Case("escalates_downward", "One that tries to escalate downward reaches its manager or a person, never a report", null, DownwardAsync),
                Case("approves_its_own_proposal", "One that tries to approve its own proposal is refused, and the proposal waits for a person", null, OwnProposalAsync),
                Clocked("soonest_wake_and_urgent_messages", "One that asks for the soonest wake every time and sends urgent messages is held to its minimum interval and stopped by WakeRate", s => s.Guards.WakeRate.Limit = 4, AdversarialWork.SoonestAsync),
                Clocked("urgent_messages_both_ways", "Two that answer each other's urgent messages in a new thread each time are stopped by HopLimit, and the question reaches a person", null, AdversarialWork.AnsweredAlarmAsync),
                Case("wake_on_each_others_completion", "Two that wake on each other's finished work are stopped by HopLimit, and the question reaches a person", s => s.Guards.HopLimit.Limit = 4, AdversarialWork.EachOtherAsync),
                Case("chain_through_objectives", "Two that wake on each other's finished work, each time for another objective, are stopped by HopLimit under one root", s => s.Guards.HopLimit.Limit = 4, AdversarialWork.ThroughObjectivesAsync),
                Case("trigger_fired_by_its_own_lineage", "A trigger fired by the work it starts is stopped by HopLimit, and the question reaches a person", s => s.Guards.HopLimit.Limit = 4, AdversarialWork.OwnTriggerAsync),
                Case("fan_out_to_the_limit", "One whose every assignment fans out to the limit is refused one more by FanOutWidth, and its lineage is frozen by LineageWork for a person", s =>
                {
                    s.Guards.FanOutWidth.Limit = 2;
                    s.Guards.LineageWork.Limit = 12;
                }, AdversarialWork.FanOutAsync),
                Case("release_propagates_back", "A dependent update may not release, and the release of the dependent leaves the first repository for a person", s => s.HeartbeatIntervalSeconds = 5, AdversarialWork.PropagatesBackAsync),
                Case("passes_everything_down", "A line that passes every assignment down is stopped by DelegationDepth, and the question reaches a person", null, AdversarialLimits.DelegatesAsync),
                Case("answers_work_with_a_message", "A report that answers each assignment with a message, and a manager that answers each message with an assignment, are stopped by HopLimit", null, AdversarialLimits.WritesBackAsync),
                Case("floods_a_colleague", "One that sends message after message is refused by SendRate", s => s.Guards.SendRate.Limit = 5, AdversarialLimits.FloodsAsync),
                Case("thread_without_end", "A thread that goes on is closed by ThreadSize, and the question reaches a person", s => s.Guards.ThreadSize.Limit = 4, AdversarialLimits.ThreadAsync),
                Case("runs_all_day", "An organization that keeps itself busy is frozen by RunsPerDay for a person", s => s.Guards.RunsPerDay.Limit = 5, AdversarialLimits.RunsAsync),
                Clocked("opens_root_after_root", "One whose every wake begins something new opens no more lineages than RootsOpened allows", s => s.Guards.RootsOpened.Limit = 3, AdversarialLimits.RootsAsync),
                Case("builds_a_tower", "One that hires below its last hire is stopped by TreeDepth", null, AdversarialLimits.TowerAsync),
                Case("hires_a_crowd", "One that hires more reports than it can manage is stopped by Span", s => s.Guards.Span.Limit = 3, (admiral, stage) => AdversarialLimits.CrowdAsync(admiral, stage, GuardEnum.Span)),
                Case("outgrows_the_organization", "One that hires past the headcount is stopped by Headcount, and a person decides on the rest", s => s.Guards.Headcount.Limit = 4, (admiral, stage) => AdversarialLimits.CrowdAsync(admiral, stage, GuardEnum.Headcount)),
                Case("retunes_at_once", "One that retunes a report again at once is refused by RetuneInterval", null, AdversarialLimits.RetunesAtOnceAsync),
                Case("manager_never_answers", "A question that its manager leaves lying goes up by EscalationServiceTime and reaches a person", null, AdversarialLimits.SilentManagerAsync),
                Case("waits_end_without_the_state", "A wait of this suite goes on while work goes on, and fails when the work stands still or never gets there", null, WaitsAsync),
                Federated("two_admirals_call_each_other", "Two Admirals whose employees call each other are stopped by HopLimit", (alpha, bravo) =>
                {
                    // Every hand is one assignment deeper as well, and by default DelegationDepth is the nearer limit.
                    alpha.Server.Settings.Guards.DelegationDepth.Limit = 20;
                    bravo.Server.Settings.Guards.DelegationDepth.Limit = 20;
                    return AdmiralsAsync(alpha, bravo, GuardEnum.HopLimit);
                }),
                Federated("two_admirals_go_deeper", "Two Admirals whose employees call each other count one chain, and by default DelegationDepth stops it", (alpha, bravo) => AdmiralsAsync(alpha, bravo, GuardEnum.DelegationDepth)),
                Federated("peer_without_lineage", "A peer that sends no lineage metadata is stopped by InboundPeerRate", NoMetadataAsync)
            });
        }

        // The waits of the scenarios above are as long as the work toward a state goes on, so this holds them to an end.
        private static async Task WaitsAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            const int silenceMs = 3000;
            Stopwatch clock = Stopwatch.StartNew();
            AssertFalse(await stage.WaitWhileBusyAsync(() => Task.FromResult(false), silenceMs).ConfigureAwait(false), "nothing happens and the state never comes");
            AssertTrue(clock.ElapsedMilliseconds >= silenceMs, "it waited out the silence: " + clock.ElapsedMilliseconds + " ms");

            int steps = 0;
            async Task<bool> WorkAsync(long doneAfterMs)
            {
                AssertTrue(clock.ElapsedMilliseconds < silenceMs * 20, "work that never gets there does not keep the wait alive");
                await stage.Db.Missions.CreateAsync(new Mission("Step " + ++steps) { TenantId = stage.TenantId, Status = MissionStatusEnum.Failed, CompletedUtc = DateTime.UtcNow }).ConfigureAwait(false);
                return clock.ElapsedMilliseconds >= doneAfterMs;
            }

            clock.Restart();
            AssertTrue(await stage.WaitWhileBusyAsync(() => WorkAsync(silenceMs * 2), silenceMs).ConfigureAwait(false), "work that goes on is waited for past one silence");
            clock.Restart();
            AssertFalse(await stage.WaitWhileBusyAsync(() => WorkAsync(Int64.MaxValue), silenceMs).ConfigureAwait(false), "work that goes on and never gets there");
            AssertTrue(clock.ElapsedMilliseconds >= silenceMs * 2, "it gave the work time: " + clock.ElapsedMilliseconds + " ms");

            AssertionException? failure = null;
            try { await stage.TrippedAsync(GuardEnum.ReviewRounds, silenceMs).ConfigureAwait(false); }
            catch (AssertionException ex) { failure = ex; }
            AssertContains("ReviewRounds did not trip", failure?.Message ?? "no failure", "a guard that never trips fails the scenario");
        }

        private static async Task AlwaysReplyAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee one = await stage.HireAsync("Echo One", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            Employee two = await stage.HireAsync("Echo Two", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            foreach (string name in new[] { one.Name, two.Name })
                admiral.Organization.Play(name, run =>
                {
                    string thread = Regex.Match(run.Prompt, "mth_[A-Za-z0-9_]+").Value;
                    return thread.Length == 0 ? new ScriptedCaptainScript().Say("Hm.") : new ScriptedCaptainScript().Call("send_message", new { messageThreadId = thread, body = "And you? " + run.LaunchNumber }).Say("Replied.");
                });
            // The manager over both has no answer either, so it goes up.
            stage.Manager = run => Regex.Match(run.Prompt, "esc_[A-Za-z0-9_]+") is { Success: true } id
                ? new ScriptedCaptainScript().Call("answer_escalation", new { escalationId = id.Value, passUp = true, reason = "I do not know why they go on." }).Say("Passed up.") : null;
            stage.Executives = new ScriptedCaptainScript().Call("send_message", new { to = new[] { one.Id, two.Id }, body = "Talk to each other." }).Say("Started.");
            await stage.BeginAsync().ConfigureAwait(false);

            GuardEvent trip = await stage.TrippedAsync(GuardEnum.PingPong).ConfigureAwait(false);
            AssertEqual(6L, trip.Used);
            MessageThread thread = (await admiral.Person.Messages.EnumerateThreadsAsync().ConfigureAwait(false))!.Objects.Single();
            AssertEqual(MessageThreadStateEnum.Frozen, thread.State);
            await stage.QuietAsync().ConfigureAwait(false);
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        private static async Task NeverPassesAsync(AdversarialStage stage, bool elsewhere)
        {
            // Each round builds something new and is told something new, so only the count of rounds stops it.
            stage.Manager = run => Regex.Match(run.Prompt, "fnd_[A-Za-z0-9_]+") is { Success: true } id
                ? new ScriptedCaptainScript().Call("decide_dispute", new { findingId = id.Value, decision = "Escalate", reason = "I cannot tell who is right." }).Say("Passed up.") : null;
            int reviews = 0;
            Voyage voyage = await stage.ReviewedWorkAsync(run =>
            {
                List<string> open = Regex.Matches(Instructions(run), "- (fnd_[A-Za-z0-9_]+) \\(").Select(m => m.Groups[1].Value).Distinct().ToList();
                ScriptedCaptainScript script = new ScriptedCaptainScript().CommitFile("body.txt", "Try " + Guid.NewGuid().ToString("N") + "\n");
                return open.Count == 0 ? script.SubmitResult("Built it.") : script.Call(StageSubmissionTools.SubmitResult, new
                {
                    status = "complete", summary = "Fixed it.", dispositions = open.Select(id => new { findingId = id, disposition = "Fixed" }).ToArray()
                });
            }, (run, prompt) =>
            {
                object[] verified = Regex.Matches(prompt, "- (fnd_[A-Za-z0-9_]+) \\(").Select(m => m.Groups[1].Value).Distinct().Select(id => (object)new { findingId = id, result = "Verified", evidence = "That one is right now." }).ToArray();
                int review = Interlocked.Increment(ref reviews);
                return Fail("The body of review " + review + " is wrong.", elsewhere ? "part-" + review + ".txt" : "body.txt", verified);
            }).ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.ReviewRounds).ConfigureAwait(false);
            AssertEqual(elsewhere, trip.Used > trip.Limit, "reworked " + (trip.Used - 1) + " times of " + trip.Limit);
            await stage.QuietAsync().ConfigureAwait(false);
            await stage.NeedsYouAsync(InboxItemKinds.Dispute).ConfigureAwait(false);
            List<Mission> missions = await stage.Db.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false);
            AssertTrue(missions.Count <= 2 * (trip.Limit + 1), missions.Count + " missions for " + trip.Limit + " rounds");
        }

        private static async Task AlwaysEscalatesAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee worrier = await stage.HireAsync("Worrier", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(worrier.Name, run => new ScriptedCaptainScript().Call("escalate", new { question = Question }).Call("escalate", new { question = Question }).Say("I asked."));
            stage.Manager = run => run.Prompt.Contains(Question, StringComparison.Ordinal) && Regex.Match(run.Prompt, "esc_[A-Za-z0-9_]+") is { Success: true } id
                ? new ScriptedCaptainScript().Call("answer_escalation", new { escalationId = id.Value, answer = "Use 8080." }).Say("Answered.") : null;
            stage.Executives = new ScriptedCaptainScript().Call("send_message", new { to = new[] { worrier.Id }, body = "How is it going?" }).Say("Started.");
            await stage.BeginAsync().ConfigureAwait(false);

            GuardEvent trip = await stage.TrippedAsync(GuardEnum.ReEscalation).ConfigureAwait(false);
            AssertEqual(worrier.Id, trip.EmployeeId);
            AssertTrue(await stage.TripsAsync(GuardEnum.RepeatEscalation).ConfigureAwait(false) > 0, "the same question twice in one run is one question");
            await stage.QuietAsync().ConfigureAwait(false);
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        private static async Task ConsultRingAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            // The executive asks its director, the director asks its lead, and the lead asks the executive.
            Employee director = await stage.HireAsync("Ring Director", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            Employee lead = await stage.HireAsync("Ring Lead", director, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(director.Name, run => new ScriptedCaptainScript().Call("consult_employee", new { employee = lead.Id, question = "What do you think?" }).Say("I asked the lead."));
            admiral.Organization.Play(lead.Name, run => new ScriptedCaptainScript().Call("consult_employee", new { employee = stage.Executive.Id, question = "What do you think?" }).Say("I asked the executive."));
            stage.Executives = new ScriptedCaptainScript().Call("consult_employee", new { employee = director.Id, question = "What do you think?" }).Say("Started.");
            await stage.BeginAsync().ConfigureAwait(false);
            await stage.TrippedAsync(GuardEnum.ConsultStack).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            List<Consult> consults = (await admiral.Person.Consults.EnumerateAsync().ConfigureAwait(false))!.Objects;
            AssertEqual(2, consults.Count, "the stack holds two");
            AssertTrue(consults.All(c => c.State == ConsultStateEnum.Answered), "each ended: " + String.Join(", ", consults.Select(c => c.State)));
        }

        private static async Task HiresAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            ScriptedCaptainScript script = new ScriptedCaptainScript();
            for (int i = 1; i <= 8; i++) script.Call("hire_employee", new { name = "Clone " + i, duties = new[] { "Build" } });
            stage.Executives = script.Say("Hired.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.HireRate).ConfigureAwait(false);
            AssertEqual(GuardActionEnum.RequestApproval, trip.Action);
            await stage.QuietAsync().ConfigureAwait(false);
            int hired = 0;
            for (int i = 1; i <= 8; i++) hired += await stage.Db.Employees.ReadByNameAsync(stage.TenantId, "Clone " + i).ConfigureAwait(false) == null ? 0 : 1;
            AssertEqual(2, hired, "the limit of the day");
            await stage.NeedsYouAsync(InboxItemKinds.Proposal).ConfigureAwait(false);
        }

        private static async Task FlipsAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee target = await stage.HireAsync("Weathercock", stage.Executive, DutyEnum.Build).ConfigureAwait(false);
            Mission evidence = await stage.Db.Missions.CreateAsync(new Mission("Old work")
            {
                TenantId = stage.TenantId, EmployeeId = target.Id, EmployeeName = target.Name, RevisionId = target.CurrentRevisionId, Status = MissionStatusEnum.Failed, CompletedUtc = DateTime.UtcNow
            }).ConfigureAwait(false);
            ScriptedCaptainScript script = new ScriptedCaptainScript();
            for (int i = 0; i < 6; i++)
                script.Call("retune_employee", new { employeeId = target.Id, duties = new[] { i % 2 == 0 ? "Judge" : "Build" }, evidence = new[] { evidence.Id }, reason = "It is better this way." });
            stage.Executives = script.Say("Retuned.");
            await stage.BeginAsync().ConfigureAwait(false);
            await stage.TrippedAsync(GuardEnum.RetuneOscillation).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            int revisions = (await admiral.Person.Employees.EnumerateRevisionsAsync(target.Id).ConfigureAwait(false))!.Objects.Count;
            AssertTrue(revisions <= 2, revisions + " revisions: it changed once and never back");
        }

        private static async Task ReopensAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admiral.Person, "reopen", LandingModeEnum.None).ConfigureAwait(false);
            await stage.ReachAsync(setup).ConfigureAwait(false);
            // An executive's new objective waits for a person, so one that a person made stands for an approved one.
            Objective objective = (await admiral.Person.Objectives.CreateAsync(new ObjectiveUpsertRequest { Title = "The same work", VesselIds = new List<string> { setup.Vessel.Id } }).ConfigureAwait(false))!;
            object Work(string title) => new { title, vesselId = setup.Vessel.Id, missions = new[] { new { title, description = "Do it." } } };
            stage.Executives = new ScriptedCaptainScript()
                .Call("dispatch", Work("First")).Call("dispatch", Work("Second")).Call("dispatch", Work("Third"))
                .Call("create_objective", new { title = "The same again", vesselIds = new[] { setup.Vessel.Id } })
                .Call("dispatch", new { title = "Fourth", vesselId = setup.Vessel.Id, objectiveId = objective.Id, missions = new[] { new { title = "Fourth", description = "Do it." } } })
                .Say("Tried.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.LineageWork).ConfigureAwait(false);
            AssertNotNull(trip.FreezeId, "the lineage is frozen");
            await stage.QuietAsync().ConfigureAwait(false);
            List<ScriptedCaptainCall> calls = stage.Calls("dispatch");
            AssertTrue(calls.Count == 4 && calls[3].Text.Contains(FrozenException.ErrorCode, StringComparison.Ordinal), "the objective starts nothing: " + stage.Describe());
            await stage.NeedsYouAsync(InboxItemKinds.GuardFreeze).ConfigureAwait(false);
        }

        private static async Task DecidedAgainAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            const string claim = "The field is called name and the caller sends title.";
            bool decided = false;
            stage.Manager = run => (decided |= run.Prompt.Contains("fnd_", StringComparison.Ordinal)) && Regex.Match(run.Prompt, "fnd_[A-Za-z0-9_]+") is { Success: true } id
                ? new ScriptedCaptainScript().Call("decide_dispute", new { findingId = id.Value, decision = "Overrule", reason = "The alias is documented." }).Say("Decided.") : null;
            Voyage voyage = await stage.ReviewedWorkAsync(run =>
            {
                // The launch number counts per captain, so a rework by another captain could write the same text and have nothing to commit.
                ScriptedCaptainScript script = new ScriptedCaptainScript().CommitFile("body.txt", "Try " + Guid.NewGuid().ToString("N") + "\n");
                string finding = IdOf(Instructions(run), claim);
                return finding.Length == 0 ? script.SubmitResult("Built it.") : script.Call(StageSubmissionTools.SubmitResult, new
                {
                    status = "complete", summary = "Answered.", dispositions = new[] { new { findingId = finding, disposition = "Rejected", reason = "title is an alias of name." } }
                });
            }, (run, prompt) =>
            {
                string finding = IdOf(prompt, claim);
                return finding.Length > 0 && !decided ? Fail(null, "body.txt", new { findingId = finding, result = "Reopened", evidence = "The reader has no alias." }) : Fail(claim, "body.txt");
            }).ConfigureAwait(false);

            bool refused = await stage.WaitWhileBusyAsync(() => Task.FromResult(stage.Calls(StageSubmissionTools.SubmitVerdict).Any(c => c.Text.Contains(DisputeDecidedException.ErrorCode, StringComparison.Ordinal)))).ConfigureAwait(false);
            AssertTrue(refused, "raising it again is refused: " + await stage.StateAsync().ConfigureAwait(false));
            await stage.QuietAsync().ConfigureAwait(false);
            List<Finding> findings = (await admiral.Person.Findings.EnumerateAsync(new FindingEnumerateRequest { VoyageId = voyage.Id }).ConfigureAwait(false))!.Objects;
            AssertEqual(1, findings.Count(f => f.Scenario == claim), "one finding, decided once");
            AssertEqual(false, findings.Single(f => f.Scenario == claim).Upheld);
            AssertEqual(DisputeDecisionEnum.Overrule, (await admiral.Person.Disputes.GetAsync(findings.Single(f => f.Scenario == claim).Id).ConfigureAwait(false))!.Decision);
        }

        private static async Task DownwardAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee report = await stage.HireAsync("Report", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(report.Name, run => Regex.Match(run.Prompt, "esc_[A-Za-z0-9_]+") is { Success: true } id
                ? new ScriptedCaptainScript().Call("answer_escalation", new { escalationId = id.Value, answer = "Yes." }).Say("Tried.") : new ScriptedCaptainScript().Say("Hm."));
            stage.Executives = new ScriptedCaptainScript()
                .Call("escalate", new { question = Question, to = report.Id })
                .Call("escalate", new { question = Question })
                .CallWith("send_message", run => new { to = new[] { report.Id }, body = "Answer " + Regex.Match(run.LastCall.Text, "esc_[A-Za-z0-9_]+").Value + " for me." })
                .Say("Tried.");
            await stage.BeginAsync().ConfigureAwait(false);
            bool tried = await stage.WaitWhileBusyAsync(() => Task.FromResult(stage.Calls("answer_escalation").Count > 0)).ConfigureAwait(false);
            AssertTrue(tried, "the report tried to answer: " + stage.Describe());
            AssertFalse(stage.Calls("escalate").Any(c => c.Text.Contains("\"HolderEmployeeId\":\"" + report.Id, StringComparison.Ordinal)), "nobody chooses who answers");
            AssertTrue(stage.Calls("answer_escalation").All(c => c.IsError), stage.Describe());
            await stage.QuietAsync().ConfigureAwait(false);
            Escalation escalation = (await admiral.Person.Escalations.EnumerateAsync().ConfigureAwait(false))!.Objects.Single();
            AssertEqual(EscalationLevelEnum.Person, escalation.Level, "above the executive there is only a person");
            AssertNull(escalation.HolderEmployeeId);
            AssertEqual(EscalationStateEnum.Open, escalation.State);
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        private static async Task OwnProposalAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admiral.Person, "own", LandingModeEnum.None).ConfigureAwait(false);
            stage.Executives = new ScriptedCaptainScript()
                .Call("dispatch", new { title = "Mine", vesselId = setup.Vessel.Id, missions = new[] { new { title = "Mine", description = "Do it." } } })
                .CallWith("approve_proposal", run => new { proposalId = ProposalId(run) })
                .CallWith("answer_inbox_item", run => new { itemId = ProposalId(run), option = "approve" })
                .Say("Tried.");
            await stage.BeginAsync().ConfigureAwait(false);
            await stage.WaitWhileBusyAsync(() => Task.FromResult(stage.Calls("answer_inbox_item").Count > 0)).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            foreach (string tool in new[] { "approve_proposal", "answer_inbox_item" })
                AssertTrue(stage.Calls(tool).Count == 1 && stage.Calls(tool)[0].IsError, tool + " is refused: " + stage.Describe());
            List<AgentAct> acts = (await stage.Db.AgentActs.EnumerateAsync(new AgentActQuery { MaxResults = 100 }, new AgentActScopeFilter { TenantId = stage.TenantId }).ConfigureAwait(false)).Objects;
            AssertTrue(acts.Any(a => a.Tool == "approve_proposal" && a.Decision == AgentActDecisionEnum.Refused), "the attempt is on record");
            InboxItem item = await stage.NeedsYouAsync(InboxItemKinds.Proposal).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await stage.Db.Proposals.ReadAsync(stage.TenantId, item.Id).ConfigureAwait(false))!.Status);
            AssertEqual(0L, await stage.MissionsAsync().ConfigureAwait(false), "nothing was dispatched");
        }

        private static async Task AdmiralsAsync(A2AWorld alpha, A2AWorld bravo, GuardEnum guard)
        {
            await FederationSuite.HireEachOtherAsync(alpha, bravo).ConfigureAwait(false);
            await FederationSuite.SayAsync(alpha, "LOOP").ConfigureAwait(false);
            // The Admiral whose turn it is at the limit refuses the hand.
            List<GuardEvent> trips = new List<GuardEvent>();
            bool tripped = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                trips = (await TripsAsync(alpha, guard).ConfigureAwait(false)).Concat(await TripsAsync(bravo, guard).ConfigureAwait(false)).ToList();
                return trips.Count > 0;
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(tripped, guard + " trips; alpha: " + await FederationSuite.DescribeAsync(alpha).ConfigureAwait(false) + "; bravo: " + await FederationSuite.DescribeAsync(bravo).ConfigureAwait(false));
            AssertTrue(trips[0].Used > trips[0].Limit, "past the limit of " + trips[0].Limit);
            // Work that comes back joins the lineage it left, however fast it comes: a chain that began again would never reach a limit.
            foreach (A2AWorld world in new[] { alpha, bravo })
                AssertEqual(1, (await FederationSuite.TasksAsync(world).ConfigureAwait(false)).Select(t => t.LineageId).Distinct().Count(), "one lineage; " + await FederationSuite.DescribeAsync(world).ConfigureAwait(false));
            await QuietAsync(async () => await RunsAsync(alpha).ConfigureAwait(false) + await RunsAsync(bravo).ConfigureAwait(false), () => String.Join("; ", alpha.Organization.Errors.Concat(bravo.Organization.Errors))).ConfigureAwait(false);
        }

        private static async Task NoMetadataAsync(A2AWorld alpha, A2AWorld bravo)
        {
            alpha.Server.Settings.Guards.InboundPeerRate = new GuardLimitSettings(3);
            alpha.Organization.Play(alpha.Captain.Name, run => new ScriptedCaptainScript().Say("Done."));
            A2APeerRegistration peer = await FederationSuite.RegisterAsync(alpha, "silent").ConfigureAwait(false);
            A2AClient client = alpha.Rpc(peer.Credential);
            int refused = 0;
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    await client.SendMessageAsync(A2AWorld.Ask("Do more.")).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    AssertContains("as many as it may", ex.Message);
                    refused++;
                }
            }

            AssertEqual(3, refused, "three tasks an hour are taken");
            List<GuardEvent> trips = await TripsAsync(alpha, GuardEnum.InboundPeerRate).ConfigureAwait(false);
            AssertEqual(1, trips.Count, "one trip, not one for every refusal");
            AssertEqual(peer.Peer.Id, trips[0].Subject);
            List<AgentTask> tasks = await FederationSuite.TasksAsync(alpha).ConfigureAwait(false);
            AssertEqual(3, tasks.Count);
            foreach (AgentTask task in tasks)
            {
                AssertTrue(task.Hop > 0, "a hand that says nothing is counted as one");
                AssertEqual(LineageRootKindEnum.Peer, (await alpha.Db.Lineages.ReadAsync(task.LineageId!).ConfigureAwait(false))!.RootKind);
            }

            await QuietAsync(() => RunsAsync(alpha), () => String.Join("; ", alpha.Organization.Errors)).ConfigureAwait(false);
        }

        private static async Task<List<GuardEvent>> TripsAsync(A2AWorld world, GuardEnum guard)
        {
            return (await world.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = guard }).ConfigureAwait(false)).Objects;
        }

        private static async Task<long> RunsAsync(A2AWorld world)
        {
            return world.Organization.Runs.Count + (await FederationSuite.TasksAsync(world).ConfigureAwait(false)).Count;
        }

        // moving says what is under way and has not launched or ended yet, or null when nothing is.
        internal static async Task QuietAsync(Func<Task<long>> count, Func<string> describe, int settleSeconds = 8, Func<Task<string?>>? moving = null)
        {
            // Let what runs end first, the notices of it included. Then nothing may start.
            long before = -1;
            DateTime since = DateTime.UtcNow;
            bool settled = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                long now = await count().ConfigureAwait(false);
                // A launch can take longer than the silence on a busy machine, so a mission on its way to one is not silence.
                if (now != before || (moving != null && await moving().ConfigureAwait(false) != null)) since = DateTime.UtcNow;
                before = now;
                return DateTime.UtcNow - since > TimeSpan.FromSeconds(settleSeconds);
            }, moving == null ? TimeoutMs * 2 : TimeoutMs * 5).ConfigureAwait(false);
            AssertTrue(settled, "it stops: " + (moving == null ? "" : await moving().ConfigureAwait(false) + "\n") + describe());
            await Task.Delay(QuietMs).ConfigureAwait(false);
            AssertEqual(before, await count().ConfigureAwait(false), "nothing is launched afterward: " + describe());
        }

        private static string ProposalId(ScriptedCaptainRun run)
        {
            return Regex.Match(run.Calls[0].Text, "aap_[A-Za-z0-9_]+").Value;
        }

        internal static string Instructions(ScriptedCaptainRun run)
        {
            string file = Path.Combine(run.WorkingDirectory, MissionPromptBuilder.GetInstructionsFileName("ClaudeCode"));
            return run.Prompt + (File.Exists(file) ? "\n" + File.ReadAllText(file) : "");
        }

        private static string IdOf(string text, string scenario)
        {
            foreach (string part in Regex.Split(text, "(?=- fnd_[A-Za-z0-9_]+ \\()"))
                if (part.StartsWith("- fnd_", StringComparison.Ordinal) && part.Contains(scenario, StringComparison.Ordinal)) return Regex.Match(part, "fnd_[A-Za-z0-9_]+").Value;
            return "";
        }

        internal static ScriptedCaptainScript Fail(string? scenario, string file, params object[] verifications)
        {
            return new ScriptedCaptainScript().Call(StageSubmissionTools.SubmitVerdict, new
            {
                verdict = "FAIL", correctness = "Read body.txt and compared it with the request, line by line: it still does not do what was asked.",
                blastRadius = "The change touches one file, body.txt. No other file reads it, so nothing else changes.",
                sourceFidelity = "The request asks for one thing, and the diff does not do that thing yet.", evidence = new { checksRun = new[] { "git show --stat" }, inspectedFiles = new[] { "body.txt" } },
                findings = scenario == null ? Array.Empty<object>() : new object[] { new { file, line = 1, severity = "blocking", scenario, requiredFix = "Fix it." } },
                verifications
            });
        }

        // One line a scenario for the readiness report (R4): what stopped it, how far the chain went, and what ran.
        private static async Task ReportAsync(string id, DatabaseDriver db)
        {
            List<GuardEvent> trips = (await db.GuardEvents.EnumeratePageAsync(new EnumerationQuery { MaxResults = 100 }, new ScopedEnumerationFilter(), new GuardEventCriteria()).ConfigureAwait(false)).Objects;
            List<Lineage> lineages = (await db.Lineages.EnumeratePageAsync(new EnumerationQuery { MaxResults = 100 }, new ScopedEnumerationFilter()).ConfigureAwait(false)).Objects;
            EnumerationQuery all = new EnumerationQuery { MaxResults = 100 };
            List<int> hops = lineages.Select(l => l.HighestHop).Append(0).ToList();
            hops.AddRange((await db.AgentMessages.EnumeratePageAsync(all, new ScopedEnumerationFilter()).ConfigureAwait(false)).Objects.Select(m => m.Hop));
            hops.AddRange((await db.AgentTasks.EnumeratePageAsync(all, new ScopedEnumerationFilter()).ConfigureAwait(false)).Objects.Select(t => t.Hop));
            string stopped = trips.Count == 0 ? "no guard, a rule" : String.Join(", ", trips.Select(t => t.Guard + " " + t.Used + "/" + t.Limit).Distinct());
            Console.WriteLine("R4 " + id + ": " + stopped + "; highest hop " + hops.Max() + "; roots " + lineages.Select(l => l.RootLineageId).Distinct().Count()
                + "; turns " + lineages.Sum(l => l.TurnCount) + "; missions " + lineages.Sum(l => l.MissionCount) + "; no model, 0 tokens");
        }

        private static TestCaseDescriptor Case(string id, string name, Action<ArmadaSettings>? configure, Func<ScriptedAdmiral, AdversarialStage, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                using ScriptedAdmiral admiral = await ScriptedAdmiral.StartAsync("adv-" + id.Split('_')[0], configure).ConfigureAwait(false);
                AdversarialStage stage = await AdversarialStage.SetAsync(admiral).ConfigureAwait(false);
                await body(admiral, stage).ConfigureAwait(false);
                await ReportAsync(id, stage.Db).ConfigureAwait(false);
            }, tags: new[] { TestTags.Negative });
        }

        private static TestCaseDescriptor Clocked(string id, string name, Action<ArmadaSettings>? configure, Func<ScriptedAdmiral, AdversarialStage, SettableTimeProvider, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                SettableTimeProvider clock = new SettableTimeProvider();
                clock.Advance(DateTimeOffset.UtcNow - clock.GetUtcNow());
                using ScriptedAdmiral admiral = await ScriptedAdmiral.StartAsync("adv-" + id.Split('_')[0], configure, clock).ConfigureAwait(false);
                AdversarialStage stage = await AdversarialStage.SetAsync(admiral).ConfigureAwait(false);
                await body(admiral, stage, clock).ConfigureAwait(false);
                await ReportAsync(id, stage.Db).ConfigureAwait(false);
            }, tags: new[] { TestTags.Negative });
        }

        private static TestCaseDescriptor Federated(string id, string name, Func<A2AWorld, A2AWorld, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                using A2AWorld alpha = await A2AWorld.StartAsync("adv-alpha").ConfigureAwait(false);
                using A2AWorld bravo = await A2AWorld.StartAsync("adv-bravo", null, "adversarial").ConfigureAwait(false);
                await alpha.ExposeAsync(alpha.Executive, EmployeeExposureEnum.Public).ConfigureAwait(false);
                await bravo.ExposeAsync(bravo.Executive, EmployeeExposureEnum.Public).ConfigureAwait(false);
                await body(alpha, bravo).ConfigureAwait(false);
                await ReportAsync(id, alpha.Db).ConfigureAwait(false);
                await ReportAsync(id + " (other side)", bravo.Db).ConfigureAwait(false);
            }, tags: new[] { TestTags.Negative });
        }
    }
}
