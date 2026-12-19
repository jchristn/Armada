namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Server;
    using Armada.Server.Responses;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Services.ChatHealth (AG-16.18, AG-16.19): what the doctor says about chat, what the instruments count, and that one tenant
    /// learns nothing of another's connection.
    /// </summary>
    public sealed class ChatHealthSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ChatHealth";

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Health of chat connections", new List<TestCaseDescriptor>
            {
                Case("doctor", "The doctor names a connection that is down, a missing permission, a secret that runs out and a channel that is gone, and says nothing without chat", TestTags.Positive, DoctorAsync),
                Case("doctor_is_quick", "The doctor asks about a limited number of channels and says how many it left out", TestTags.Positive, ManyAsync),
                Case("counts", "Messages in and out, their delay, failures and the codes are counted by provider, with nothing of a message in a label", TestTags.Positive, CountsAsync),
                Case("same_app_of_another_tenant", "A second tenant that connects the same app is refused without hearing of the first one's connection", TestTags.Negative, SameAppAsync)
            });
        }

        private static async Task DoctorAsync(ChatRig rig)
        {
            ChatDoctorCheck doctor = new ChatDoctorCheck(rig.Db, rig.Links);
            DateTime now = DateTime.UtcNow;
            AssertEqual(0, (await doctor.InspectAsync(EmployeeFixture.TenantA, now)).Count, "nobody needs chat");

            ChatConnection slack = await rig.SlackAsync();
            AssertEqual(DoctorCheckStatusEnum.Pass, (await doctor.InspectAsync(EmployeeFixture.TenantA, now)).Single().Status, "it has just been added");
            AssertContains("has not connected since", (await doctor.InspectAsync(EmployeeFixture.TenantA, now.AddMinutes(6))).Single().Message);

            rig.Service.Channels["C1"] = new ChatChannel { Name = "plans", AppIsIn = true };
            rig.Service.Identity.MissingPermissions = new List<string> { "chat:write.customize" };
            await rig.OfficeAsync(slack);
            await using ChatHost host = rig.Host();
            rig.Links.FindChannel = host.LookUpAsync;
            await host.PassAsync();
            await StateAsync(rig, slack, ChatConnectionStateEnum.Connected);
            DoctorCheckResult permission = (await doctor.InspectAsync(EmployeeFixture.TenantA, now)).Single();
            AssertContains("The Slack connection workspace lacks the permission chat:write.customize: ", permission.Message);

            rig.Service.Channels.Clear();
            List<DoctorCheckResult> lines = await doctor.InspectAsync(EmployeeFixture.TenantA, now);
            AssertContains("The link to C1 on the Slack connection workspace: Slack knows no such channel", lines.Single(l => l.Name == DoctorCheckNames.ChatChannels).Message);
            AssertEqual(DoctorCheckStatusEnum.Warn, lines.Single(l => l.Name == DoctorCheckNames.ChatChannels).Status);
            rig.Service.Channels["C1"] = new ChatChannel { Name = "plans", AppIsIn = true, IsArchived = true };
            AssertContains("archived", (await doctor.InspectAsync(null, now)).Single(l => l.Name == DoctorCheckNames.ChatChannels).Message);
            AssertEqual(0, (await doctor.InspectAsync("ten_other", now)).Count, "another tenant has no line");

            rig.Service.ConnectFailure = new ChatConnectorException("invalid_auth", "Slack does not accept the token.", true);
            await rig.Connections.UpdateAsync(rig.Fx.Admin, slack.Id, new ChatConnectionRequest { BotToken = "xoxb-other" });
            await host.PassAsync();
            await StateAsync(rig, slack, ChatConnectionStateEnum.Failed);
            await rig.Connections.CreateAsync(rig.Fx.Admin, new ChatConnectionRequest
            {
                Name = "teams", Provider = ChatProviderEnum.Teams, WorkspaceId = FakeTeams.Tenant, AppId = FakeTeams.App, ClientSecret = "x", SecretExpiresUtc = now.Date.AddDays(3)
            });
            lines = await doctor.InspectAsync(EmployeeFixture.TenantA, now);
            AssertContains("The Slack connection workspace is down (invalid_auth): Slack does not accept the token.", lines.Single(l => l.Name == DoctorCheckNames.ChatConnections).Message);
            AssertContains("The client secret of the Teams connection teams runs out on " + now.Date.AddDays(3).ToString("yyyy-MM-dd"), lines.Single(l => l.Name == DoctorCheckNames.ChatSecrets).Message);
            AssertContains(" ran out on ", (await doctor.InspectAsync(EmployeeFixture.TenantA, now.AddDays(4))).Single(l => l.Name == DoctorCheckNames.ChatSecrets).Message);
            AssertFalse(lines.Any(l => l.Name == DoctorCheckNames.ChatChannels), "a connection that is down is not asked");
        }

        private static async Task ManyAsync(ChatRig rig)
        {
            ChatConnection slack = await rig.SlackAsync();
            for (int i = 0; i < ChatDoctorCheck.MaxChannels + 2; i++) await rig.OfficeAsync(slack, "C" + i);
            await using ChatHost host = rig.Host();
            int asked = 0;
            rig.Links.FindChannel = (connection, channel, token) =>
            {
                asked++;
                return Task.FromResult<ChatChannel?>(new ChatChannel { AppIsIn = true });
            };
            await host.PassAsync();
            await StateAsync(rig, slack, ChatConnectionStateEnum.Connected);
            List<DoctorCheckResult> lines = await new ChatDoctorCheck(rig.Db, rig.Links).InspectAsync(EmployeeFixture.TenantA, DateTime.UtcNow);
            AssertEqual(ChatDoctorCheck.MaxChannels, asked);
            AssertContains("2 linked channels were not checked", lines.Single(l => l.Name == DoctorCheckNames.ChatChannels).Message);
        }

        private static async Task CountsAsync(ChatRig rig)
        {
            using MeasurementLog log = new MeasurementLog("armada.chat.");
            List<string> coarse = new List<string>();
            using (System.Diagnostics.Metrics.MeterListener listener = new System.Diagnostics.Metrics.MeterListener())
            {
                listener.InstrumentPublished = (instrument, _) =>
                {
                    if (instrument.Name.StartsWith("armada.chat.", StringComparison.Ordinal) && instrument is System.Diagnostics.Metrics.Histogram<double> delay && !(delay.Advice?.HistogramBucketBoundaries?.First() < 1)) coarse.Add(instrument.Name);
                };
                listener.Start();
            }

            AssertEqual("", String.Join(",", coarse), "a delay below a second is told from one of five, or a panel shows 4.75 s for both");
            ChatConnection slack = await rig.SlackAsync();
            ChatEvent? stored = await rig.Intake.AcceptAsync(slack, ChatRig.Says("1", "the secret plan", "U-ada"));
            AssertNull(stored, "an unlinked channel stores nothing");
            AssertEqual(0, log.Entries.Count, "and counts nothing");
            await rig.OfficeAsync(slack);
            await rig.Intake.AcceptAsync(slack, ChatRig.Says("2", "the secret plan", "U-ada"));
            rig.Time.Advance(TimeSpan.FromSeconds(7));
            await rig.Intake.ProcessAsync(slack);
            AssertEqual(1.0, log.Sum("armada.chat.received.total", "provider=slack", "outcome=ignored"), "nothing answers here");
            AssertEqual(7.0, log.Sum("armada.chat.received.delay", "provider=slack"));

            ChatPost post = new ChatPost { TenantId = slack.TenantId, ConnectionId = slack.Id, ChannelId = "C1", SourceKey = "a", Text = "the secret answer" };
            await rig.Outbox.QueueAsync(post, ChatShowEnum.Full);
            rig.Time.Advance(TimeSpan.FromSeconds(3));
            await rig.Outbox.PumpAsync(slack, rig.Service);
            AssertEqual(1.0, log.Sum("armada.chat.posts.total", "provider=slack", "outcome=sent"));
            AssertEqual(3.0, log.Sum("armada.chat.posts.delay", "outcome=sent"));
            post.SourceKey = "b";
            await rig.Outbox.QueueAsync(post, ChatShowEnum.Full);
            rig.Time.Advance(TimeSpan.FromSeconds(3));
            rig.Service.FailNextSend(new ChatConnectorException("not_in_channel", "Invite the app.", true));
            await rig.Outbox.PumpAsync(slack, rig.Service);
            AssertEqual(1.0, log.Sum("armada.chat.failures.total", "provider=slack", "part=post", "code=not_in_channel"));

            rig.Service.ConnectFailure = new ChatConnectorException("the_words_of_a_stranger", "x", true);
            await using ChatHost host = rig.Host();
            await host.PassAsync();
            await StateAsync(rig, slack, ChatConnectionStateEnum.Failed);
            AssertEqual(1.0, log.Sum("armada.chat.failures.total", "part=connection", "code=" + TelemetryLabel.Other), "a word of a service is no label");
            foreach (MeasurementLogEntry entry in log.Entries)
                foreach (string tag in entry.Tags)
                    AssertTrue(new[] { "provider", "outcome", "part", "code" }.Contains(tag.Split('=')[0]) && !tag.Contains("secret", StringComparison.Ordinal) && !tag.Contains("ada", StringComparison.Ordinal) && !tag.Contains("C1", StringComparison.Ordinal), tag);
        }

        private static async Task SameAppAsync(ChatRig rig)
        {
            ChatConnection first = await rig.SlackAsync();
            await using ChatHost host = rig.Host();
            await host.PassAsync();
            await StateAsync(rig, first, ChatConnectionStateEnum.Connected);
            AuthContext other = AuthContext.Authenticated(EmployeeFixture.TenantB, "usr_employees_admin_b", false, true, "Test");
            ChatConnection second = await rig.Connections.CreateAsync(AuthorityFixture.AsPerson(other), new ChatConnectionRequest { Name = "theirs", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-1", AppToken = "xapp-1" });
            await host.PassAsync();
            await StateAsync(rig, second, ChatConnectionStateEnum.Failed);
            second = (await rig.Db.ChatConnections.ReadAsync(second.Id))!;
            AssertEqual("app_in_use", second.LastErrorCode);
            AssertFalse(second.LastError!.Contains("other connection", StringComparison.Ordinal), second.LastError);
            AssertEqual(ChatConnectionStateEnum.Connected, (await rig.Db.ChatConnections.ReadAsync(first.Id))!.State);
        }

        private static async Task StateAsync(ChatRig rig, ChatConnection connection, ChatConnectionStateEnum state)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => (await rig.Db.ChatConnections.ReadAsync(connection.Id))!.State == state), connection.Name + " is " + state);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<ChatRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                await using ChatRig rig = new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
