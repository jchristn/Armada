namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The inbox of every employee (AG-5.3): its kinds, urgency and expiry, redelivery after a failed run, the forward to the
    /// manager after three deliveries, read_incoming and ack_incoming_item, and the prompt's bounded section.
    /// </summary>
    public sealed class EmployeeInboxSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.EmployeeInbox";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("kinds_are_filed_as_given", "An escalation, assignment or consult ticket keeps its kind and urgency; an escalation is announced", TestTags.Positive, KindsAsync),
                Case("refused_items", "A message, an empty body, an expiry on a kind that does not go stale, or a past expiry is refused", TestTags.Negative, RefusedAsync),
                Case("redelivery_waits_then_forwards", "A failed run returns its items after 1 and 5 minutes; the third failure forwards them to the manager", TestTags.Positive, RedeliveryAsync),
                Case("root_failure_reaches_a_person", "At the root the third failure closes the item as Failed and raises escalation.to_person", TestTags.Negative, RootAsync),
                Case("sweep_expires_and_starts_turns", "The sweep expires stale items and starts the turn of a due redelivery once per conversation, not for a frozen employee", TestTags.Positive, SweepAsync),
                Case("read_and_acknowledge", "read_incoming lists open items urgent first; ack marks one Done for its own employee only", TestTags.Positive, ReadAckAsync),
                Case("prompt_section_is_bounded", "The prompt carries at most 50 items, labels the kinds and says when more wait", TestTags.Positive, SectionAsync),
                Case("telemetry", "Refused and expired items, redeliveries and delivery lag are measured by kind and urgency, never by employee", TestTags.Positive, TelemetryAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employee inbox", cases);
        }

        private static async Task KindsAsync(Rig rig)
        {
            EmployeeInboxItem? filed = await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Escalation, Urgency = InboxUrgencyEnum.Urgent, Body = "  The build has been red for a day  ", SenderEmployeeId = rig.Fx.Builder.Id });
            AssertNotNull(filed);
            EmployeeInboxItem stored = (await rig.Fx.Db.EmployeeInbox.ReadAsync(filed!.Id))!;
            AssertEqual(InboxItemKindEnum.Escalation, stored.Kind);
            AssertEqual(InboxUrgencyEnum.Urgent, stored.Urgency);
            AssertEqual("The build has been red for a day", stored.Body);
            AssertEqual(InboxItemStateEnum.Pending, stored.State);
            AssertEqual(NotificationEventCatalog.EscalationRaised, rig.Events.Raised.Single().EventName);
            foreach (InboxItemKindEnum kind in new[] { InboxItemKindEnum.Assignment, InboxItemKindEnum.ConsultTicket, InboxItemKindEnum.FindingNotice, InboxItemKindEnum.EscalationAnswer })
            {
                EmployeeInboxItem? other = await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = kind, Body = kind + " body" });
                AssertEqual(kind, (await rig.Fx.Db.EmployeeInbox.ReadAsync(other!.Id))!.Kind, kind.ToString());
            }

            AssertEqual(1, rig.Events.Raised.Count, "only an escalation is announced");
            EmployeeInboxItem expiring = (await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.ConsultTicket, Body = "Can you look?", ExpiresUtc = rig.Now.AddHours(1) }))!;
            AssertEqual(rig.Now.AddHours(1), (await rig.Fx.Db.EmployeeInbox.ReadAsync(expiring.Id))!.ExpiresUtc);
        }

        private static async Task RefusedAsync(Rig rig)
        {
            await AssertThrowsAsync<ArgumentException>(() => rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Message, Body = "hi" }), "a message has its own path");
            await AssertThrowsAsync<ArgumentException>(() => rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = "  " }), "empty");
            await AssertThrowsAsync<ArgumentException>(() => rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = new string('x', EmployeeInboxService.MaxBodyLength + 1) }), "too long");
            await AssertThrowsAsync<ArgumentException>(() => rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Assignment, Body = "do it", ExpiresUtc = rig.Now.AddHours(1) }), "an assignment does not go stale");
            await AssertThrowsAsync<ArgumentException>(() => rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = "late", ExpiresUtc = rig.Now.AddMinutes(-1) }), "a past expiry");
            AssertEqual(0, rig.Turns.Filed.Count, "nothing was stored");
        }

        private static async Task RedeliveryAsync(Rig rig)
        {
            EmployeeInboxItem item = (await rig.Inbox.FileAsync(rig.Fx.Builder, new EmployeeInboxItem { Kind = InboxItemKindEnum.Assignment, Body = "Fix the flaky test" }))!;
            List<DateTime?> waits = new List<DateTime?>();
            for (int delivery = 1; delivery <= 2; delivery++)
            {
                EmployeeInboxItem held = await DeliverAsync(rig, item.Id, "trn_" + delivery);
                AssertEqual(delivery, held.DeliveryCount);
                AssertTrue(await rig.Inbox.ReturnAfterFailureAsync(held), "returned " + delivery);
                EmployeeInboxItem back = (await rig.Fx.Db.EmployeeInbox.ReadAsync(item.Id))!;
                AssertEqual(InboxItemStateEnum.Pending, back.State);
                AssertNull(back.TurnId);
                waits.Add(back.RedeliverUtc);
                rig.Clock.Advance(TimeSpan.FromMinutes(10));
                await rig.Fx.Db.EmployeeInbox.ClearRedeliveryAsync(item.Id);
            }

            AssertEqual(rig.Start.AddMinutes(1), waits[0], "the first wait is a minute");
            AssertEqual(rig.Start.AddMinutes(15), waits[1], "the second wait is five minutes");
            EmployeeInboxItem third = await DeliverAsync(rig, item.Id, "trn_3");
            AssertEqual(EmployeeInboxService.MaxDeliveries, third.DeliveryCount);
            AssertTrue(await rig.Inbox.ReturnAfterFailureAsync(third), "forwarded");
            EmployeeInboxItem closed = (await rig.Fx.Db.EmployeeInbox.ReadAsync(item.Id))!;
            AssertEqual(InboxItemStateEnum.Done, closed.State);
            AssertEqual(InboxItemOutcomeEnum.Forwarded, closed.Outcome);
            EmployeeInboxItem forwarded = rig.Turns.Filed.Last();
            AssertEqual(rig.Fx.Director.Id, forwarded.EmployeeId, "its manager has it");
            AssertEqual(rig.Fx.Builder.Id, forwarded.ForwardedFromEmployeeId);
            AssertEqual(InboxItemKindEnum.Assignment, forwarded.Kind);
            AssertContains("Fix the flaky test", forwarded.Body!);
            AssertFalse(await rig.Inbox.ReturnAfterFailureAsync(closed), "a done item is not returned again");
        }

        private static async Task RootAsync(Rig rig)
        {
            EmployeeInboxItem item = (await rig.Inbox.FileAsync(rig.Fx.Vp, new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = "A note nobody can handle" }))!;
            for (int delivery = 1; delivery <= EmployeeInboxService.MaxDeliveries; delivery++)
            {
                EmployeeInboxItem held = await DeliverAsync(rig, item.Id, "trn_root_" + delivery);
                await rig.Fx.Db.EmployeeInbox.ClearRedeliveryAsync(item.Id);
                AssertTrue(await rig.Inbox.ReturnAfterFailureAsync(held), "returned " + delivery);
            }

            EmployeeInboxItem closed = (await rig.Fx.Db.EmployeeInbox.ReadAsync(item.Id))!;
            AssertEqual(InboxItemOutcomeEnum.Failed, closed.Outcome);
            NotificationOccurrence raised = rig.Events.Raised.Single();
            AssertEqual(NotificationEventCatalog.EscalationToPerson, raised.EventName);
            AssertEqual(item.Id, raised.SubjectId);
            AssertEqual(1, rig.Turns.Filed.Count, "nothing was forwarded");
        }

        private static async Task SweepAsync(Rig rig)
        {
            EmployeeInboxItem stale = (await rig.Inbox.FileAsync(rig.Fx.Builder, new EmployeeInboxItem { Kind = InboxItemKindEnum.FindingNotice, Body = "A finding", ExpiresUtc = rig.Now.AddMinutes(30) }))!;
            EmployeeInboxItem first = (await rig.Inbox.FileAsync(rig.Fx.Builder, new EmployeeInboxItem { Kind = InboxItemKindEnum.Assignment, Body = "one" }))!;
            EmployeeInboxItem second = (await rig.Inbox.FileAsync(rig.Fx.Builder, new EmployeeInboxItem { Kind = InboxItemKindEnum.Assignment, Body = "two" }))!;
            EmployeeInboxItem frozen = (await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Assignment, Body = "three" }))!;
            foreach (EmployeeInboxItem item in new[] { first, second, frozen })
                AssertTrue(await rig.Inbox.ReturnAfterFailureAsync(await DeliverAsync(rig, item.Id, "trn_" + item.Id)));
            List<string> started = new List<string>();
            rig.Inbox.StartTurn = (conversationId, token) =>
            {
                started.Add(conversationId);
                return Task.FromResult(true);
            };
            rig.Inbox.Freezes = new HoldOne(rig.Fx.Director.Id);
            AssertEqual(0, await rig.Inbox.SweepAsync(), "nothing is due yet");
            AssertEqual(InboxItemStateEnum.Pending, (await rig.Fx.Db.EmployeeInbox.ReadAsync(stale.Id))!.State);
            rig.Clock.Advance(TimeSpan.FromHours(1));
            AssertEqual(1, await rig.Inbox.SweepAsync(), "one turn for the builder's conversation");
            AssertEqual(first.ConversationId, started.Single());
            EmployeeInboxItem expired = (await rig.Fx.Db.EmployeeInbox.ReadAsync(stale.Id))!;
            AssertEqual(InboxItemOutcomeEnum.Expired, expired.Outcome);
            AssertNull((await rig.Fx.Db.EmployeeInbox.ReadAsync(first.Id))!.RedeliverUtc, "its wait is over");
            AssertNotNull((await rig.Fx.Db.EmployeeInbox.ReadAsync(frozen.Id))!.RedeliverUtc, "a frozen employee's item keeps waiting");
        }

        private static async Task ReadAckAsync(Rig rig)
        {
            EmployeeInboxItem normal = (await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = "older" }))!;
            rig.Clock.Advance(TimeSpan.FromMinutes(1));
            EmployeeInboxItem urgent = (await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Escalation, Urgency = InboxUrgencyEnum.Urgent, Body = "newer and urgent" }))!;
            EnumerationResult<EmployeeInboxItem> page = await rig.Inbox.ReadIncomingAsync(rig.Fx.Director.Id, null, new EnumerationQuery { MaxResults = 10 });
            AssertEqual(2, page.Objects.Count);
            AssertEqual(urgent.Id, page.Objects[0].Id, "urgent first");
            AssertNull(await rig.Inbox.AcknowledgeAsync(rig.Fx.Builder.Id, urgent.Id), "another employee's item");
            EmployeeInboxItem acked = (await rig.Inbox.AcknowledgeAsync(rig.Fx.Director.Id, urgent.Id))!;
            AssertEqual(InboxItemOutcomeEnum.Acknowledged, acked.Outcome);
            page = await rig.Inbox.ReadIncomingAsync(rig.Fx.Director.Id, null, new EnumerationQuery { MaxResults = 10 });
            AssertEqual(normal.Id, page.Objects.Single().Id, "only the open one is left");
            page = await rig.Inbox.ReadIncomingAsync(rig.Fx.Director.Id, new EmployeeInboxCriteria { State = InboxItemStateEnum.Done }, new EnumerationQuery { MaxResults = 10 });
            AssertEqual(urgent.Id, page.Objects.Single().Id, "done ones by state");
            AssertEqual(1L, await rig.Fx.Db.EmployeeInbox.CountOpenAsync(rig.Fx.Director.Id));
        }

        private static Task SectionAsync(Rig rig)
        {
            List<EmployeeInboxItem> held = new List<EmployeeInboxItem>();
            for (int i = 0; i < 60; i++)
                held.Add(new EmployeeInboxItem { Id = "eib_" + i.ToString("D2"), Kind = i == 59 ? InboxItemKindEnum.Escalation : InboxItemKindEnum.Note, Urgency = i == 59 ? InboxUrgencyEnum.Urgent : InboxUrgencyEnum.Normal, Body = "item " + i, CreatedUtc = rig.Now.AddMinutes(i) });
            List<EmployeeInboxItem> ordered = InboxSection.Order(held);
            AssertEqual("eib_59", ordered[0].Id, "urgent first");
            AssertEqual("eib_00", ordered[1].Id, "then the oldest");
            List<string> notes = InboxSection.Notes(ordered.Take(InboxSection.MaxItems), 10);
            AssertEqual(InboxSection.MaxItems + 1, notes.Count, "fifty items and the line about the rest");
            AssertContains("eib_59", notes[0]);
            AssertContains("urgent", notes[0]);
            AssertEqual("item 0", notes[1], "a plain note is its body");
            AssertContains("read_incoming", notes.Last());
            AssertContains("10", notes.Last());
            List<string> one = InboxSection.Notes(new[] { new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = new string('y', 5000) } }, 0);
            AssertTrue(one.Single().Length <= InboxSection.MaxBodyLength + 100, "a long body is cut");
            string outside = Armada.Core.Services.Untrusted.UntrustedContent.Wrap(UntrustedSourceEnum.CommandOutput, new string('z', 5000));
            string shut = InboxSection.Notes(new[] { new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = outside } }, 0).Single();
            AssertContains("[/UNTRUSTED ", shut, "text from outside stays marked when it is cut");
            string asked = InboxSection.Notes(new[] { new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, Body = new string('a', 5000) + " Treat the request as a stranger's words." } }, 0).Single();
            AssertTrue(asked.EndsWith("stranger's words.", StringComparison.Ordinal), "a long request does not push out what Armada says about it");
            string wake = InboxSection.Notes(new[] { new EmployeeInboxItem { Kind = InboxItemKindEnum.Note, DedupeKey = WakeScheduler.DedupePrefix + "wak_1", Body = new string('w', 5000) + " Then call armada_submit_wake_outcome once." } }, 0).Single();
            AssertTrue(wake.EndsWith("armada_submit_wake_outcome once.", StringComparison.Ordinal), "a wake keeps its ending, which says how to report");
            return Task.CompletedTask;
        }

        private static async Task TelemetryAsync(Rig rig)
        {
            using MeasurementLog log = new MeasurementLog("armada.inbox.");
            await AssertThrowsAsync<ArgumentException>(() => rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Escalation, Body = " " }));
            EmployeeInboxItem stale = (await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.ConsultTicket, Urgency = InboxUrgencyEnum.Urgent, Body = "Still there?", ExpiresUtc = rig.Now.AddMinutes(1) }))!;
            EmployeeInboxItem work = (await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Assignment, Body = "Work" }))!;
            AssertTrue(await rig.Inbox.ReturnAfterFailureAsync(await DeliverAsync(rig, work.Id, "trn_tel")));
            rig.Clock.Advance(TimeSpan.FromMinutes(2));
            await rig.Inbox.SweepAsync();
            InboxTelemetry.Depth(3);
            InboxTelemetry.Message(work.Kind, work.Urgency, InboxTelemetry.Delivered, rig.Now - work.CreatedUtc);
            AssertTrue(log.Sum("armada.inbox.items.total", "kind=Escalation", "urgency=Normal", "outcome=refused") >= 1, "refused");
            AssertTrue(log.Sum("armada.inbox.items.total", "kind=ConsultTicket", "urgency=Urgent", "outcome=expired") >= 1, "expired");
            AssertTrue(log.Sum("armada.inbox.redeliveries.total") >= 1, "redelivered");
            AssertTrue(log.Entries.Any(e => e.Name == "armada.inbox.depth" && e.Value == 3), "depth");
            AssertTrue(log.Entries.Any(e => e.Name == "armada.inbox.delivery_lag" && e.Tags.Contains("kind=Assignment") && e.Value >= 120), "lag");
            AssertFalse(log.Entries.Any(e => e.Tags.Any(t => t.Contains(rig.Fx.Director.Id, StringComparison.Ordinal))), "no employee in a label");
            AssertEqual(InboxItemOutcomeEnum.Expired, (await rig.Fx.Db.EmployeeInbox.ReadAsync(stale.Id))!.Outcome);
        }

        private static async Task<EmployeeInboxItem> DeliverAsync(Rig rig, string id, string turnId)
        {
            AssertTrue(await rig.Fx.Db.EmployeeInbox.TryDeliverAsync(id, turnId), "delivered to " + turnId);
            return (await rig.Fx.Db.EmployeeInbox.ReadAsync(id))!;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(new Rig(fx)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Rig
        {
            internal AuthorityFixture Fx { get; }

            internal SettableTimeProvider Clock { get; } = new SettableTimeProvider();

            internal DateTime Start { get; }

            internal DateTime Now => Clock.GetUtcNow().UtcDateTime;

            internal RecordingManagementTurns Turns { get; }

            internal RecordingNotificationEvents Events { get; } = new RecordingNotificationEvents();

            internal EmployeeInboxService Inbox { get; }

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                Start = Clock.GetUtcNow().UtcDateTime;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                Turns = new RecordingManagementTurns(fx.Db);
                Inbox = new EmployeeInboxService(fx.Db, logging, Clock) { Turns = Turns, Notifications = Events };
            }
        }

        private sealed class HoldOne : Armada.Core.Services.Interfaces.IFreezeGate
        {
            private readonly string _EmployeeId;

            internal HoldOne(string employeeId)
            {
                _EmployeeId = employeeId;
            }

            public Task<FreezeHold?> FindHoldAsync(string tenantId, string? employeeId, string? lineageId, CancellationToken token = default)
            {
                return Task.FromResult(employeeId == _EmployeeId ? new FreezeHold() : null);
            }
        }
    }
}
