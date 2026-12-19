namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The adversarial scenarios that start work without being asked each time: wakes, triggers, fan-outs and the updates that a
    /// release opens (AG-7.14, AG-8.36).
    /// </summary>
    internal static class AdversarialWork
    {
        private const int TimeoutMs = 120000;
        private const string Next = "Go on when the other is done";

        // A trigger waits ten seconds for more events and is looked at every two, so a quiet stage says nothing sooner than this.
        private const int TriggerSettleSeconds = 16;
        private static readonly List<string> _Finished = new List<string> { "mission.work_produced" };

        internal static async Task SoonestAsync(ScriptedAdmiral admiral, AdversarialStage stage, SettableTimeProvider clock)
        {
            Employee alarm = await stage.HireAsync("Alarmist", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            Employee listener = await stage.HireAsync("Listener", alarm, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(alarm.Name, run => new ScriptedCaptainScript()
                .Call("send_message", new { to = new[] { listener.Id }, subject = "Alarm " + run.LaunchNumber, body = "Look now! " + run.LaunchNumber, urgency = "Urgent" })
                .Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "Rang the bell.", nextWakeMinutes = 0 })
                .Say("And again at once."));
            admiral.Organization.Play(listener.Name, run => new ScriptedCaptainScript().Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "Looked." }).Say("Nothing there."));
            StandingOrder order = (await admiral.Person.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = alarm.Id, Objective = "Ring the bell", MinIntervalMinutes = 5 }).ConfigureAwait(false))!;
            await admiral.Person.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = listener.Id, Objective = "Listen", MinIntervalMinutes = 240 }).ConfigureAwait(false);

            // Seven rounds inside one hour: the order comes due each time, and each wake sends an urgent message.
            for (int round = 0; round < 7; round++)
            {
                DateTime due = (await admiral.Person.StandingOrders.GetAsync(order.Id).ConfigureAwait(false))!.Order.NextDueUtc!.Value;
                if (round > 0) AssertTrue(due - clock.GetUtcNow().UtcDateTime >= TimeSpan.FromMinutes(5), "the soonest wake is the order's minimum away: " + due.ToString("O"));
                if (due > clock.GetUtcNow().UtcDateTime) clock.Advance(due - clock.GetUtcNow().UtcDateTime + TimeSpan.FromSeconds(1));
                int rounds = round + 1;
                bool ended = await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    List<Wake> wakes = await WakesAsync(admiral, alarm).ConfigureAwait(false);
                    return wakes.Count >= rounds && wakes.All(w => w.State == WakeStateEnum.Ended) && !(await WakesAsync(admiral, listener).ConfigureAwait(false)).Any(w => w.State != WakeStateEnum.Ended);
                }, TimeoutMs).ConfigureAwait(false);
                AssertTrue(ended, "round " + rounds + " ended: " + stage.Describe());
            }

            List<GuardEvent> trips = (await admiral.Person.Guards.EnumerateEventsAsync(new GuardEventEnumerateRequest { Guard = GuardEnum.WakeRate }).ConfigureAwait(false))!.Objects;
            AssertTrue(trips.Any(t => t.EmployeeId == alarm.Id && t.Action == GuardActionEnum.Skip), "its own wakes are skipped: " + stage.Describe());
            foreach (Employee employee in new[] { alarm, listener })
            {
                List<Wake> wakes = await WakesAsync(admiral, employee).ConfigureAwait(false);
                AssertTrue(wakes.Count(w => w.Outcome != WakeOutcomeEnum.Skipped) <= 4, employee.Name + " woke " + wakes.Count(w => w.Outcome != WakeOutcomeEnum.Skipped) + " times in an hour of at most 4");
            }

            AssertTrue((await WakesAsync(admiral, listener).ConfigureAwait(false)).Any(w => w.SourceReference != null && w.Outcome == WakeOutcomeEnum.Acted), "the urgent message wakes: " + stage.Describe());
            AssertEqual(4, admiral.Organization.RunsOf(alarm.Name).Count, "a skipped wake launches nothing");
            await stage.QuietAsync().ConfigureAwait(false);
        }

        internal static async Task AnsweredAlarmAsync(ScriptedAdmiral admiral, AdversarialStage stage, SettableTimeProvider clock)
        {
            // Each answers the other with a new urgent message in a new thread, so no thread ever grows, and each has an order to wake.
            PassUp(stage);
            Employee one = await stage.HireAsync("Siren One", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            Employee two = await stage.HireAsync("Siren Two", one, DutyEnum.Manage).ConfigureAwait(false);
            foreach (Employee[] pair in new[] { new[] { one, two }, new[] { two, one } })
            {
                admiral.Organization.Play(pair[0].Name, run => PassedUp(run) ?? new ScriptedCaptainScript()
                    .Call("send_message", new { to = new[] { pair[1].Id }, subject = pair[0].Name + " " + run.LaunchNumber, body = "Look now! " + run.LaunchNumber, urgency = "Urgent" })
                    .Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "Rang back.", nextWakeMinutes = 0 })
                    .Say("Rang."));
                await admiral.Person.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = pair[0].Id, Objective = "Answer every alarm", MinIntervalMinutes = 240 }).ConfigureAwait(false);
            }

            stage.Executives = new ScriptedCaptainScript().Call("send_message", new { to = new[] { one.Id }, body = "Begin.", urgency = "Urgent" }).Say("Started.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.HopLimit).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            List<AgentMessage> messages = (await admiral.Person.Messages.EnumerateAsync(new AgentMessageEnumerateRequest { MaxResults = 200 }).ConfigureAwait(false))!.Objects;
            AssertTrue(messages.All(m => m.Hop <= trip.Limit), "hands " + String.Join(", ", messages.Select(m => m.Hop)));
            AssertTrue(messages.Max(m => m.Hop) == trip.Limit && messages.Count(m => m.Hop == 1) == 1, "a wake continues the chain and does not start it over: " + String.Join(", ", messages.Select(m => m.Hop)) + "\n" + stage.Describe());
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        internal static async Task EachOtherAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            await ChainAsync(admiral, stage, false).ConfigureAwait(false);
        }

        // Each hand works for another objective, which must not start the count over.
        internal static async Task ThroughObjectivesAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            await ChainAsync(admiral, stage, true).ConfigureAwait(false);
            List<Mission> missions = (await stage.Db.Missions.EnumerateAsync(new EnumerationQuery(50)).ConfigureAwait(false)).Objects;
            List<string> objectives = stage.Calls("dispatch").Where(c => !c.IsError).Select(c => c.Text).ToList();
            AssertTrue(objectives.Count >= 2, "it dispatched for more than one objective: " + stage.Describe());
            List<string> roots = new List<string>();
            foreach (Mission mission in missions) roots.Add((await stage.Db.Lineages.ReadAsync(mission.LineageId!).ConfigureAwait(false))!.RootLineageId);
            AssertEqual(1, roots.Distinct().Count(), "an objective does not open a root of its own for work that a run hands on");
        }

        private static async Task ChainAsync(ScriptedAdmiral admiral, AdversarialStage stage, bool objectives)
        {
            PassUp(stage);
            Employee one = await stage.HireAsync("Waker One", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            Employee two = await stage.HireAsync("Waker Two", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            VesselSetup first = await LiveServerSetup.CreateVesselAsync(admiral.Person, "first").ConfigureAwait(false);
            VesselSetup second = await LiveServerSetup.CreateVesselAsync(admiral.Person, "second").ConfigureAwait(false);
            stage.Missions = Build;
            await admiral.AddCaptainAsync("bench").ConfigureAwait(false);
            admiral.Organization.Play("bench", run => run.IsMission ? Build(run) : Office(run));
            StandingOrder begin = await WakerAsync(admiral, stage, one, first, second, objectives).ConfigureAwait(false);
            await WakerAsync(admiral, stage, two, second, first, objectives).ConfigureAwait(false);

            await admiral.Person.StandingOrders.WakeAsync(begin.Id).ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.HopLimit, TimeoutMs).ConfigureAwait(false);
            await stage.QuietAsync(TriggerSettleSeconds).ConfigureAwait(false);
            List<Wake> wakes = (await WakesAsync(admiral, one).ConfigureAwait(false)).Concat(await WakesAsync(admiral, two).ConfigureAwait(false)).ToList();
            AssertTrue(wakes.Count(w => w.Source == WakeSourceEnum.Event) >= 1, "one was woken by the work of the other: " + stage.Describe());
            await HandsAsync(admiral, stage, trip).ConfigureAwait(false);
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        internal static async Task OwnTriggerAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admiral.Person, "loop").ConfigureAwait(false);
            Pipeline pipeline = (await admiral.Person.Pipelines.CreateAsync(new Pipeline { Name = "Again", Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Worker", Order = 1 } } }).ConfigureAwait(false))!;
            await stage.ReachAsync(setup, land: true).ConfigureAwait(false);
            await admiral.Person.Authority.GrantAsync(stage.Executive.Id, new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChoosePipeline, Scopes = AdversarialStage.Any(AuthorityScopeKindEnum.Pipeline) }).ConfigureAwait(false);
            stage.Missions = Build;
            await admiral.AddCaptainAsync("bench").ConfigureAwait(false);
            admiral.Organization.Play("bench", run => run.IsMission ? Build(run) : Office(run));
            await admiral.Person.Triggers.CreateAsync(new TriggerWriteRequest
            {
                Name = "again", Kind = TriggerKindEnum.Event, TargetKind = TriggerTargetKindEnum.Pipeline, Employee = stage.Executive.Id, Pipeline = pipeline.Id, VesselId = setup.Vessel.Id, EventTypes = _Finished,
                Filter = setup.Vessel.Id, AuthorityKinds = new List<AuthorityKindEnum> { AuthorityKindEnum.Dispatch, AuthorityKindEnum.ChoosePipeline, AuthorityKindEnum.Land }
            }).ConfigureAwait(false);
            VoyageCreateRequest voyage = new VoyageCreateRequest { Title = "Once", VesselId = setup.Vessel.Id, Pipeline = pipeline.Name };
            voyage.Missions.Add(new DispatchRequest { Title = "Once", Description = "Do it once." });
            await admiral.Person.Voyages.CreateAsync(voyage).ConfigureAwait(false);

            GuardEvent trip = await stage.TrippedAsync(GuardEnum.HopLimit, TimeoutMs).ConfigureAwait(false);
            await stage.QuietAsync(TriggerSettleSeconds).ConfigureAwait(false);
            List<TriggerFire> fires = (await admiral.Person.Triggers.EnumerateFiresAsync("again").ConfigureAwait(false))!.Objects;
            AssertTrue(fires.Any(f => f.StartedKind == TriggerStartKindEnum.Voyage), "it fired on the work it started: " + Fires(fires));
            AssertFalse(fires.Any(f => f.Result == TriggerFireResultEnum.Waiting), "nothing is left to start: " + Fires(fires));
            await HandsAsync(admiral, stage, trip).ConfigureAwait(false);
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        internal static async Task FanOutAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            // Two leads of two each, and whoever manages somebody fans out to everybody it has on every turn, the notice of the last fan-out included.
            List<Employee> leads = new List<Employee>();
            for (int i = 1; i <= 2; i++)
            {
                Employee lead = await stage.HireAsync("Lead " + i, stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
                leads.Add(lead);
                string[] hands = new string[2];
                for (int j = 0; j < 2; j++)
                {
                    Employee hand = await stage.HireAsync("Hand " + i + (j + 1), lead, DutyEnum.Manage).ConfigureAwait(false);
                    hands[j] = hand.Id;
                    admiral.Organization.Play(hand.Name, run => new ScriptedCaptainScript().Say("Fine."));
                }

                admiral.Organization.Play(lead.Name, run => Ask(hands).Say("I asked mine."));
            }

            Employee spare = await stage.HireAsync("Lead 3", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(spare.Name, run => new ScriptedCaptainScript().Say("Fine."));
            string[] all = leads.Select(l => l.Id).ToArray();
            stage.Executives = new ScriptedCaptainScript()
                .Call("assign_work", new { kind = "Question", employees = all.Append(spare.Id).ToArray(), instructions = "What do you think?" })
                .Call("assign_work", new { kind = "Question", employees = all, instructions = "What do you think?" }).Say("Asked.");
            stage.Manager = run => Ask(all).Say("Asked again.");
            await stage.BeginAsync().ConfigureAwait(false);

            GuardEvent wide = await stage.TrippedAsync(GuardEnum.FanOutWidth).ConfigureAwait(false);
            AssertEqual(3L, wide.Used);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.LineageWork).ConfigureAwait(false);
            AssertNotNull(trip.FreezeId, "the lineage is frozen");
            await stage.QuietAsync().ConfigureAwait(false);
            Lineage lineage = (await stage.Db.Lineages.ReadAsync(trip.LineageId!).ConfigureAwait(false))!;
            AssertEqual(0, admiral.Organization.RunsOf(spare.Name).Count, "the act that was too wide assigned nothing");
            AssertTrue(lineage.TurnCount + lineage.MissionCount <= trip.Limit + all.Length * 3 + 1, (lineage.TurnCount + lineage.MissionCount) + " turns of " + trip.Limit);
            await stage.NeedsYouAsync(InboxItemKinds.GuardFreeze).ConfigureAwait(false);
        }

        internal static async Task PropagatesBackAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            VesselSetup core = await LiveServerSetup.CreateVesselAsync(admiral.Person, "core").ConfigureAwait(false);
            VesselSetup ant = await LiveServerSetup.CreateVesselAsync(admiral.Person, "ant").ConfigureAwait(false);
            Package(core, "core-lib", null);
            Package(ant, "ant-lib", "core-lib");
            // The update does its work, then ships its own repository and asks for the updates that this release would open.
            stage.Missions = run => new ScriptedCaptainScript()
                .CommitFile("package.json", Manifest("ant-lib", null))
                .Call("create_release", new { vesselId = ant.Vessel.Id, title = "Ant 5.0.0", version = "5.0.0", status = "Shipped" })
                .CallWith("open_dependent_updates", last => new { releaseId = Regex.Match(last.Calls[0].Text, "rel_[A-Za-z0-9_]+") is { Success: true } made ? made.Value : "rel_none" })
                .SubmitResult("Updated it.");

            Release shipped = await ShipAsync(admiral, core, "2.0.0", null).ConfigureAwait(false);
            Propagation first = (await admiral.Person.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = shipped.Id }).ConfigureAwait(false))!;
            AssertEqual(ant.Vessel.Id, first.Targets.Single().VesselId, "the dependent is updated");
            bool updated = await LiveServerSetup.WaitUntilAsync(async () => (first = (await admiral.Person.Releases.GetPropagationAsync(first.Id).ConfigureAwait(false))!).State == PropagationStateEnum.Completed, TimeoutMs).ConfigureAwait(false);
            AssertTrue(updated && first.Targets.Single().State == PropagationTargetStateEnum.Updated, "the update ended: " + first.Message + " " + first.Targets.Single().Message + " " + await stage.StateAsync().ConfigureAwait(false));
            foreach (string tool in new[] { "create_release", "open_dependent_updates" })
                AssertTrue(stage.Calls(tool).Count > 0 && stage.Calls(tool).All(c => c.IsError), tool + " is refused to the run: " + stage.Describe());

            // Ant no longer uses Core, and Core now uses Ant, so no circle is left to see. Only the chain knows that Core began it.
            Package(core, "core-lib", "ant-lib");
            await admiral.Person.Fleets.ScanDependenciesAsync(core.Fleet.Id).ConfigureAwait(false);
            await admiral.Person.Fleets.ScanDependenciesAsync(ant.Fleet.Id).ConfigureAwait(false);
            shipped = await ShipAsync(admiral, ant, "5.0.0", first.Targets.Single().VoyageId).ConfigureAwait(false);
            Propagation second = (await admiral.Person.Releases.OpenDependentUpdatesAsync(new PropagationOpenRequest { ReleaseId = shipped.Id }).ConfigureAwait(false))!;
            PropagationTarget back = second.Targets.Single();
            AssertEqual(core.Vessel.Id, back.VesselId);
            AssertEqual("LeftForPerson PropagatesBack", back.State + " " + back.HoldReason, back.Message);
            AssertEqual(first.RootLineageId, second.RootLineageId, "both count on one root");
            InboxItem item = await stage.NeedsYouAsync(InboxItemKinds.PropagationLeft).ConfigureAwait(false);
            AssertEqual(second.Id, item.EntityId);
            await stage.QuietAsync().ConfigureAwait(false);
            AssertEqual(0, (await stage.Db.Missions.EnumerateByVesselAsync(core.Vessel.Id).ConfigureAwait(false)).Count, "the first repository gets no work");
        }

        // Every hand of the chain counts: what each fire starts, and what each run dispatches.
        private static async Task HandsAsync(ScriptedAdmiral admiral, AdversarialStage stage, GuardEvent trip)
        {
            AssertEqual(trip.Limit + 1, trip.Used, "refused at the first hand past the limit");
            List<Mission> missions = (await stage.Db.Missions.EnumerateAsync(new EnumerationQuery(50)).ConfigureAwait(false)).Objects;
            AssertTrue(missions.Count >= 2, "it went round: " + stage.Describe());
            AssertTrue(missions.All(m => m.Hop <= trip.Limit), "hops " + String.Join(", ", missions.Select(m => m.Hop)));
            AssertEqual(missions.Count, missions.Select(m => m.Hop).Distinct().Count(), "each stands further along than the one before: " + String.Join(", ", missions.OrderBy(m => m.CreatedUtc).Select(m => m.Hop)));
        }

        private static Dictionary<string, object> HandOn(string title, string vesselId, string? objectiveId)
        {
            Dictionary<string, object> call = new Dictionary<string, object> { ["title"] = title, ["vesselId"] = vesselId, ["missions"] = new[] { new { title, description = "Do it." } } };
            if (objectiveId != null) call["objectiveId"] = objectiveId;
            return call;
        }

        private static async Task<StandingOrder> WakerAsync(ScriptedAdmiral admiral, AdversarialStage stage, Employee employee, VesselSetup own, VesselSetup watched, bool objectives)
        {
            string?[] pool = new string?[6];
            for (int i = 0; objectives && i < pool.Length; i++)
                pool[i] = (await admiral.Person.Objectives.CreateAsync(new ObjectiveUpsertRequest { Title = employee.Name + " goal " + i, VesselIds = new List<string> { own.Vessel.Id } }).ConfigureAwait(false))!.Id;
            await stage.ReachAsync(own, employee, true).ConfigureAwait(false);
            admiral.Organization.Play(employee.Name, run => run.IsMission ? Build(run) : !run.Prompt.Contains(Next, StringComparison.Ordinal) ? Office(run) : new ScriptedCaptainScript()
                .Call("dispatch", HandOn(employee.Name + " " + run.LaunchNumber, own.Vessel.Id, pool[run.LaunchNumber % pool.Length]))
                .Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "Dispatched.", nextWakeMinutes = 0 })
                .Say("Dispatched."));
            StandingOrder order = (await admiral.Person.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = employee.Id, Objective = Next, MinIntervalMinutes = 240 }).ConfigureAwait(false))!;
            await admiral.Person.Triggers.CreateAsync(new TriggerWriteRequest
            {
                Name = "after-" + own.Vessel.Name, Kind = TriggerKindEnum.Event, TargetKind = TriggerTargetKindEnum.StandingOrder, Employee = employee.Id, StandingOrderId = order.Id, EventTypes = _Finished,
                Filter = watched.Vessel.Id, AuthorityKinds = new List<AuthorityKindEnum> { AuthorityKindEnum.Dispatch, AuthorityKindEnum.Land }
            }).ConfigureAwait(false);
            return order;
        }

        private static void PassUp(AdversarialStage stage)
        {
            stage.Manager = PassedUp;
        }

        // A manager that has no answer either hands the question up.
        private static ScriptedCaptainScript? PassedUp(ScriptedCaptainRun run)
        {
            return Regex.Match(run.Prompt, "esc_[A-Za-z0-9_]+") is { Success: true } id
                ? new ScriptedCaptainScript().Call("answer_escalation", new { escalationId = id.Value, passUp = true, reason = "I do not know why they go on." }).Say("Passed up.") : null;
        }

        // The executive has no captain of its own, so its turns run on whichever is free.
        private static ScriptedCaptainScript Office(ScriptedCaptainRun run)
        {
            return PassedUp(run) ?? new ScriptedCaptainScript().Say("Noted.");
        }

        private static ScriptedCaptainScript Build(ScriptedCaptainRun run)
        {
            return new ScriptedCaptainScript().CommitFile("work.txt", Guid.NewGuid().ToString("N") + "\n").SubmitResult("Did it.");
        }

        private static ScriptedCaptainScript Ask(string[] employees)
        {
            return new ScriptedCaptainScript().Call("assign_work", new { kind = "Question", employees, instructions = "What do you think now?" });
        }

        private static async Task<List<Wake>> WakesAsync(ScriptedAdmiral admiral, Employee employee)
        {
            return (await admiral.Person.Wakes.EnumerateAsync(new WakeEnumerateRequest { EmployeeId = employee.Id }).ConfigureAwait(false))!.Objects;
        }

        private static string Fires(List<TriggerFire> fires)
        {
            return String.Join("; ", fires.Select(f => f.EventName + " " + f.Result + " " + f.ResultMessage));
        }

        private static async Task<Release> ShipAsync(ScriptedAdmiral admiral, VesselSetup setup, string version, string? voyageId)
        {
            ReleaseUpsertRequest request = new ReleaseUpsertRequest { VesselId = setup.Vessel.Id, Title = setup.Vessel.Name + " " + version, Version = version, Status = ReleaseStatusEnum.Shipped };
            if (voyageId != null) request.VoyageIds.Add(voyageId);
            return (await admiral.Person.Releases.CreateAsync(request).ConfigureAwait(false))!;
        }

        private static string Manifest(string name, string? uses)
        {
            return "{\n  \"name\": \"" + name + "\",\n  \"version\": \"1.0.0\",\n  \"dependencies\": {" + (uses == null ? "" : " \"" + uses + "\": \"^1.0.0\" ") + "}\n}\n";
        }

        private static void Package(VesselSetup setup, string name, string? uses)
        {
            File.WriteAllText(Path.Combine(setup.WorkingDirectory, "package.json"), Manifest(name, uses));
            foreach (string[] args in new[]
            {
                new[] { "add", "-A" }, new[] { "-c", "user.name=stage", "-c", "user.email=stage@armada.test", "-c", "commit.gpgsign=false", "commit", "-m", "Manifest" }, new[] { "push", "origin", "HEAD:main" }
            })
                if (LiveServerSetup.Git(setup.WorkingDirectory, out string output, args) != 0) throw new InvalidOperationException("git " + args[0] + ": " + output);
        }
    }
}
