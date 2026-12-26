namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;
    using Armada.Server.Mcp.Tools;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Needs You kinds and tiers (AG-7.9): every kind has a row, the kinds of this phase say who asks, what they recommend and what
    /// waits, items of one lineage form a group, notices go together, and an answer writes an attention event.
    /// </summary>
    public sealed class InboxKindsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.InboxKinds";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Needs You kinds (AG-7.9)", new List<TestCaseDescriptor>
            {
                Case("every_kind_has_a_row", "Every kind has a row with a tier, an id prefix and options whose tools are authorized", TestTags.Positive, RowsAsync),
                Case("escalation_item", "An escalation that reached a person says who asks, what they recommend and what waits, and is answered in place", TestTags.Positive, EscalationAsync),
                Case("dispute_item", "A dispute shows both positions and is decided in place", TestTags.Positive, DisputeAsync),
                Case("guard_freeze_item", "The freeze of a guard waits for someone who may release it; a lineage that ran too long is a renewal", TestTags.Positive, FreezeAsync),
                Case("groups", "Items of one kind from one lineage share a group", TestTags.Positive, GroupsAsync),
                Case("notices_dismissed_together", "Notices go together and nothing that needs an answer goes with them", TestTags.Positive, DismissAsync),
                Case("failed_task_dismissed_for_good", "A failed background task is dismissed by its id, for one person, for good, and only that failure", TestTags.Positive, DismissTaskAsync),
                Case("failures_dismissed_by_id", "A failed merge, landing, mission and deployment are dismissed by id, for one person, and nothing changes on them", TestTags.Positive, DismissFailuresAsync),
                Case("dismissal_covers_the_failure_seen", "A dismissed failure comes back when it fails again after a retry, and not after an unrelated update", TestTags.Positive, FailsAgainAsync),
                Case("merge_of_complete_mission_hidden", "A failed merge entry whose mission is Complete leaves the list and the count for everyone; others stay", TestTags.Positive, SettledMergeAsync),
                Case("turn_waiting_item", "A member's message that no captain may answer reaches the tenant's admins after 5 minutes, and nobody else", TestTags.Positive, TurnWaitingAsync),
                Case("other_problems_kept", "No other problem and no item of somebody else can be dismissed", TestTags.Negative, KeptAsync)
            });
        }

        private static Task RowsAsync(EscalationRig rig)
        {
            List<string> names = typeof(InboxItemKinds).GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).ToList();
            AssertTrue(names.Count >= 17, "the kinds were read");
            foreach (string name in names)
            {
                InboxKind? row = InboxKindCatalog.Find(name);
                AssertNotNull(row, "a row for " + name);
                AssertTrue(row!.IdPrefix.Length > 2, name + " has an id prefix");
                AssertEqual(row.Options.Count > 0, row.AnsweredIn.Count > 0, name + " says where it is answered");
                if (row.Tier == InboxTierEnum.Decision) AssertEqual(InboxDeliveryEnum.Push, row.Delivery, name + " is work or a request that waits");
                // The terminal clients show every option; one whose words are missing would stand there by its name.
                foreach (InboxAnswerWords words in InboxAnswerWords.For(new InboxItem { Kind = name, Options = row.Options.Select(o => o.Name).ToList() }))
                    AssertFalse(words.Question != null && words.Question.StartsWith(words.Label + ":", StringComparison.Ordinal), name + "." + words.Option + " has words");
                foreach (InboxOption option in row.Options) AssertTrue(McpToolAuthorizationRegistry.TryGet(option.Tool, out _), name + "." + option.Name);
            }

            AssertEqual(names.Count, InboxKindCatalog.All.Count, "no row without a kind");
            return Task.CompletedTask;
        }

        private static InboxAnswers Answers(EscalationRig rig)
        {
            AskActionService actions = new AskActionService(rig.Db, new ConversationService(rig.Db, rig.Settings, rig.Logging), rig.Settings, rig.Logging);
            McpEscalationTools.Register(Armada.Server.Mcp.McpToolRegistrar.MapToolExceptions((name, description, schema, handler) => actions.WrapTool(name, handler)), rig.Escalations, rig.Disputes);
            FreezeService freezes = new FreezeService(rig.Db, rig.Logging, new LineageContext(rig.Db, rig.Settings, rig.Logging));
            McpFreezeTools.Register((name, description, schema, handler) => actions.WrapTool(name, handler), freezes);
            actions.WrapTool("ignore_model_alert", _ => Task.FromResult<object>(new { Ignored = true }));
            return new InboxAnswers(rig.Db, actions, rig.Logging);
        }

        private static async Task<List<InboxItem>> ItemsAsync(EscalationRig rig, AuthContext caller)
        {
            return (await new InboxService(rig.Db, rig.Logging, rig.Settings).EnumerateAsync(caller, new EnumerationQuery { MaxResults = 100 })).Objects;
        }

        private static async Task EscalationAsync(EscalationRig rig)
        {
            Escalation held = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), new EscalateRequest { Question = "Held by a manager?" });
            AssertNotNull(held.HolderEmployeeId);
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Vp), new EscalateRequest
            {
                Question = "May we spend more?", Recommendation = 1, Options = new List<EscalationOption> { new EscalationOption { Label = "Yes, double it" }, new EscalationOption { Label = "No" } }
            });
            InboxItem item = (await ItemsAsync(rig, rig.Fx.Admin)).Single(i => i.Kind == InboxItemKinds.Escalation);
            AssertEqual(raised.Id, item.Id, "what a manager holds is not a person's yet");
            AssertEqual(InboxTierEnum.Decision, item.Tier);
            AssertEqual(rig.Fx.Vp.Name, item.AskedBy);
            AssertEqual("Yes, double it", item.Recommendation);
            AssertEqual("choose,answer", String.Join(",", item.Options));
            AssertTrue(item.Waits.Length > 0);
            AssertContains("May we spend more?", item.Title);
            AssertEqual(2, item.Escalation!.Options.Count);
            AssertEqual(0, (await ItemsAsync(rig, AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA))).Count);

            InboxAnswers answers = Answers(rig);
            AttentionSignals signals = AttentionSignals.Read(_ => null, null);
            AssertEqual(2, (await answers.ReadAsync(rig.Fx.Admin, raised.Id)).Value!.Options.Count);
            AssertEqual(400, (await answers.AnswerAsync(rig.Fx.Admin, raised.Id, new InboxAnswerRequest { Option = "choose" }, signals)).StatusCode, "a choice is needed");
            AssertEqual(400, (await answers.AnswerAsync(rig.Fx.Admin, raised.Id, new InboxAnswerRequest { Option = "answer" }, signals)).StatusCode, "words are needed");
            InboxAnswerResult<InboxAnswer> result = await answers.AnswerAsync(rig.Fx.Admin, raised.Id, new InboxAnswerRequest { Option = "choose", Choice = "1", Reason = "Until May" }, signals);
            AssertNotNull(result.Value, result.Message ?? "");
            Escalation answered = (await rig.Db.Escalations.ReadAsync(raised.Id))!;
            AssertEqual(1, answered.AnswerOption);
            AssertEqual("Until May", answered.AnswerText);
            AttentionEvent attention = (await rig.Db.AttentionEvents.EnumerateAsync(EmployeeFixture.TenantA, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1))).Single();
            AssertEqual(AttentionItemKindEnum.Escalation, attention.ItemKind);
            AssertEqual(AttentionActEnum.Answered, attention.Act);

            InboxAnswerResult<InboxAnswer> second = await answers.AnswerAsync(rig.Fx.Admin, raised.Id, new InboxAnswerRequest { Option = "choose", Choice = "2" }, signals);
            AssertEqual(409, second.StatusCode, "once");
            AssertEqual("Yes, double it. Until May", second.Answered!.Answer);
            AssertEqual(rig.Fx.Admin.UserId, second.Answered.AnsweredByUserId);
            AssertEqual(answered.AnsweredUtc, second.Answered.AnsweredUtc);
            AssertContains("Your answer was not saved.", second.Message!);
            AssertContains("You already answered this on ", second.Message!);
            await AssertThrowsAsync<AlreadyAnsweredException>(() => rig.Escalations.AnswerAsync(rig.Fx.Admin, raised.Id, new EscalationAnswerRequest { Option = 2 }));
        }

        private static async Task DisputeAsync(EscalationRig rig)
        {
            await rig.Disputes.OpenAsync(new DisputeOpening
            {
                FindingId = "fnd_item", TenantId = EmployeeFixture.TenantA, Subject = "No test", UserId = rig.Fx.Admin.UserId, MissionId = rig.Run.Mission.Id, Blocking = true,
                Author = new DisputePosition { EmployeeId = rig.Fx.Vp.Id, Text = "There is none." }, Addressee = new DisputePosition { EmployeeId = rig.Fx.Builder.Id, Text = "It cannot be tested." }
            });
            InboxItem item = (await ItemsAsync(rig, rig.Fx.Admin)).Single(i => i.Kind == InboxItemKinds.Dispute);
            AssertEqual("uphold,overrule,amend_plan,amend_specification", String.Join(",", item.Options));
            AssertEqual("It cannot be tested.", item.Dispute!.Addressee.Text);
            AssertContains("mission waits", item.Waits);
            InboxAnswerResult<InboxAnswer> result = await Answers(rig).AnswerAsync(rig.Fx.Admin, "fnd_item", new InboxAnswerRequest { Option = "overrule", Reason = "Covered elsewhere" }, AttentionSignals.Read(_ => null, null));
            AssertNotNull(result.Value, result.Message ?? "");
            AssertEqual(DisputeDecisionEnum.Overrule, (await rig.Db.Disputes.ReadAsync("fnd_item"))!.Decision);
            AssertEqual(0, (await ItemsAsync(rig, rig.Fx.Admin)).Count(i => i.Kind == InboxItemKinds.Dispute));
            AssertEqual("The finding is dropped", (await Answers(rig).ReadAsync(rig.Fx.Admin, "fnd_item")).Answered!.Answer);
        }

        private static async Task<Freeze> GuardAsync(EscalationRig rig, GuardEnum guard, FreezeScopeEnum scope, string scopeId)
        {
            Freeze freeze = new Freeze { TenantId = EmployeeFixture.TenantA, Scope = scope, ScopeId = scopeId, Guard = guard, PlacedBy = FreezePlacerEnum.Guard, Reason = "Guard " + guard + " tripped" };
            return await new LineageContext(rig.Db, rig.Settings, rig.Logging).Freezes.PlaceAsync(freeze);
        }

        private static async Task FreezeAsync(EscalationRig rig)
        {
            Lineage lineage = new Lineage { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Schedule, RootEmployeeId = rig.Fx.Vp.Id };
            lineage.RootLineageId = lineage.Id;
            await rig.Db.Lineages.CreateAsync(lineage);
            Freeze age = await GuardAsync(rig, GuardEnum.LineageAge, FreezeScopeEnum.Lineage, lineage.Id);
            Freeze work = await GuardAsync(rig, GuardEnum.RunsPerDay, FreezeScopeEnum.Employee, rig.Fx.Vp.Id);
            List<InboxItem> items = await ItemsAsync(rig, rig.Fx.Admin);
            InboxItem renewal = items.Single(i => i.Kind == InboxItemKinds.LineageRenewal);
            AssertEqual(age.Id, renewal.Id);
            AssertEqual(lineage.Id, renewal.LineageId);
            AssertEqual("lineage_renewal:" + lineage.Id, renewal.GroupKey);
            InboxItem frozen = items.Single(i => i.Kind == InboxItemKinds.GuardFreeze);
            AssertEqual(work.Id, frozen.Id);
            AssertEqual(rig.Fx.Vp.Name, frozen.AskedBy);
            AssertEqual("Guard RunsPerDay tripped", frozen.Detail);
            AuthContext member = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            AssertEqual(0, (await ItemsAsync(rig, member)).Count);
            Employee vp = (await rig.Db.Employees.ReadAsync(rig.Fx.Vp.Id))!;
            vp.HasOffice = true;
            await rig.Db.Employees.UpdateAsync(vp, null, null);
            await rig.Db.OfficeMembers.SetAsync(new OfficeMember { TenantId = EmployeeFixture.TenantA, EmployeeId = rig.Fx.Vp.Id, UserId = member.UserId!, CanApprove = true });
            AssertEqual(2, (await ItemsAsync(rig, member)).Count, "an approver of the office");
            InboxAnswerResult<InboxAnswer> result = await Answers(rig).AnswerAsync(rig.Fx.Admin, work.Id, new InboxAnswerRequest { Option = "release", Reason = "Checked" }, AttentionSignals.Read(_ => null, null));
            AssertNotNull(result.Value, result.Message ?? "");
            AssertEqual(FreezeStateEnum.Released, (await rig.Db.Freezes.ReadAsync(work.Id))!.State);
            AttentionEvent attention = (await rig.Db.AttentionEvents.EnumerateAsync(EmployeeFixture.TenantA, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1))).Single();
            AssertEqual(AttentionActEnum.Released, attention.Act);
            // Answered once more, from another device: it says who released it, not only that it no longer waits.
            InboxAnswerResult<InboxAnswer> again = await Answers(rig).AnswerAsync(rig.Fx.Admin, work.Id, new InboxAnswerRequest { Option = "release", Reason = "Again" }, AttentionSignals.Read(_ => null, null));
            AssertEqual(409, again.StatusCode, again.Message ?? "");
            AssertNotNull(again.Answered, "who answered: " + again.Message);
            AssertEqual("Released", again.Answered!.Answer);
            AssertContains("You already answered this", again.Message ?? "", "the person's own answer from another device");
            AssertEqual(AnswererKindEnum.Person, again.Answered.AnsweredByKind);

            // Released with no person recorded (the server, or a credential that names no person): it says so, not only that
            // it no longer waits.
            AssertTrue(await rig.Db.Freezes.ReleaseAsync(age.Id, null, null, null, DateTime.UtcNow));
            InboxAnswerResult<InboxAnswer> unnamed = await Answers(rig).AnswerAsync(rig.Fx.Admin, age.Id, new InboxAnswerRequest { Option = "release", Reason = "Late" }, AttentionSignals.Read(_ => null, null));
            AssertEqual(409, unnamed.StatusCode, unnamed.Message ?? "");
            AssertNotNull(unnamed.Answered, "what released it: " + unnamed.Message);
            AssertEqual(AnswererKindEnum.Server, unnamed.Answered!.AnsweredByKind);
            AssertEqual("Released", unnamed.Answered.Answer);
            AssertNull(unnamed.Answered.AnsweredByUserId);
            AssertContains("Armada, with no person recorded, already answered this", unnamed.Message ?? "");
        }

        private static async Task GroupsAsync(EscalationRig rig)
        {
            foreach (string title in new[] { "one", "two" })
                await rig.Db.Missions.CreateAsync(new Mission(title) { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, Status = MissionStatusEnum.Failed, EmployeeId = rig.Fx.Builder.Id, LineageId = "lin_group" });
            List<InboxItem> items = (await ItemsAsync(rig, rig.Fx.Admin)).Where(i => i.Kind == InboxItemKinds.Failed).ToList();
            AssertEqual(2, items.Count);
            AssertEqual("failed:lin_group", items.Select(i => i.GroupKey).Distinct().Single());
            AssertTrue(items.All(i => i.GroupAnswer && i.AskedBy == rig.Fx.Builder.Name));
        }

        private static async Task DismissAsync(EscalationRig rig)
        {
            ModelAlert alert = await rig.Db.ModelAlerts.CreateAsync(new ModelAlert { TenantId = EmployeeFixture.TenantA, Model = "m", ProfileId = "p" }, "alert-key");
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Vp), new EscalateRequest { Question = "Stay?" });
            InboxAnswers answers = Answers(rig);
            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            AttentionSignals signals = AttentionSignals.Read(_ => null, null);
            AssertEqual(403, (await answers.DismissAsync(rig.Fx.RunOf(rig.Fx.Vp), inbox, new InboxDismissRequest(), signals)).StatusCode, "no run");
            InboxDismissResult named = (await answers.DismissAsync(rig.Fx.Admin, inbox, new InboxDismissRequest { Ids = new List<string> { raised.Id, "esc_none" } }, signals)).Value!;
            AssertEqual(0, named.Dismissed.Count);
            AssertEqual(2, named.Kept.Count, "a decision is not dismissed");
            AssertEqual(1L, await inbox.CountAsync(rig.Fx.Admin, new[] { InboxItemKinds.ModelAlert }), "the notice stays until it is named or all go");
            InboxDismissResult all = (await answers.DismissAsync(rig.Fx.Admin, inbox, new InboxDismissRequest(), signals)).Value!;
            AssertEqual(alert.Id, all.Dismissed.Single());
            AssertEqual(0, all.Kept.Count, "only notices were taken");
            AssertEqual(EscalationStateEnum.Open, (await rig.Db.Escalations.ReadAsync(raised.Id))!.State);
        }

        private static async Task DismissTaskAsync(EscalationRig rig)
        {
            string[] kind = new[] { InboxItemKinds.BackgroundJobFailed };
            AuthContext owner = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            InboxAnswers answers = Answers(rig);
            AttentionSignals signals = AttentionSignals.Read(_ => null, null);
            Job failed = await FailAsync(rig, owner);
            AssertEqual(0, (await answers.DismissAsync(owner, inbox, new InboxDismissRequest(), signals)).Value!.Dismissed.Count, "no ids means notices only");
            AssertEqual(failed.Id, (await ItemsAsync(rig, owner)).Single().Id);

            AssertNotNull((await answers.SnoozeAsync(owner, failed.Id, 60)).Value);
            AssertEqual(failed.Id, (await AsideAsync(inbox, owner)).Single().Id, "a snoozed one is put aside");
            AssertNotNull((await answers.SnoozeAsync(owner, failed.Id, 0)).Value);

            InboxDismissResult result = (await answers.DismissAsync(owner, inbox, new InboxDismissRequest { Ids = new List<string> { failed.Id } }, signals)).Value!;
            AssertEqual(failed.Id, result.Dismissed.Single());
            AssertEqual(0, result.Kept.Count);
            AssertEqual(0, (await ItemsAsync(rig, owner)).Count, "it left the list");
            AssertEqual(0L, await inbox.CountAsync(owner, kind), "and the count");
            AssertEqual(0L, (await inbox.ReadBacklogAsync(owner)).Items, "and the backlog");
            AssertEqual(0, (await AsideAsync(inbox, owner)).Count, "and it is not put aside");
            AssertEqual(failed.Id, (await ItemsAsync(rig, rig.Fx.Admin)).Single(i => i.Kind == kind[0]).Id, "somebody else still sees it");
            AssertEqual(JobStatusEnum.Failed, (await rig.Db.Jobs.ReadAsync(failed.Id))!.Status, "the task did not change");

            DateTime later = DateTime.UtcNow.AddYears(5);
            await rig.Db.InboxSnoozes.DeletePastAsync(later);
            AssertEqual(failed.Id, (await rig.Db.InboxSnoozes.ReadActiveIdsAsync(owner.UserId!, kind[0], later)).Single(), "it does not come back after years");

            Job again = await FailAsync(rig, owner);
            AssertEqual(again.Id, (await ItemsAsync(rig, owner)).Single().Id, "a later failure of the same task shows");
        }

        private static async Task TurnWaitingAsync(EscalationRig rig)
        {
            AuthContext member = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            AuthContext admin = AuthorityFixture.AsPerson(rig.Fx.Employees.AdminA);
            AuthContext otherTenant = AuthorityFixture.AsPerson(rig.Fx.Employees.AdminB);
            string[] kind = new[] { InboxItemKinds.TurnWaiting };
            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            Turn Waiting(AuthContext writer, int minutes, MissionAssignmentBlockerReasonEnum reason) => new Turn
            {
                TenantId = writer.TenantId!, UserId = writer.UserId!, EmployeeId = rig.Fx.Vp.Id, State = TurnStateEnum.Queued, WaitReason = reason,
                WaitDetail = "Nobody can answer.", CreatedUtc = DateTime.UtcNow.AddMinutes(-minutes)
            };
            Turn waits = await rig.Db.Turns.CreateAsync(Waiting(member, 10, MissionAssignmentBlockerReasonEnum.NoEligibleCaptain));
            await rig.Db.Turns.CreateAsync(Waiting(member, 1, MissionAssignmentBlockerReasonEnum.NoEligibleCaptain));
            await rig.Db.Turns.CreateAsync(Waiting(member, 10, MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit));
            await rig.Db.Turns.CreateAsync(Waiting(admin, 10, MissionAssignmentBlockerReasonEnum.NoEligibleCaptain));

            InboxItem item = (await inbox.EnumerateAsync(admin, new EnumerationQuery { MaxResults = 100 }, kind)).Objects.Single();
            AssertEqual(waits.Id, item.EntityId, "only the message that waited 5 minutes for a captain nobody may give it, and not the admin's own");
            AssertEqual(InboxTierEnum.Problem, InboxKindCatalog.Find(kind[0])!.Tier, "it needs a fix, not an answer");
            AssertEqual("/captains", item.Href, "it opens where the fix is");
            AssertEqual(rig.Fx.Vp.Name, item.EmployeeName, "it names the executive");
            AssertContains(rig.Fx.Vp.Name, item.Title, "who waits for whom");
            AssertContains("No captain may answer this person", item.Detail, "and why");
            AssertEqual(1L, await inbox.CountAsync(admin, kind), "counted");
            AssertEqual(0, (await inbox.EnumerateAsync(member, new EnumerationQuery { MaxResults = 100 }, kind)).Objects.Count, "the member reads it in the conversation instead");
            AssertEqual(0, (await inbox.EnumerateAsync(otherTenant, new EnumerationQuery { MaxResults = 100 }, kind)).Objects.Count, "an admin of another tenant sees nothing");

            InboxAnswers answers = Answers(rig);
            AssertNotNull((await answers.SnoozeAsync(admin, waits.Id, 60)).Value, "it can be put aside");
            AssertEqual(0L, await inbox.CountAsync(admin, kind), "and leaves the list");
            AssertNull((await answers.SnoozeAsync(member, waits.Id, 60)).Value, "the member cannot reach it");

            AssertNotNull((await answers.SnoozeAsync(admin, waits.Id, 0)).Value, "shown again");
            AssertEqual(1L, await inbox.CountAsync(admin, kind), "back on the list");
            AssertTrue(await rig.Db.Turns.TryTransitionAsync(waits.Id, TurnStateEnum.Queued, TurnStateEnum.Cancelled, "the member withdrew it"), "the message stops waiting");
            AssertEqual(0L, await inbox.CountAsync(admin, kind), "once it no longer waits it is gone");
        }

        private static async Task KeptAsync(EscalationRig rig)
        {
            AssertEqual(String.Join(",", new[] { InboxItemKinds.BackgroundJobFailed, InboxItemKinds.DeploymentFailed, InboxItemKinds.Failed, InboxItemKinds.LandingFailed, InboxItemKinds.MergeFailed }),
                String.Join(",", InboxKindCatalog.All.Where(k => k.Dismissible && k.Tier != InboxTierEnum.Notice).Select(k => k.Name).OrderBy(n => n, StringComparer.Ordinal)), "the failures, and no other kind that is no notice");
            AssertTrue(InboxKindCatalog.All.Where(k => k.Tier == InboxTierEnum.Notice).All(k => k.Dismissible), "every notice");
            AssertTrue(InboxKindCatalog.All.Where(k => k.Tier == InboxTierEnum.Decision).All(k => !k.Dismissible), "no decision");
            foreach (string condition in new[] { InboxItemKinds.StalledCaptain, InboxItemKinds.SelectionBlocked, InboxItemKinds.TurnWaiting, InboxItemKinds.CardChanged, InboxItemKinds.PropagationLeft })
                AssertFalse(InboxKindCatalog.Find(condition)!.Dismissible, condition + " is a live condition, snoozed only");
            foreach (string decision in new[] { InboxItemKinds.Review, InboxItemKinds.Proposal, InboxItemKinds.CliPermission, InboxItemKinds.Escalation, InboxItemKinds.Dispute, InboxItemKinds.GuardFreeze, InboxItemKinds.ReleaseApproval, InboxItemKinds.DeploymentApproval })
                AssertFalse(InboxKindCatalog.Find(decision)!.Dismissible, decision + " is a decision");
            AuthContext owner = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            AuthContext other = AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA);
            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            Mission mission = await rig.Db.Missions.CreateAsync(new Mission("Look at it") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MissionStatusEnum.Review });
            Job failed = await FailAsync(rig, owner);
            Job running = await new JobService(rig.Db, rig.Logging).EnqueueAsync("still going", JobKindEnum.Sync, owner.TenantId, owner.UserId);
            AttentionSignals signals = AttentionSignals.Read(_ => null, null);
            InboxDismissResult own = (await Answers(rig).DismissAsync(owner, inbox, new InboxDismissRequest { Ids = new List<string> { mission.Id, running.Id } }, signals)).Value!;
            AssertEqual(0, own.Dismissed.Count);
            AssertEqual(2, own.Kept.Count, "a review and a task that did not fail");
            foreach (AuthContext stranger in new[] { other, AuthorityFixture.AsPerson(rig.Fx.Employees.AdminB) })
            {
                InboxDismissResult refused = (await Answers(rig).DismissAsync(stranger, inbox, new InboxDismissRequest { Ids = new List<string> { failed.Id } }, signals)).Value!;
                AssertEqual(failed.Id, refused.Kept.Single(), "not theirs to see");
                AssertEqual(0, (await rig.Db.InboxSnoozes.ReadActiveIdsAsync(stranger.UserId!, InboxItemKinds.BackgroundJobFailed, DateTime.UtcNow)).Count, "nothing was stored");
            }

            AssertEqual(2, (await ItemsAsync(rig, owner)).Count, "both still wait");

            // A merge entry that is not failed (a merge that waits for its remote, or one that is queued) is a live condition.
            MergeEntry queued = await rig.Db.MergeEntries.CreateAsync(new MergeEntry("feature/wait") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MergeStatusEnum.Queued });
            InboxDismissResult live = (await Answers(rig).DismissAsync(owner, inbox, new InboxDismissRequest { Ids = new List<string> { queued.Id, "rel_held" } }, signals)).Value!;
            AssertEqual(0, live.Dismissed.Count, "a merge that is not failed and a release are not dismissed");
            AssertEqual(0, (await rig.Db.InboxSnoozes.ReadActiveIdsAsync(owner.UserId!, InboxItemKinds.MergeFailed, DateTime.UtcNow)).Count, "nothing was stored for them");
        }

        private static async Task DismissFailuresAsync(EscalationRig rig)
        {
            AuthContext owner = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            InboxAnswers answers = Answers(rig);
            AttentionSignals signals = AttentionSignals.Read(_ => null, null);
            string[] kinds = new[] { InboxItemKinds.MergeFailed, InboxItemKinds.LandingFailed, InboxItemKinds.Failed, InboxItemKinds.DeploymentFailed };
            Mission landing = await rig.Db.Missions.CreateAsync(new Mission("Land it") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MissionStatusEnum.LandingFailed });
            Mission broken = await rig.Db.Missions.CreateAsync(new Mission("Broken") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MissionStatusEnum.Failed });
            MergeEntry merge = await FailedMergeAsync(rig, owner, landing.Id);
            Deployment deployment = await FailedDeploymentAsync(rig, owner);
            List<string> ids = new List<string> { merge.Id, landing.Id, broken.Id, deployment.Id };
            AssertEqual(4L, await inbox.CountAsync(owner, kinds), "all four wait");

            AssertEqual(403, (await answers.DismissAsync(rig.Fx.RunOf(rig.Fx.Vp), inbox, new InboxDismissRequest { Ids = ids }, signals)).StatusCode, "a run is refused");
            AssertEqual(0, (await answers.DismissAsync(owner, inbox, new InboxDismissRequest(), signals)).Value!.Dismissed.Count, "no ids means notices only");
            AssertEqual(4L, await inbox.CountAsync(owner, kinds), "the failures stay");
            foreach (AuthContext stranger in new[] { AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA), AuthorityFixture.AsPerson(rig.Fx.Employees.AdminB) })
            {
                InboxDismissResult refused = (await answers.DismissAsync(stranger, inbox, new InboxDismissRequest { Ids = ids }, signals)).Value!;
                AssertEqual(4, refused.Kept.Count, "not theirs to see");
                foreach (string kind in kinds)
                    AssertEqual(0, (await rig.Db.InboxSnoozes.ReadActiveIdsAsync(stranger.UserId!, kind, DateTime.UtcNow)).Count, "nothing was stored for " + kind);
            }

            DateTime mergeUpdated = (await rig.Db.MergeEntries.ReadAsync(merge.Id))!.LastUpdateUtc;
            DateTime missionUpdated = (await rig.Db.Missions.ReadAsync(broken.Id))!.LastUpdateUtc;
            InboxDismissResult result = (await answers.DismissAsync(owner, inbox, new InboxDismissRequest { Ids = ids }, signals)).Value!;
            AssertEqual(String.Join(",", ids), String.Join(",", result.Dismissed), "each kind is dismissed");
            AssertEqual(0, result.Kept.Count);
            AssertEqual(0L, await inbox.CountAsync(owner, kinds), "they left the list and the count");
            AssertEqual(0, (await ItemsAsync(rig, owner)).Count(i => ids.Contains(i.EntityId!)), "and the page");
            AssertEqual(0, (await AsideAsync(inbox, owner)).Count, "and they are not put aside");
            AssertEqual(4L, await inbox.CountAsync(rig.Fx.Admin, kinds), "somebody else still sees them");

            MergeEntry mergeAfter = (await rig.Db.MergeEntries.ReadAsync(merge.Id))!;
            AssertEqual(MergeStatusEnum.Failed, mergeAfter.Status, "the merge entry did not change");
            AssertEqual(mergeUpdated, mergeAfter.LastUpdateUtc, "nor was it written");
            AssertEqual(MissionStatusEnum.LandingFailed, (await rig.Db.Missions.ReadAsync(landing.Id))!.Status, "the landing did not change");
            Mission missionAfter = (await rig.Db.Missions.ReadAsync(broken.Id))!;
            AssertEqual(MissionStatusEnum.Failed, missionAfter.Status, "the mission did not change");
            AssertEqual(missionUpdated, missionAfter.LastUpdateUtc, "nor was it written");
            AssertEqual(DeploymentStatusEnum.Failed, (await rig.Db.Deployments.ReadAsync(deployment.Id))!.Status, "the deployment did not change");
        }

        private static async Task FailsAgainAsync(EscalationRig rig)
        {
            AuthContext owner = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            InboxAnswers answers = Answers(rig);
            AttentionSignals signals = AttentionSignals.Read(_ => null, null);
            Mission broken = await rig.Db.Missions.CreateAsync(new Mission("Broken") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MissionStatusEnum.Failed });
            Mission landing = await rig.Db.Missions.CreateAsync(new Mission("Land it") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MissionStatusEnum.LandingFailed });
            MergeEntry merge = await FailedMergeAsync(rig, owner, null);
            Deployment deployment = await FailedDeploymentAsync(rig, owner);
            string[] kinds = new[] { InboxItemKinds.MergeFailed, InboxItemKinds.LandingFailed, InboxItemKinds.Failed, InboxItemKinds.DeploymentFailed };
            InboxDismissResult result = (await answers.DismissAsync(owner, inbox, new InboxDismissRequest { Ids = new List<string> { broken.Id, landing.Id, merge.Id, deployment.Id } }, signals)).Value!;
            AssertEqual(4, result.Dismissed.Count);
            AssertEqual(0L, await inbox.CountAsync(owner, kinds));

            // Unrelated updates of the rows: the same failure, still dismissed.
            Mission renamed = (await rig.Db.Missions.ReadAsync(broken.Id))!;
            renamed.Title = "Broken, renamed";
            renamed.LastUpdateUtc = DateTime.UtcNow.AddSeconds(5);
            await rig.Db.Missions.UpdateAsync(renamed);
            MergeEntry touched = (await rig.Db.MergeEntries.ReadAsync(merge.Id))!;
            touched.Priority = 7;
            touched.LastUpdateUtc = DateTime.UtcNow.AddSeconds(5);
            await rig.Db.MergeEntries.UpdateAsync(touched);
            Deployment noted = (await rig.Db.Deployments.ReadAsync(deployment.Id))!;
            noted.Title = "Release 2.3, noted";
            noted.LastUpdateUtc = DateTime.UtcNow.AddSeconds(5);
            await rig.Db.Deployments.UpdateAsync(noted);
            AssertEqual(0L, await inbox.CountAsync(owner, kinds), "an unrelated update brings nothing back");

            // Retried, and failed again: each comes back.
            MissionTransitions transitions = new MissionTransitions(rig.Db, rig.Logging);
            Mission retried = (await rig.Db.Missions.ReadAsync(broken.Id))!;
            AssertTrue(await transitions.TryTransitionAsync(retried, new[] { MissionStatusEnum.Failed }, MissionStatusEnum.Pending, null), "restarted");
            AssertEqual(0, (await rig.Db.InboxSnoozes.ReadDismissalsAsync(owner.UserId!, InboxItemKinds.Failed)).Count, "leaving its failure clears the dismissal");
            AssertTrue(await transitions.TryTransitionAsync(retried, new[] { MissionStatusEnum.Pending }, MissionStatusEnum.Failed, null), "failed again");
            AssertEqual(broken.Id, (await inbox.EnumerateAsync(owner, new EnumerationQuery { MaxResults = 100 }, new[] { InboxItemKinds.Failed })).Objects.Single().EntityId, "a mission that failed again shows");

            Mission relanded = (await rig.Db.Missions.ReadAsync(landing.Id))!;
            AssertTrue(await transitions.TryTransitionAsync(relanded, new[] { MissionStatusEnum.LandingFailed }, MissionStatusEnum.Pending, null), "landing retried");
            AssertTrue(await transitions.TryTransitionAsync(relanded, new[] { MissionStatusEnum.Pending }, MissionStatusEnum.Failed, null), "and failed");
            AssertEqual(2L, await inbox.CountAsync(owner, new[] { InboxItemKinds.Failed }), "the retried landing shows as the failure it is now");
            AssertEqual(0L, await inbox.CountAsync(owner, new[] { InboxItemKinds.LandingFailed }));

            MergeEntry again = (await rig.Db.MergeEntries.ReadAsync(merge.Id))!;
            again.Status = MergeStatusEnum.Queued;
            again.CompletedUtc = null;
            await rig.Db.MergeEntries.UpdateAsync(again);
            again.Status = MergeStatusEnum.Failed;
            again.CompletedUtc = DateTime.UtcNow.AddSeconds(10);
            again.LastUpdateUtc = DateTime.UtcNow.AddSeconds(10);
            await rig.Db.MergeEntries.UpdateAsync(again);
            AssertEqual(merge.Id, (await inbox.EnumerateAsync(owner, new EnumerationQuery { MaxResults = 100 }, new[] { InboxItemKinds.MergeFailed })).Objects.Single().EntityId, "a merge that failed again shows");

            Deployment redeployed = (await rig.Db.Deployments.ReadAsync(deployment.Id))!;
            redeployed.Status = DeploymentStatusEnum.VerificationFailed;
            redeployed.CompletedUtc = DateTime.UtcNow.AddSeconds(10);
            await rig.Db.Deployments.UpdateAsync(redeployed);
            AssertEqual(deployment.Id, (await inbox.EnumerateAsync(owner, new EnumerationQuery { MaxResults = 100 }, new[] { InboxItemKinds.DeploymentFailed })).Objects.Single().EntityId, "a deployment that failed again shows");
            AssertEqual(4L, await inbox.CountAsync(owner, kinds), "counted again");
        }

        private static async Task SettledMergeAsync(EscalationRig rig)
        {
            AuthContext owner = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            string[] kind = new[] { InboxItemKinds.MergeFailed };
            Mission done = await rig.Db.Missions.CreateAsync(new Mission("Rescued") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MissionStatusEnum.Complete });
            Mission open = await rig.Db.Missions.CreateAsync(new Mission("Still landing") { TenantId = owner.TenantId, UserId = owner.UserId, Status = MissionStatusEnum.LandingFailed });
            MergeEntry settled = await FailedMergeAsync(rig, owner, done.Id);
            MergeEntry unsettled = await FailedMergeAsync(rig, owner, open.Id);
            MergeEntry alone = await FailedMergeAsync(rig, owner, null);
            foreach (AuthContext reader in new[] { owner, rig.Fx.Admin })
            {
                List<string> listed = (await inbox.EnumerateAsync(reader, new EnumerationQuery { MaxResults = 100 }, kind)).Objects.Select(i => i.EntityId!).OrderBy(i => i, StringComparer.Ordinal).ToList();
                AssertEqual(String.Join(",", new[] { unsettled.Id, alone.Id }.OrderBy(i => i, StringComparer.Ordinal)), String.Join(",", listed), "the entry of a Complete mission is left out, one of an incomplete mission or none stays");
                AssertEqual(2L, await inbox.CountAsync(reader, kind), "and the count is exact");
            }

            EnumerationResult<MergeEntry> history = await rig.Db.MergeEntries.EnumerateAsync(new EnumerationQuery { Status = MergeStatusEnum.Failed.ToString(), MaxResults = 100 });
            AssertTrue(history.Objects.Any(e => e.Id == settled.Id), "it stays in the merge queue history");
            AssertEqual(MergeStatusEnum.Failed, (await rig.Db.MergeEntries.ReadAsync(settled.Id))!.Status, "and is not changed");
        }

        private static async Task<MergeEntry> FailedMergeAsync(EscalationRig rig, AuthContext owner, string? missionId)
        {
            DateTime failedUtc = DateTime.UtcNow.AddMinutes(-5);
            return await rig.Db.MergeEntries.CreateAsync(new MergeEntry("feature/" + Guid.NewGuid().ToString("N").Substring(0, 8))
            {
                TenantId = owner.TenantId, UserId = owner.UserId, MissionId = missionId, Status = MergeStatusEnum.Failed, TestOutput = "landing verification timed out",
                CompletedUtc = failedUtc, LastUpdateUtc = failedUtc
            });
        }

        private static async Task<Deployment> FailedDeploymentAsync(EscalationRig rig, AuthContext owner)
        {
            DateTime failedUtc = DateTime.UtcNow.AddMinutes(-5);
            return await rig.Db.Deployments.CreateAsync(new Deployment
            {
                TenantId = owner.TenantId, UserId = owner.UserId, Title = "Release 2.3", EnvironmentName = "production", Status = DeploymentStatusEnum.Failed,
                CompletedUtc = failedUtc, LastUpdateUtc = failedUtc
            });
        }

        private static async Task<Job> FailAsync(EscalationRig rig, AuthContext owner)
        {
            JobService jobs = new JobService(rig.Db, rig.Logging);
            Job job = await jobs.EnqueueAsync("nightly sync", JobKindEnum.Sync, owner.TenantId, owner.UserId);
            AssertTrue(await jobs.TryStartAsync(job));
            AssertTrue(await jobs.TryFinishAsync(job.Id, JobStatusEnum.Failed, null, "network down"));
            return job;
        }

        private static async Task<List<InboxItem>> AsideAsync(InboxService inbox, AuthContext caller)
        {
            return (await inbox.EnumerateAsync(caller, new EnumerationQuery { Status = nameof(InboxStatusEnum.Snoozed) })).Objects;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EscalationRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EscalationRig rig = await EscalationRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
