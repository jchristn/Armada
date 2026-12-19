namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What connects standing orders to triggers, the desk, notifications, retunes, tenant limits, retention and sessions.
    /// </summary>
    public sealed class WakeWiringSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.WakeWiring";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Standing orders and what they connect to", new List<TestCaseDescriptor>
            {
                Case("trigger_wakes_order", "A trigger wakes the employee's order in its own lineage with its digest, and one that is awake is not woken again", TestTags.Positive, TriggerAsync),
                Case("trigger_tells_employee", "An employee without an order is told on its thread, within the hourly rate and not while frozen", TestTags.Negative, TellAsync),
                Case("urgent_message_wakes", "An urgent message wakes the recipient's order in the message's lineage; a normal one, a frozen recipient and a spent wake rate wake nobody", TestTags.Negative, MessageAsync),
                Case("tenant_limits", "MaxStandingOrders refuses another order but not a draft, and MaxWakesPerDay skips the wake over it", TestTags.Negative, LimitsAsync),
                Case("held_order_answered", "The wake that holds an order is its Needs You item; a stranger sees none, its own employee cannot answer, and an answer by the wake's id releases it", TestTags.Negative, HeldAsync),
                Case("order_change_is_retune", "A manager's change of a report's order obeys the person's lock and is told as a retune; a schedule change is WakeTuning", TestTags.Negative, RetuneAsync),
                Case("notification_occurrences", "Hires, retunes, trials, releases and keys write their event once, and what did not happen writes none", TestTags.Positive, OccurrencesAsync),
                Case("retention_rules", "Old reports are archived and then deleted as the settings say, and old fires and deliveries pruned", TestTags.Positive, RetentionAsync),
                Case("plan_escalation", "A plan that did not fit twice reaches the dispatching executive as an escalation that starts a turn, once", TestTags.Positive, PlanEscalationAsync),
                Case("order_session", "A standing order keeps its session apart from the thread its wakes run in", TestTags.Positive, SessionAsync)
            });
        }

        private static async Task TriggerAsync(WakeRig rig)
        {
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director, r => r.MinIntervalMinutes = 60);
            await rig.Scheduler.TickAsync();
            Trigger trigger = await TriggerOfAsync(rig, TriggerKindEnum.GitHub);
            TriggerWakeRequest request = new TriggerWakeRequest { TenantId = order.TenantId, EmployeeId = order.EmployeeId, TriggerId = trigger.Id, Digest = "Issue 7 was opened" };
            TriggerWakeResult woken = await rig.Scheduler.WakeFromTriggerAsync(request);
            AssertFalse(woken.Skipped, woken.Reason);
            Wake wake = await rig.OpenWakeAsync(order);
            AssertEqual(woken.WakeId, wake.Id);
            AssertEqual(WakeSourceEnum.GitHub, wake.Source);
            AssertEqual(trigger.Id, wake.SourceReference);
            AssertEqual(WorkTriggerKindEnum.Event, wake.TriggerKind);
            AssertEqual(LineageRootKindEnum.Trigger, (await rig.Db.Lineages.ReadAsync(wake.LineageId!))!.RootKind);
            AssertContains("Issue 7 was opened", rig.Turns.Filed.Single().Body);
            TriggerWakeResult second = await rig.Scheduler.WakeFromTriggerAsync(request);
            AssertTrue(second.Skipped, "one wake at a time");
            AssertContains("still", second.Reason ?? "");

            await rig.ReportAsync(wake, rig.Fx.Director, WakeOutcomeEnum.Quiet);
            await rig.Orders.PauseAsync(rig.Fx.Admin, order.Id, "holiday");
            TriggerWakeResult paused = await rig.Scheduler.WakeFromTriggerAsync(new TriggerWakeRequest { TenantId = order.TenantId, EmployeeId = order.EmployeeId, StandingOrderId = order.Id, TriggerId = trigger.Id, Digest = "x" });
            AssertTrue(paused.Skipped, "a paused order is not woken by name");
            AssertContains("Paused", paused.Reason ?? "");
        }

        private static async Task PlanEscalationAsync(WakeRig rig)
        {
            PlanFitService plans = new PlanFitService(rig.Db) { Inbox = new EmployeeInboxService(rig.Db, rig.Logging, rig.Clock) { Turns = rig.Turns } };
            Mission architect = new Mission("Plan", "Plan the change") { TenantId = rig.Fx.Director.TenantId, RequestedByEmployeeId = rig.Fx.Director.Id };
            PlanFitReport report = new PlanFitReport { Summary = "slice 2 is too large" };
            AssertTrue(await plans.EscalateAsync(architect, report, default), "told");
            EmployeeInboxItem item = rig.Turns.Filed.Single();
            AssertEqual(InboxItemKindEnum.Escalation, item.Kind);
            AssertEqual(rig.Fx.Director.Id, item.EmployeeId);
            AssertEqual(architect.Id, item.SubjectId);
            await plans.EscalateAsync(architect, report, default);
            AssertEqual(1, (await rig.Db.EmployeeInbox.EnumerateOpenByEmployeeAsync(rig.Fx.Director.TenantId!, rig.Fx.Director.Id, 10)).Count, "once");
            architect.RequestedByEmployeeId = null;
            AssertFalse(await plans.EscalateAsync(architect, report, default), "without an executive a person decides");
        }

        private static async Task TellAsync(WakeRig rig)
        {
            rig.Settings.Guards.WakeRate.Limit = 1;
            Trigger trigger = await TriggerOfAsync(rig, TriggerKindEnum.Webhook);
            TriggerWakeRequest request = new TriggerWakeRequest { TenantId = rig.Fx.Director.TenantId!, EmployeeId = rig.Fx.Director.Id, TriggerId = trigger.Id, Digest = "A deploy failed" };
            TriggerWakeResult told = await rig.Scheduler.WakeFromTriggerAsync(request);
            AssertFalse(told.Skipped, told.Reason);
            AssertNotNull(told.ConversationId, "the thread it was told on");
            AssertNull(told.WakeId);
            AssertContains("A deploy failed", rig.Turns.Filed.Single().Body);

            await rig.Db.Freezes.CreateAsync(new Freeze { TenantId = rig.Fx.Director.TenantId!, Scope = FreezeScopeEnum.Employee, ScopeId = rig.Fx.Director.Id, Reason = "looking into it" });
            TriggerWakeResult frozen = await rig.Scheduler.WakeFromTriggerAsync(request);
            AssertTrue(frozen.Skipped, "frozen");
            AssertContains("frozen", frozen.Reason ?? "");
            AssertEqual(1, rig.Turns.Filed.Count);
        }

        private static async Task MessageAsync(WakeRig rig)
        {
            AgentMessageService messages = new AgentMessageService(rig.Db, rig.Lineages, rig.Logging) { Turns = rig.Turns, Wakes = rig.Scheduler };
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director, r => r.MinIntervalMinutes = 60);
            await rig.Scheduler.TickAsync();
            MessageSendRequest Send(InboxUrgencyEnum urgency) => new MessageSendRequest { To = new List<string> { rig.Fx.Director.Id }, Subject = "Release", Body = "Hold the release", Urgency = urgency };
            await messages.SendAsync(rig.Fx.Admin, Send(InboxUrgencyEnum.Normal));
            AssertEqual(0, (await rig.WakesOfAsync(order)).Count, "a normal message waits for the next turn");

            AgentMessage sent = await messages.SendAsync(rig.Fx.Admin, Send(InboxUrgencyEnum.Urgent));
            Wake wake = await rig.OpenWakeAsync(order);
            AssertEqual(sent.Id, wake.SourceReference);
            AssertEqual(sent.LineageId, wake.LineageId);
            AssertContains("An urgent message woke you", rig.Turns.Filed.Single(n => n.Id == wake.InboxItemId).Body);
            await rig.ReportAsync(wake, rig.Fx.Director, WakeOutcomeEnum.Quiet);

            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            rig.Settings.Guards.WakeRate.Limit = 1;
            await messages.SendAsync(rig.Fx.Admin, Send(InboxUrgencyEnum.Urgent));
            AssertEqual(1, (await rig.WakesOfAsync(order)).Count, "the wake rate is spent, and the message stays in the inbox");
            AssertTrue(await rig.Db.GuardEvents.ExistsSinceAsync(GuardEnum.WakeRate, rig.Fx.Director.Id, rig.Now.AddHours(-1)), "a guard trip");
            AssertEqual(4, rig.Turns.Filed.Count, "three messages and one wake are filed");
        }

        private static async Task LimitsAsync(WakeRig rig)
        {
            string tenant = rig.Fx.Director.TenantId!;
            await rig.Db.Tenants.UpsertEntitlementsAsync(new TenantEntitlements(tenant) { MaxStandingOrders = 1, MaxWakesPerDay = 1 });
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.Scheduler.TickAsync();
            await AssertThrowsAsync<TenantLimitExceededException>(() => rig.CreateAsync(rig.Fx.Vp), "a second order");
            StandingOrder draft = await rig.CreateAsync(rig.Fx.Vp, r => r.State = StandingOrderStateEnum.Draft);
            await AssertThrowsAsync<TenantLimitExceededException>(() => rig.Orders.ResumeAsync(rig.Fx.Admin, draft.Id, null), "activating the draft");

            await rig.ReportAsync(await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null), rig.Fx.Director, WakeOutcomeEnum.Quiet);
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            Wake over = await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null);
            AssertEqual(WakeOutcomeEnum.Skipped, over.Outcome, "over the day's wakes");
            AssertContains("wakes in 24 hours", over.Summary ?? "");
            AssertEqual(1, rig.Turns.Filed.Count);
            rig.Clock.Advance(TimeSpan.FromHours(25));
            AssertEqual(WakeStateEnum.Running, (await rig.Orders.WakeAsync(rig.Fx.Admin, order.Id, null)).State, "the next day");
        }

        private static async Task HeldAsync(WakeRig rig)
        {
            RecordingNotificationEvents events = new RecordingNotificationEvents();
            WakeDesk desk = new WakeDesk(rig.Db, rig.Logging, rig.Clock) { Notifications = events };
            rig.Outcomes.Desk = desk;
            rig.Orders.Desk = desk;
            StandingOrder order = await rig.CreateAsync(rig.Fx.Director);
            await rig.DueAsync(order);
            Wake wake = await rig.OpenWakeAsync(order);
            await rig.ReportAsync(wake, rig.Fx.Director, WakeOutcomeEnum.Attention, "main is red");
            AssertEqual(NotificationEventCatalog.WakeAttention, events.Raised.Single().EventName);
            AssertEqual(wake.Id, events.Raised.Single().SubjectId);

            InboxService inbox = new InboxService(rig.Db, rig.Logging, rig.Settings);
            InboxItem item = (await ItemsAsync(inbox, rig.Fx.Admin)).Single(i => i.Kind == InboxItemKinds.WakeAttention);
            AssertEqual(wake.Id, item.EntityId);
            AssertContains("main is red", item.Detail ?? "");
            AssertContains(order.Id, item.Href ?? "");
            AuthContext stranger = AuthContext.Authenticated(order.TenantId, "usr_stranger", false, false, "Test");
            AssertFalse((await ItemsAsync(inbox, stranger)).Any(i => i.Kind == InboxItemKinds.WakeAttention), "not theirs to answer");

            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Orders.ResumeAsync(rig.Fx.RunOf(rig.Fx.Director), order.Id, null), "its own employee");
            StandingOrder released = await rig.Orders.ResumeAsync(rig.Fx.Admin, wake.Id, "fixed");
            AssertEqual(order.Id, released.Id, "the wake's id names the order it holds");
            AssertFalse(released.IsHeld);
            AssertEqual(rig.Now.AddMinutes(15), released.NextDueUtc, "back at the shortest interval");
            AssertFalse((await ItemsAsync(inbox, rig.Fx.Admin)).Any(i => i.Kind == InboxItemKinds.WakeAttention));
        }

        private static async Task<List<InboxItem>> ItemsAsync(InboxService inbox, AuthContext reader)
        {
            return (await inbox.EnumerateAsync(reader, new EnumerationQuery { MaxResults = 100 })).Objects;
        }

        private static async Task RetuneAsync(WakeRig rig)
        {
            List<OrganizationChangeEvent> told = new List<OrganizationChangeEvent>();
            RetuneService retunes = new RetuneService(rig.Db, rig.Fx.Employees.Employees, rig.Settings, () => rig.Now) { OnRetuned = told.Add };
            rig.Orders.Retunes = retunes;
            AuthContext director = rig.Fx.RunOf(rig.Fx.Director);
            StandingOrder order = await rig.Orders.CreateAsync(director, new StandingOrderRequest { EmployeeId = rig.Fx.Builder.Id, Objective = "Keep the build fast" });
            AssertEqual(RetuneClassEnum.StandingOrder, told.Single().Classes.Single());
            AssertEqual(rig.Fx.Builder.Id, told.Single().EmployeeId);
            await rig.Orders.UpdateAsync(director, order.Id, new StandingOrderRequest { MinIntervalMinutes = 60 });
            AssertEqual(RetuneClassEnum.WakeTuning, told.Last().Classes.Single());
            AssertEqual(2, told.Count);
            await rig.Orders.UpdateAsync(rig.Fx.Admin, order.Id, new StandingOrderRequest { MinIntervalMinutes = 30 });
            await rig.Orders.CreateAsync(director, new StandingOrderRequest { EmployeeId = rig.Fx.Director.Id, Objective = "Watch my own queue" });
            AssertEqual(2, told.Count, "a person's change, or one's own order, is no retune");

            await retunes.LockAsync(AuthorityFixture.AsPerson(rig.Fx.Admin), rig.Fx.Builder.Id, new EmployeeLockRequest { Fields = new List<string> { "StandingOrders" }, Reason = "release week" });
            await AssertThrowsAsync<OrganizationRefusedException>(() => rig.Orders.UpdateAsync(director, order.Id, new StandingOrderRequest { MinIntervalMinutes = 120 }), "locked");
            AssertEqual(30, (await rig.ReadAsync(order)).Definition.MinIntervalMinutes, "unchanged");
        }

        private static Task OccurrencesAsync(WakeRig rig)
        {
            NotificationOccurrence hired = NotificationOccurrences.Hired(new ArmadaEvent("employee.hired", "Hired Tess") { TenantId = "ten_a", EntityType = "employee", EntityId = "emp_tess" })!;
            AssertEqual(NotificationEventCatalog.HireApplied, hired.EventName);
            AssertEqual("emp_tess", hired.SubjectId);

            OrganizationChangeEvent change = new OrganizationChangeEvent { TenantId = "ten_a", EmployeeId = "emp_tess", RevisionId = "erv_2", Effect = RetuneEffectEnum.Activates, Classes = new List<RetuneClassEnum> { RetuneClassEnum.Instructions } };
            AssertEqual(NotificationEventCatalog.RetuneApplied, NotificationOccurrences.Organization(change, "Tess")!.EventName);
            AssertContains("Tess", NotificationOccurrences.Organization(change, "Tess")!.Title);
            change.Effect = RetuneEffectEnum.StartsTrial;
            AssertNull(NotificationOccurrences.Organization(change, "Tess"), "a trial applies nothing yet");
            OrganizationChangeEvent trial = new OrganizationChangeEvent { EventType = OrganizationChangeEvent.TrialChangedEventType, TenantId = "ten_a", EmployeeId = "emp_tess", TrialId = "trl_1", TrialState = RetuneTrialStateEnum.Finished, Outcome = RetuneTrialOutcomeEnum.Worse };
            AssertEqual(NotificationEventCatalog.TrialRolledBack, NotificationOccurrences.Organization(trial, null)!.EventName);
            trial.Outcome = RetuneTrialOutcomeEnum.Better;
            AssertEqual(NotificationEventCatalog.RetuneApplied, NotificationOccurrences.Organization(trial, null)!.EventName);
            trial.Outcome = RetuneTrialOutcomeEnum.Inconclusive;
            AssertNull(NotificationOccurrences.Organization(trial, null));

            AssertEqual(NotificationEventCatalog.ReleasePublished, NotificationOccurrences.Published(new Release { TenantId = "ten_a", Title = "2.0" })!.EventName);
            DateTime now = rig.Now;
            Credential key = new Credential { TenantId = "ten_a", Name = "ci", Kind = CredentialKindEnum.Personal, ExpiresUtc = now.AddDays(3) };
            AssertEqual(NotificationEventCatalog.KeyNearExpiry, NotificationOccurrences.NearExpiry(key, now)!.EventName);
            AssertEqual(NotificationOccurrences.NearExpiry(key, now)!.DedupeKey, NotificationOccurrences.NearExpiry(key, now.AddDays(1))!.DedupeKey, "told once");
            key.ExpiresUtc = now.AddDays(30);
            AssertNull(NotificationOccurrences.NearExpiry(key, now), "far off");
            key.ExpiresUtc = now.AddDays(-1);
            AssertNull(NotificationOccurrences.NearExpiry(key, now), "gone already");
            key.ExpiresUtc = now.AddDays(3);
            key.Kind = CredentialKindEnum.Session;
            AssertNull(NotificationOccurrences.NearExpiry(key, now), "a sign-in session");
            return Task.CompletedTask;
        }

        private static async Task RetentionAsync(WakeRig rig)
        {
            ReportService reports = new ReportService(rig.Db, rig.Logging, rig.Clock) { Settings = rig.Settings };
            Report old = await reports.FileAsync(rig.Fx.Director, new ReportFiling { Title = "Old" }, null, null);
            rig.Clock.Advance(TimeSpan.FromDays(100));
            Report fresh = await reports.FileAsync(rig.Fx.Director, new ReportFiling { Title = "Fresh" }, null, null);
            List<string> listed = (await reports.EnumerateAsync(rig.Fx.Admin, new ReportEnumerateRequest())).Objects.Select(r => r.Id).ToList();
            AssertEqual(fresh.Id, String.Join(",", listed), "the old one is archived");
            AssertNotNull(await rig.Db.Reports.ReadAsync(old.Id), "and can still be read");

            ReportRetention rule = new ReportRetention(rig.Db);
            AssertEqual(0, await rule.PruneAsync(rig.Settings.Retention, rig.Now), "kept by default");
            rig.Settings.Retention.ReportDeleteAfterDays = 95;
            AssertEqual(1, await rule.PruneAsync(rig.Settings.Retention, rig.Now));
            AssertNull(await rig.Db.Reports.ReadAsync(old.Id));
            AssertNotNull(await rig.Db.Reports.ReadAsync(fresh.Id));

            Trigger trigger = await TriggerOfAsync(rig, TriggerKindEnum.Webhook);
            TriggerFire done = new TriggerFire { TenantId = trigger.TenantId, TriggerId = trigger.Id, Kind = trigger.Kind, Outcome = TriggerFireOutcomeEnum.Replayed, CreatedUtc = rig.Now.AddDays(-200) };
            await rig.Db.TriggerFires.CreateAsync(done);
            TriggerFireRetention fires = new TriggerFireRetention(rig.Db);
            rig.Settings.Retention.TriggerFireRetentionDays = 0;
            AssertEqual(0, await fires.PruneAsync(rig.Settings.Retention, rig.Now), "0 keeps them");
            rig.Settings.Retention.TriggerFireRetentionDays = 90;
            AssertEqual(1, await fires.PruneAsync(rig.Settings.Retention, rig.Now));
            AssertEqual(0, await new NotificationDeliveryRetention(rig.Db).PruneAsync(rig.Settings.Retention, rig.Now), "nothing to prune");
        }

        private static async Task SessionAsync(WakeRig rig)
        {
            AskSessionContinuity sessions = new AskSessionContinuity(rig.Db, rig.Logging);
            Captain claude = new Captain("claude") { Runtime = AgentRuntimeEnum.ClaudeCode };
            Conversation thread = new Conversation { TenantId = Constants.DefaultTenantId };
            string threadSession = Guid.NewGuid().ToString();
            string orderSession = Guid.NewGuid().ToString();
            await sessions.SaveAsync(thread, claude, threadSession, 2, null);
            await sessions.SaveAsync(thread, claude, orderSession, 4, null, "sor_one");
            AssertEqual(threadSession, (await sessions.ResumableAsync(true, thread, claude))!.SessionId);
            AssertEqual(orderSession, (await sessions.ResumableAsync(true, thread, claude, "sor_one"))!.SessionId);
            AssertNull(await sessions.ResumableAsync(true, thread, claude, "sor_two"), "each order its own");
            await sessions.ForgetAsync(thread.Id, "sor_one");
            AssertNull(await sessions.ResumableAsync(true, thread, claude, "sor_one"));
            AssertNotNull(await sessions.ResumableAsync(true, thread, claude), "the thread's stays");
        }

        private static Task<Trigger> TriggerOfAsync(WakeRig rig, TriggerKindEnum kind)
        {
            return rig.Db.Triggers.CreateAsync(new Trigger
            {
                TenantId = rig.Fx.Director.TenantId!, Name = "t-" + Guid.NewGuid().ToString("N").Substring(0, 6), Kind = kind, TargetKind = TriggerTargetKindEnum.Employee, EmployeeId = rig.Fx.Director.Id, CreatedByUserId = rig.Fx.Admin.UserId!
            });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<WakeRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(new WakeRig(fx)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
