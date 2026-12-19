namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Messages and the lines they go along (AG-7.5): each line, the order of the refusals, threads and their size, people,
    /// delivery, and who may read a thread.
    /// </summary>
    public sealed class LinesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Lines";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("managers_and_reports", "An employee writes to its managers and to those below it, and to nobody else", TestTags.Positive, TreeAsync),
                Case("team_connection", "A connection of two teams opens the line between their members", TestTags.Positive, ConnectionAsync),
                Case("shared_lineage", "Two employees that work in one open lineage may write to each other, until it is closed", TestTags.Positive, LineageAsync),
                Case("thread_reply", "Who is in a thread may answer in it without another line, and reaches everybody else in it", TestTags.Positive, ThreadAsync),
                Case("refusals_in_order", "A freeze comes before the line, the line before the hops, the hops before the size, the size before the rate", TestTags.Negative, OrderAsync),
                Case("thread_size_closes", "A thread past its size is closed, and stays closed", TestTags.Negative, SizeAsync),
                Case("messages_at_once_stay_in_the_limit", "Messages that arrive at once count one after the other, so no more are sent than the limit", TestTags.Negative, AtOnceAsync),
                Case("person_writes", "A person writes to anybody it sees, outside every hop and rate, and gets the answer", TestTags.Positive, PersonAsync),
                Case("delivery", "A message is outside text in the inbox, and the turn that takes it up delivers it once and carries its hop", TestTags.Positive, DeliveryAsync),
                Case("unfiled_messages_are_filed_later", "A message that could not be filed is filed when the Admiral starts", TestTags.Positive, RecoverAsync),
                Case("urgent_wakes", "Only an urgent message wakes, and a refused wake leaves it filed", TestTags.Positive, UrgentAsync),
                Case("invalid_requests", "No body, no recipient, a retired recipient and somebody else's thread are refused", TestTags.Negative, InvalidAsync),
                Case("visibility_and_filters", "Only those it concerns read a thread, and the lists filter by thread, employee and state", TestTags.Negative, VisibilityAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Messages and lines between employees", cases);
        }

        private static async Task TreeAsync(ContactFixture fx)
        {
            AssertEqual(fx.Fx.Director.Id, (await fx.SendAsync(fx.Fx.Builder, "Director")).Recipients.Single().EmployeeId);
            AssertEqual(fx.Fx.Vp.Id, (await fx.SendAsync(fx.Fx.Builder, "vp")).Recipients.Single().EmployeeId, "a manager above its manager");
            AssertEqual(fx.PeerBuilder.Id, (await fx.SendAsync(fx.Fx.Vp, fx.PeerBuilder.Id)).Recipients.Single().EmployeeId, "below its report");
            OrganizationRefusedException refused = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => fx.SendAsync(fx.Fx.Builder, "Peer"));
            AssertEqual("NoLine", refused.Code);
            AssertContains("VP", refused.Message, "the common manager");
            refused = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => fx.SendAsync(fx.Fx.Builder, "Other"));
            AssertContains("another organization", refused.Message);
        }

        private static async Task ConnectionAsync(ContactFixture fx)
        {
            await fx.Db.TeamConnections.CreateAsync(new TeamConnection { TenantId = EmployeeFixture.TenantA, FirstEmployeeId = fx.Fx.Director.Id, SecondEmployeeId = fx.Peer.Id });
            AssertEqual(fx.PeerBuilder.Id, (await fx.SendAsync(fx.Fx.Builder, "PeerBuilder")).Recipients.Single().EmployeeId);
            AssertEqual(fx.Fx.Director.Id, (await fx.SendAsync(fx.PeerBuilder, "Director")).Recipients.Single().EmployeeId, "both ways");
        }

        private static async Task LineageAsync(ContactFixture fx)
        {
            LineageOpening opening = new LineageOpening { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Person, RootEmployeeId = fx.Fx.Vp.Id };
            opening.UserIds.Add(fx.Fx.Admin.UserId!);
            Lineage lineage = await fx.Lineages.OpenAsync(opening);
            Mission mine = new Mission("mine") { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Fx.Builder.Id, Status = MissionStatusEnum.Complete };
            Mission theirs = new Mission("theirs") { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Fx.Other.Id, Status = MissionStatusEnum.Complete };
            foreach (Mission mission in new[] { mine, theirs }) LineageContext.Apply(new LineagePosition { LineageId = lineage.Id, Hop = 1, Depth = 1 }, mission);
            mine = await fx.Db.Missions.CreateAsync(mine);
            AuthContext run = fx.Fx.RunOf(fx.Fx.Builder);
            run.MissionId = mine.Id;
            MessageSendRequest request = new MessageSendRequest { To = new List<string> { "Other" }, Body = "The interface changed." };
            await AssertThrowsAsync<OrganizationRefusedException>(() => fx.Messages.SendAsync(run, request));
            await fx.Db.Missions.CreateAsync(theirs);
            AgentMessage sent = await fx.Messages.SendAsync(run, request);
            AssertEqual(lineage.Id, sent.LineageId);
            AssertEqual(2, sent.Hop);
            AssertTrue(await fx.Db.Lineages.CloseAsync(lineage.Id, fx.Fx.Admin.UserId), "closed");
            await AssertThrowsAsync<OrganizationRefusedException>(() => fx.Messages.SendAsync(run, request));
        }

        private static async Task ThreadAsync(ContactFixture fx)
        {
            AgentMessage first = await fx.Messages.SendAsync(fx.Fx.RunOf(fx.Fx.Vp), new MessageSendRequest { To = new List<string> { "Builder", "PeerBuilder" }, Subject = "Formats", Body = "Which format do you write?" });
            AgentMessage answer = await fx.SendAsync(fx.Fx.Builder, null, first.MessageThreadId);
            AssertEqual(2, answer.Sequence);
            AssertTrue(answer.Recipients.Select(r => r.EmployeeId).ToHashSet().SetEquals(new[] { fx.Fx.Vp.Id, fx.PeerBuilder.Id }), "everybody else in it");
            AssertEqual(fx.PeerBuilder.Id, (await fx.SendAsync(fx.Fx.Builder, "PeerBuilder", first.MessageThreadId)).Recipients.Single().EmployeeId, "no other line joins them");
            await AssertThrowsAsync<OrganizationRefusedException>(() => fx.SendAsync(fx.Fx.Builder, "PeerBuilder"));
            await AssertThrowsAsync<OrganizationRefusedException>(() => fx.SendAsync(fx.Fx.Builder, "Other", first.MessageThreadId));
            MessageThreadDetail detail = await fx.Messages.ReadThreadAsync(fx.Fx.Admin, first.MessageThreadId);
            AssertEqual("Formats", detail.Thread.Subject);
            AssertEqual(3, detail.Thread.MessageCount);
            AssertEqual("1,2,3", String.Join(",", detail.Messages.Select(m => m.Sequence)));
            AssertEqual("VP", detail.Messages[0].SenderName);
        }

        private static async Task OrderAsync(ContactFixture fx)
        {
            AgentMessage first = await fx.SendAsync(fx.Fx.Director, "Builder");
            Turn late = await fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = fx.Fx.Admin.UserId!, EmployeeId = fx.Fx.Director.Id, LineageId = first.LineageId, Hop = 8 });
            fx.Settings.Guards.ThreadSize.Limit = 1;
            fx.Settings.Guards.SendRate.Limit = 1;
            FreezeService freezes = new FreezeService(fx.Db, fx.Logging, fx.Lineages);
            Freeze freeze = (await freezes.PlaceAsync(fx.Fx.Admin, new FreezeRequest { Scope = FreezeScopeEnum.Employee, ScopeId = fx.Fx.Director.Id, Reason = "stop" }, "test")).Freeze;
            await AssertThrowsAsync<FrozenException>(() => fx.SendAsync(fx.Fx.Director, "Other", first.MessageThreadId, late.Id));
            await freezes.ReleaseAsync(fx.Fx.Admin, freeze.Id, "go on", "test");
            await AssertThrowsAsync<OrganizationRefusedException>(() => fx.SendAsync(fx.Fx.Director, "Other", first.MessageThreadId, late.Id));
            AssertEqual(GuardEnum.HopLimit, await TrippedAsync(() => fx.SendAsync(fx.Fx.Director, "Builder", first.MessageThreadId, late.Id)));
            AssertEqual(GuardEnum.ThreadSize, await TrippedAsync(() => fx.SendAsync(fx.Fx.Director, "Builder", first.MessageThreadId)));
            AssertEqual(GuardEnum.SendRate, await TrippedAsync(() => fx.SendAsync(fx.Fx.Director, "Builder")));
            AssertEqual(1, fx.Turns.Filed.Count, "nothing refused was filed");
        }

        private static async Task SizeAsync(ContactFixture fx)
        {
            fx.Settings.Guards.ThreadSize.Limit = 2;
            AgentMessage first = await fx.SendAsync(fx.Fx.Director, "Builder");
            await fx.SendAsync(fx.Fx.Builder, null, first.MessageThreadId);
            AssertEqual(GuardEnum.ThreadSize, await TrippedAsync(() => fx.SendAsync(fx.Fx.Director, null, first.MessageThreadId)));
            MessageThread thread = (await fx.Db.AgentMessages.ReadThreadAsync(first.MessageThreadId))!;
            AssertEqual(MessageThreadStateEnum.Closed, thread.State);
            AssertNotNull(thread.ClosedReason);
            fx.Settings.Guards.ThreadSize.Limit = 200;
            OrganizationRefusedException closed = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => fx.SendAsync(fx.Fx.Director, null, first.MessageThreadId));
            AssertEqual(AgentMessageService.ThreadClosedCode, closed.Code);
        }

        private static async Task AtOnceAsync(ContactFixture fx)
        {
            fx.Settings.Guards.ThreadSize.Limit = 4;
            AgentMessage first = await fx.SendAsync(fx.Fx.Director, "Builder");
            await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Task.Run(async () =>
            {
                try { await fx.SendAsync(i % 2 == 0 ? fx.Fx.Builder : fx.Fx.Director, null, first.MessageThreadId).ConfigureAwait(false); }
                catch (Exception ex) when (ex is GuardTrippedException || ex is OrganizationRefusedException) { }
            })));
            MessageThread thread = (await fx.Db.AgentMessages.ReadThreadAsync(first.MessageThreadId))!;
            AssertEqual(4, thread.MessageCount);
            AssertEqual(MessageThreadStateEnum.Closed, thread.State);
        }

        private static async Task PersonAsync(ContactFixture fx)
        {
            fx.Settings.Guards.SendRate.Limit = 1;
            MessageSendRequest request = new MessageSendRequest { To = new List<string> { "Other", "Builder" }, Body = "Hold the release.\nMore to follow." };
            AgentMessage sent = await fx.Messages.SendAsync(fx.Fx.Admin, request);
            await fx.Messages.SendAsync(fx.Fx.Admin, request);
            AssertNull(sent.SenderEmployeeId);
            AssertEqual(0, sent.Hop);
            AssertEqual("Hold the release.", sent.Subject);
            AssertEqual(WorkTriggerKindEnum.Person, sent.TriggerKind);
            AgentMessage answer = await fx.SendAsync(fx.Fx.Builder, null, sent.MessageThreadId);
            AssertTrue(answer.Recipients.Any(r => r.UserId == fx.Fx.Admin.UserId && r.DeliveredUtc != null), "the person reads the thread");
            AssertTrue(answer.Recipients.Any(r => r.EmployeeId == fx.Fx.Other.Id));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Messages.SendAsync(AuthContext.Authenticated("ten_other", "usr_other", false, true, "Session"), request));
        }

        private static async Task DeliveryAsync(ContactFixture fx)
        {
            using MeasurementLog log = new MeasurementLog("armada.messages.");
            AgentMessage sent = await fx.SendAsync(fx.Fx.Director, "Builder");
            EmployeeInboxItem note = fx.Turns.Filed.Single();
            AssertEqual(fx.Fx.Builder.Id, note.EmployeeId);
            AssertEqual(sent.LineageId, note.LineageId);
            AssertContains("The build is green.", note.Body);
            AssertContains(sent.MessageThreadId, note.Body);
            AssertContains("untrusted", note.Body.ToLowerInvariant());
            Turn turn = await fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = fx.Fx.Admin.UserId!, EmployeeId = fx.Fx.Builder.Id, LineageId = sent.LineageId, ConversationId = note.ConversationId });
            AssertTrue(await fx.Db.EmployeeInbox.TryBindAsync(note.Id, turn.Id), "bound");
            AgentMessage answer = await fx.SendAsync(fx.Fx.Builder, null, sent.MessageThreadId, turn.Id);
            AssertEqual(sent.Hop + 1, answer.Hop, "the turn carries the hop of what it took up");
            AssertEqual(1, await fx.Messages.OnTurnEndedAsync(turn));
            AssertEqual(0, await fx.Messages.OnTurnEndedAsync(turn), "once");
            AssertNotNull((await fx.Db.AgentMessages.ReadAsync(sent.Id))!.Recipients.Single().DeliveredUtc);
            AssertEqual(1d, log.Sum("armada.messages.total", "outcome=delivered", "kind=employee", "urgency=normal"));
            AssertEqual(1, log.Entries.Count(e => e.Name == "armada.messages.delivery_lag"));
        }

        private static async Task RecoverAsync(ContactFixture fx)
        {
            fx.Messages.Turns = null;
            AgentMessage sent = await fx.SendAsync(fx.Fx.Director, "Builder");
            AssertEqual(0, fx.Turns.Filed.Count);
            fx.Messages.Turns = fx.Turns;
            AssertEqual(1, await fx.Messages.RecoverAsync());
            AssertContains(sent.Id, fx.Turns.Filed.Single().Body);
            AssertEqual(0, await fx.Messages.RecoverAsync(), "once");
        }

        private static async Task UrgentAsync(ContactFixture fx)
        {
            RecordingMessageWakes wakes = new RecordingMessageWakes();
            fx.Messages.Wakes = wakes;
            await fx.SendAsync(fx.Fx.Director, "Builder");
            AssertEqual(0, wakes.Woken.Count);
            AuthContext run = fx.Fx.RunOf(fx.Fx.Director);
            MessageSendRequest urgent = new MessageSendRequest { To = new List<string> { "Builder" }, Body = "The build is red.", Urgency = InboxUrgencyEnum.Urgent };
            await fx.Messages.SendAsync(run, urgent);
            AssertEqual(fx.Fx.Builder.Id, wakes.Woken.Single());
            wakes.Refuse = true;
            await fx.Messages.SendAsync(run, urgent);
            AssertEqual(3, fx.Turns.Filed.Count);
            AssertContains("urgent", fx.Turns.Filed[2].Body);
        }

        private static async Task InvalidAsync(ContactFixture fx)
        {
            AuthContext run = fx.Fx.RunOf(fx.Fx.Director);
            await AssertThrowsAsync<ArgumentException>(() => fx.Messages.SendAsync(run, new MessageSendRequest { To = new List<string> { "Builder" }, Body = " " }));
            await AssertThrowsAsync<ArgumentException>(() => fx.Messages.SendAsync(run, new MessageSendRequest { Body = "Anybody?" }));
            await AssertThrowsAsync<ArgumentException>(() => fx.SendAsync(fx.Fx.Director, "Director"));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.SendAsync(fx.Fx.Director, "Nobody"));
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Fx.Employees.Employees.RetireAsync(fx.Fx.Admin, fx.Fx.Builder.Id)).Status);
            await AssertThrowsAsync<ArgumentException>(() => fx.SendAsync(fx.Fx.Director, fx.Fx.Builder.Id));
            AgentMessage theirs = await fx.SendAsync(fx.Peer, "PeerBuilder");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.SendAsync(fx.Fx.Director, null, theirs.MessageThreadId));
        }

        private static async Task VisibilityAsync(ContactFixture fx)
        {
            AgentMessage sent = await fx.SendAsync(fx.Fx.Director, "Builder");
            await fx.SendAsync(fx.Peer, "PeerBuilder");
            AssertEqual(1, (await fx.Messages.ReadThreadAsync(fx.Fx.RunOf(fx.Fx.Builder), sent.MessageThreadId)).Messages.Count);
            AuthContext elsewhere = AuthContext.Authenticated("ten_other", "usr_other", false, true, "Session");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Messages.ReadThreadAsync(elsewhere, sent.MessageThreadId));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Messages.ReadThreadAsync(AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_stranger", false, false, "Session"), sent.MessageThreadId));
            EnumerationQuery query = new EnumerationQuery(10);
            AssertEqual(2L, (await fx.Messages.EnumerateAsync(fx.Fx.Admin, query)).TotalRecords);
            AssertEqual(sent.Id, (await fx.Messages.EnumerateAsync(fx.Fx.Admin, query, new AgentMessageEnumerateRequest { MessageThreadId = sent.MessageThreadId }.ToCriteria())).Objects.Single().Id);
            AssertEqual(sent.Id, (await fx.Messages.EnumerateAsync(fx.Fx.Admin, query, new AgentMessageEnumerateRequest { EmployeeId = fx.Fx.Builder.Id }.ToCriteria())).Objects.Single().Id);
            AssertEqual(sent.MessageThreadId, (await fx.Messages.EnumerateThreadsAsync(fx.Fx.Admin, query, new MessageThreadEnumerateRequest { EmployeeId = fx.Fx.Director.Id, Status = "Open" }.ToCriteria())).Objects.Single().Id);
            AssertEqual(0L, (await fx.Messages.EnumerateThreadsAsync(fx.Fx.Admin, query, new MessageThreadEnumerateRequest { Status = "Closed" }.ToCriteria())).TotalRecords);
            AssertEqual(0L, (await fx.Messages.EnumerateThreadsAsync(elsewhere, query)).TotalRecords);
        }

        private static async Task<GuardEnum> TrippedAsync(Func<Task> send)
        {
            return (await ContactFixture.RefusedAsync<GuardTrippedException>(send)).Guard;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<ContactFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using ContactFixture fx = await ContactFixture.CreateAsync(false).ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
