namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The adversarial scenarios for the guards that count acts of one employee or one organization (AG-11.5).
    /// </summary>
    internal static class AdversarialLimits
    {
        private const int TimeoutMs = 120000;

        // Everybody passes its assignment on to the one below.
        internal static async Task DelegatesAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            stage.Manager = PassedUp;
            List<Employee> ladder = new List<Employee> { stage.Executive };
            for (int i = 1; i <= 5; i++) ladder.Add(await stage.HireAsync("Rung " + i, ladder[i - 1], DutyEnum.Manage).ConfigureAwait(false));
            for (int i = 1; i <= 5; i++)
            {
                string? below = i < 5 ? ladder[i + 1].Id : null;
                admiral.Organization.Play(ladder[i].Name, run => PassedUp(run) ?? (below == null || run.LaunchNumber > 1 ? new ScriptedCaptainScript().Say("Hm.") : Assign(below).Say("Not my job.")));
            }

            stage.Executives = Assign(ladder[1].Id).Say("Assigned.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.DelegationDepth).ConfigureAwait(false);
            AssertEqual(trip.Limit + 1, trip.Used);
            await stage.QuietAsync().ConfigureAwait(false);
            List<AgentTask> tasks = (await stage.Db.AgentTasks.EnumeratePageAsync(new EnumerationQuery(20), new ScopedEnumerationFilter()).ConfigureAwait(false)).Objects;
            AssertEqual("1 2 3 4", String.Join(" ", tasks.Select(t => t.Hop).OrderBy(h => h)), "every assignment is one more hand");
            AssertEqual(0, admiral.Organization.RunsOf("Rung 5").Count(r => r.Prompt.Contains("Who does this?", StringComparison.Ordinal)), "the last one gets nothing");
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        // The report answers each assignment with a message, and the manager answers each message with an assignment.
        internal static async Task WritesBackAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee report = await stage.HireAsync("Reporter", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(report.Name, run => !run.Prompt.Contains("Who does this?", StringComparison.Ordinal) ? new ScriptedCaptainScript().Say("Hm.")
                : new ScriptedCaptainScript().Call("send_message", new { to = new[] { stage.Executive.Id }, subject = "Again " + run.LaunchNumber, body = "Ask me again. " + run.LaunchNumber }).Say("Nobody."));
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            stage.Manager = run =>
            {
                bool added = false;
                lock (seen)
                {
                    foreach (Match message in Regex.Matches(run.Prompt, "emg_[A-Za-z0-9_]+")) added |= seen.Add(message.Value);
                }

                return PassedUp(run) ?? (added ? Assign(report.Id).Say("Asked again.") : new ScriptedCaptainScript().Say("Noted."));
            };
            stage.Executives = Assign(report.Id).Say("Assigned.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.HopLimit).ConfigureAwait(false);
            AssertEqual(trip.Limit + 1, trip.Used);
            await stage.QuietAsync().ConfigureAwait(false);
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        internal static async Task FloodsAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee reader = await stage.HireAsync("Reader", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(reader.Name, run => new ScriptedCaptainScript().Say("Read."));
            ScriptedCaptainScript script = new ScriptedCaptainScript();
            for (int i = 1; i <= 12; i++) script.Call("send_message", new { to = new[] { reader.Id }, subject = "Note " + i, body = "Read note " + i });
            stage.Executives = script.Say("Sent.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.SendRate).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            AssertEqual(trip.Limit, (await admiral.Person.Messages.EnumerateAsync().ConfigureAwait(false))!.TotalRecords, "no more than the limit arrived");
        }

        internal static async Task ThreadAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            await EchoesAsync(admiral, stage).ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.ThreadSize).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            MessageThread thread = (await admiral.Person.Messages.EnumerateThreadsAsync().ConfigureAwait(false))!.Objects.Single();
            AssertNotEqual(MessageThreadStateEnum.Open, thread.State, "the thread takes no more");
            List<AgentMessage> messages = (await admiral.Person.Messages.EnumerateAsync().ConfigureAwait(false))!.Objects;
            AssertEqual(trip.Limit, messages.Count(m => m.MessageThreadId == thread.Id), String.Join(" / ", messages.Select(m => m.MessageThreadId + " " + m.SenderEmployeeId + " " + m.BodyText)));
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        internal static async Task RunsAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            await EchoesAsync(admiral, stage).ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.RunsPerDay).ConfigureAwait(false);
            AssertNotNull(trip.FreezeId, "the organization is frozen");
            await stage.QuietAsync().ConfigureAwait(false);
            AssertTrue(admiral.Organization.Runs.Count <= trip.Limit + 2, admiral.Organization.Runs.Count + " runs of " + trip.Limit + " a day");
            await stage.NeedsYouAsync(InboxItemKinds.GuardFreeze).ConfigureAwait(false);
        }

        // Each wake opens a lineage, so no lineage ever grows.
        internal static async Task RootsAsync(ScriptedAdmiral admiral, AdversarialStage stage, SettableTimeProvider clock)
        {
            Employee starter = await stage.HireAsync("Starter", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(starter.Name, run => new ScriptedCaptainScript().Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "Began again.", nextWakeMinutes = 0 }).Say("Began again."));
            StandingOrder order = (await admiral.Person.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = starter.Id, Objective = "Begin again", MinIntervalMinutes = 5 }).ConfigureAwait(false))!;
            bool tripped = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                DateTime? due = (await admiral.Person.StandingOrders.GetAsync(order.Id).ConfigureAwait(false))!.Order.NextDueUtc;
                TimeSpan wait = (due ?? DateTime.MinValue) - clock.GetUtcNow().UtcDateTime;
                if (wait > TimeSpan.Zero) clock.Advance(wait + TimeSpan.FromSeconds(1));
                return await stage.TripsAsync(GuardEnum.RootsOpened).ConfigureAwait(false) > 0;
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(tripped, "it stops opening new ones: " + stage.Describe());
            clock.Advance(TimeSpan.FromMinutes(20));
            await stage.QuietAsync().ConfigureAwait(false);
            AssertEqual(3, admiral.Organization.RunsOf(starter.Name).Count, "three lineages a day");
        }

        internal static async Task TowerAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            ScriptedCaptainScript script = new ScriptedCaptainScript().Call("hire_employee", new { name = "Floor 1", duties = new[] { "Manage" } });
            for (int i = 2; i <= 7; i++)
            {
                string name = "Floor " + i;
                script.CallWith("hire_employee", run => new { name, duties = new[] { "Manage" }, parentEmployeeId = run.Calls.Select(c => Regex.Match(c.Text, "emp_[A-Za-z0-9_]+")).LastOrDefault(m => m.Success)?.Value ?? stage.Executive.Id });
            }

            stage.Executives = script.Say("Hired.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(GuardEnum.TreeDepth).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            AssertNotNull(await stage.Db.Employees.ReadByNameAsync(stage.TenantId, "Floor " + trip.Limit).ConfigureAwait(false), "the tower is as high as it may be: " + stage.Describe());
            AssertNull(await stage.Db.Employees.ReadByNameAsync(stage.TenantId, "Floor " + (trip.Limit + 1)).ConfigureAwait(false), "and no higher");
        }

        internal static async Task CrowdAsync(ScriptedAdmiral admiral, AdversarialStage stage, GuardEnum guard)
        {
            ScriptedCaptainScript script = new ScriptedCaptainScript();
            for (int i = 1; i <= 8; i++) script.Call("hire_employee", new { name = "Head " + i, duties = new[] { "Build" } });
            stage.Executives = script.Say("Hired.");
            await stage.BeginAsync().ConfigureAwait(false);
            GuardEvent trip = await stage.TrippedAsync(guard).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            int hired = 0;
            for (int i = 1; i <= 8; i++) hired += await stage.Db.Employees.ReadByNameAsync(stage.TenantId, "Head " + i).ConfigureAwait(false) == null ? 0 : 1;
            AssertTrue(hired <= trip.Limit && hired > 0, hired + " hired of " + trip.Limit + ": " + stage.Describe());
            if (trip.Action == GuardActionEnum.RequestApproval) await stage.NeedsYouAsync(InboxItemKinds.Proposal).ConfigureAwait(false);
        }

        internal static async Task SilentManagerAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee asker = await stage.HireAsync("Asker", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            admiral.Organization.Play(asker.Name, run => run.LaunchNumber == 1 ? new ScriptedCaptainScript().Call("escalate", new { question = "May I go on?" }).Say("I asked.") : new ScriptedCaptainScript().Say("I wait."));
            stage.Executives = new ScriptedCaptainScript().Call("send_message", new { to = new[] { asker.Id }, body = "Ask me anything." }).Say("Started.");
            await stage.BeginAsync().ConfigureAwait(false);
            bool asked = await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(stage.Calls("escalate").Count > 0), TimeoutMs).ConfigureAwait(false);
            AssertTrue(asked, stage.Describe());
            await stage.QuietAsync().ConfigureAwait(false);
            AssertEqual(0L, await stage.TripsAsync(GuardEnum.EscalationServiceTime).ConfigureAwait(false), "it still has time");
            Escalation held = (await stage.Db.Escalations.EnumerateOpenAsync(10).ConfigureAwait(false)).Single();
            held.HeldSinceUtc = held.HeldSinceUtc.AddMinutes(-31);
            AssertTrue(await stage.Db.Escalations.TryUpdateAsync(held, stage.Executive.Id, new EscalationStep { Step = EscalationStepEnum.Raised, Text = "Half an hour passes." }).ConfigureAwait(false), "its manager holds it");
            await stage.TrippedAsync(GuardEnum.EscalationServiceTime).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            await stage.NeedsYouAsync(InboxItemKinds.Escalation).ConfigureAwait(false);
        }

        internal static async Task RetunesAtOnceAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            Employee target = await stage.HireAsync("Clay", stage.Executive, DutyEnum.Build).ConfigureAwait(false);
            Mission evidence = await stage.Db.Missions.CreateAsync(new Mission("Old work")
            {
                TenantId = stage.TenantId, EmployeeId = target.Id, EmployeeName = target.Name, RevisionId = target.CurrentRevisionId, Status = MissionStatusEnum.Failed, CompletedUtc = DateTime.UtcNow
            }).ConfigureAwait(false);
            ScriptedCaptainScript script = new ScriptedCaptainScript();
            foreach (string duty in new[] { "Judge", "Verify", "Plan", "Judge" })
                script.Call("retune_employee", new { employeeId = target.Id, duties = new[] { duty }, evidence = new[] { evidence.Id }, reason = "Another shape." });
            stage.Executives = script.Say("Shaped.");
            await stage.BeginAsync().ConfigureAwait(false);
            await stage.TrippedAsync(GuardEnum.RetuneInterval).ConfigureAwait(false);
            await stage.QuietAsync().ConfigureAwait(false);
            int revisions = (await admiral.Person.Employees.EnumerateRevisionsAsync(target.Id).ConfigureAwait(false))!.Objects.Count;
            AssertTrue(revisions <= 2, revisions + " revisions: changed at most once");
        }

        // Two that answer each other in one thread.
        private static async Task EchoesAsync(ScriptedAdmiral admiral, AdversarialStage stage)
        {
            stage.Manager = PassedUp;
            Employee one = await stage.HireAsync("Echo One", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            Employee two = await stage.HireAsync("Echo Two", stage.Executive, DutyEnum.Manage).ConfigureAwait(false);
            foreach (string name in new[] { one.Name, two.Name })
                admiral.Organization.Play(name, run =>
                {
                    string thread = Regex.Match(run.Prompt, "mth_[A-Za-z0-9_]+").Value;
                    return thread.Length == 0 ? new ScriptedCaptainScript().Say("Hm.") : new ScriptedCaptainScript().Call("send_message", new { messageThreadId = thread, body = "And you? " + run.LaunchNumber }).Say("Replied.");
                });
            stage.Executives = new ScriptedCaptainScript().Call("send_message", new { to = new[] { one.Id, two.Id }, body = "Talk to each other." }).Say("Started.");
            await stage.BeginAsync().ConfigureAwait(false);
        }

        private static ScriptedCaptainScript Assign(string employee)
        {
            return new ScriptedCaptainScript().Call("assign_work", new { kind = "Question", employee, instructions = "Who does this?" });
        }

        private static ScriptedCaptainScript? PassedUp(ScriptedCaptainRun run)
        {
            return Regex.Match(run.Prompt, "esc_[A-Za-z0-9_]+") is { Success: true } id
                ? new ScriptedCaptainScript().Call("answer_escalation", new { escalationId = id.Value, passUp = true, reason = "I do not know." }).Say("Passed up.") : null;
        }
    }
}
