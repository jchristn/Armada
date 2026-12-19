namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Chat;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An employee writes first in a channel (AG-16.6): what it needs, what it may not, and how the post looks.
    /// </summary>
    public sealed class ChatVoiceSuite : IArmadaTestSuite
    {
        /// <summary>Suite identifier.</summary>
        public const string SuiteId = "Services.ChatVoice";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("needs_use_chat", "A post needs UseChat for the channel or its connection, and the grant of another channel gives nothing", TestTags.Negative, NeedsAsync),
                Case("outside", "Where people from outside read along, only PostOutward lets an employee post", TestTags.Negative, OutsideAsync),
                Case("rate", "The rate of a grant counts the posts of the employee in that channel, and two at once do not pass it", TestTags.Negative, RateAsync),
                Case("post", "A post carries the employee's name, calls linked people, loses its secrets and answers an earlier post in its thread", TestTags.Positive, PostAsync),
                Case("refused", "A direct link, an unknown channel, a name of two channels and an unlinked person are refused", TestTags.Negative, RefusedAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employees write first in a channel (AG-16.6)", cases);
        }

        private static async Task NeedsAsync(ChatRig rig, ChatVoice voice)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatLink builds = await rig.OfficeAsync(connection);
            ChatLink other = await rig.OfficeAsync(connection, "C2");
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            ChatSpeakRequest request = new ChatSpeakRequest { Channel = builds.Id, Text = "The build broke" };
            await AssertThrowsAsync<OrganizationRefusedException>(() => voice.SpeakAsync(run, request), "no grant");
            await GrantAsync(rig, AuthorityKindEnum.UseChat, other.Id);
            await AssertThrowsAsync<OrganizationRefusedException>(() => voice.SpeakAsync(run, request), "the grant of another channel");
            await GrantAsync(rig, AuthorityKindEnum.UseChat, connection.Id);
            ChatPost post = await voice.SpeakAsync(run, request);
            AssertEqual(rig.Fx.Vp.Name + ",The build broke,Waiting", post.AuthorName + "," + post.Text + "," + post.State);
            AssertNull((await voice.SpeakAsync(rig.Fx.Admin, request)).EmployeeId, "an admin posts as nobody's employee");
            foreach (string channel in new[] { "github:acme/widgets/issues", "chl_none", "chc_none" })
                AssertFalse((await rig.Fx.Grants.GrantAsync(rig.Fx.Grantor, rig.Fx.Vp.Id, Grant(AuthorityKindEnum.UseChat, channel, null))).Status == EmployeeWriteStatusEnum.Ok, channel);
        }

        private static async Task OutsideAsync(ChatRig rig, ChatVoice voice)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatLink partners = await rig.OfficeAsync(connection, "C1", r => r.HasOutsidePeople = true);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            ChatSpeakRequest request = new ChatSpeakRequest { Channel = partners.Id, Text = "We ship today" };
            await GrantAsync(rig, AuthorityKindEnum.UseChat, AuthorityScope.Any);
            await AssertThrowsAsync<OrganizationRefusedException>(() => voice.SpeakAsync(run, request), "UseChat for every channel");
            await GrantAsync(rig, AuthorityKindEnum.PostOutward, partners.Id);
            AssertEqual(ChatPostStateEnum.Waiting, (await voice.SpeakAsync(run, request)).State);
        }

        private static async Task RateAsync(ChatRig rig, ChatVoice voice)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatLink builds = await rig.OfficeAsync(connection);
            await GrantAsync(rig, AuthorityKindEnum.UseChat, builds.Id, 2);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            string longText = String.Join("\n\n", Enumerable.Range(0, 1200).Select(i => "Line " + i));
            AssertEqual(2, (await Task.WhenAll(Enumerable.Range(0, 5).Select(async i =>
            {
                try
                {
                    await voice.SpeakAsync(run, new ChatSpeakRequest { Channel = builds.Id, Text = longText });
                    return 1;
                }
                catch (OrganizationRefusedException)
                {
                    return 0;
                }
            }))).Sum(), "two of five, and a text in parts is one");
        }

        private static async Task PostAsync(ChatRig rig, ChatVoice voice)
        {
            ChatConnection connection = await rig.SlackAsync();
            ChatLink builds = await rig.OfficeAsync(connection);
            await GrantAsync(rig, AuthorityKindEnum.UseChat, builds.Id);
            await rig.LinkPersonAsync(connection, rig.Fx.Admin, "U1");
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            ChatPost first = await voice.SpeakAsync(run, new ChatSpeakRequest { Channel = builds.Id, Text = "Look: ghp_0123456789abcdefghijABCDEFGHIJ012345", Mention = new List<string> { rig.Fx.Admin.UserId! } });
            ChatPost second = await voice.SpeakAsync(run, new ChatSpeakRequest { Channel = builds.Id, Text = "More", ReplyTo = first.Id });
            AssertNull(second.ThreadId, "the first is not sent yet");
            AssertEqual(first.Id, second.ThreadPostId);
            AssertFalse(first.Text.Contains("ghp_", StringComparison.Ordinal), first.Text);
            await rig.Outbox.PumpAsync(connection, rig.Service);
            rig.Time.Advance(TimeSpan.FromSeconds(5));
            await rig.Outbox.PumpAsync(connection, rig.Service);
            AssertEqual("U1", rig.Service.Sent[0].Mentions.Single().AccountId);
            AssertEqual(rig.Fx.Vp.Name, rig.Service.Sent[0].AuthorName);
            AssertEqual((await rig.Db.ChatPosts.ReadAsync(first.TenantId, first.Id))!.ProviderMessageId, rig.Service.Sent[1].ThreadId, "in its thread");
        }

        private static async Task RefusedAsync(ChatRig rig, ChatVoice voice)
        {
            ChatConnection connection = await rig.SlackAsync();
            rig.Service.Channels["C1"] = new ChatChannel { Id = "C1", Name = "builds" };
            rig.Service.Channels["C2"] = new ChatChannel { Id = "C2", Name = "builds" };
            rig.Links.FindChannel = (c, id, token) => rig.Service.FindChannelAsync(id, token);
            ChatLink direct = await rig.OfficeAsync(connection, ChatLink.Direct);
            ChatLink builds = await rig.OfficeAsync(connection);
            Task<ChatPost> Say(string channel, params string[] mention) => voice.SpeakAsync(rig.Fx.Admin, new ChatSpeakRequest { Channel = channel, Text = "x", Mention = mention.ToList() });
            AssertEqual("C1", (await Say("#Builds")).ChannelId, "by name");
            AuthorityPreview preview = (await rig.Fx.Grants.PreviewAsync(rig.Fx.Grantor, rig.Fx.Vp.Id, new AuthorityPreviewRequest { Drafts = new List<AuthorityGrantRequest> { Grant(AuthorityKindEnum.UseChat, builds.Id, 3), Grant(AuthorityKindEnum.UseChat, connection.Id, null) } })).Value!;
            AuthorityPreviewLine line = preview.Lines.Single(l => l.Kind == AuthorityKindEnum.UseChat);
            AssertContains("without asking in #builds, with at most 3 posts an hour on each channel; and in every channel of " + connection.Name, line.Text);
            AssertEqual("In #builds. At most 3 posts an hour on each channel.|In every linked channel of " + connection.Name + ". As often as the limits of a channel allow.", String.Join("|", line.Grants.Select(g => String.Join(" ", g.Limits.Select(l => l.Text)))));
            await rig.OfficeAsync(connection, "C2");
            await AssertThrowsAsync<ArgumentException>(() => Say("builds"), "a name of two");
            await AssertThrowsAsync<ArgumentException>(() => Say(direct.Id), "direct messages");
            await AssertThrowsAsync<ArgumentException>(() => Say("nowhere"), "unknown");
            await AssertThrowsAsync<ArgumentException>(() => Say("C1", rig.Fx.Grantor.UserId!), "no linked account");
        }

        private static AuthorityGrantRequest Grant(AuthorityKindEnum kind, string channel, int? rate)
        {
            return new AuthorityGrantRequest { Kind = kind, RatePerHour = rate, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Channel, channel) } };
        }

        private static Task<AuthorityItem> GrantAsync(ChatRig rig, AuthorityKindEnum kind, string channel, int? rate = null)
        {
            return rig.Fx.GrantAsync(rig.Fx.Vp, kind, r => r.RatePerHour = rate, new AuthorityScope(AuthorityScopeKindEnum.Channel, channel));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<ChatRig, ChatVoice, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async token =>
            {
                await using ChatRig rig = new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
                rig.Time.Advance(DateTime.UtcNow - rig.Time.GetUtcNow().UtcDateTime);
                using ChatVoice voice = new ChatVoice(rig.Db, rig.Fx.Authority, rig.Outbox);
                await body(rig, voice).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
