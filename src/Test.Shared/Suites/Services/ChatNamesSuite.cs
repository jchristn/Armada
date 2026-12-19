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
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Chat;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-16.4: people of Slack, which sends only ids, appear by name.
    /// </summary>
    public sealed class ChatNamesSuite : IArmadaTestSuite
    {
        /// <summary>Suite id.</summary>
        public const string SuiteId = "Services.ChatNames";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("linked", "The name of a linked account is read, kept, and read again after a day", TestTags.Positive, LinkedAsync),
                Case("messages", "A message names who wrote it and whom its text mentions, asks once, and keeps the id of whoever has no name", TestTags.Positive, MessagesAsync),
                Case("not_allowed", "Without users:read nothing is asked, and the connection says what is lost", TestTags.Negative, NotAllowedAsync),
                Case("sent_name", "A name that the service sends with a message replaces the old one of a linked account", TestTags.Positive, SentAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Names of people in chat (AG-16.4)", cases);
        }

        private static async Task LinkedAsync(ChatRig rig, ChatNames names)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.LinkPersonAsync(connection, rig.Fx.Admin, "U1");
            AssertEqual(0, await names.RefreshAsync(connection, rig.Service));
            AssertEqual(0, await names.RefreshAsync(connection, rig.Service));
            AssertEqual(1, rig.Service.NamesAsked, "a miss is not asked again at once");
            int changed = 0;
            rig.People.OnChanged = _ => changed++;
            rig.Service.Names["U1"] = "Ada\nLovelace";
            rig.Time.Advance(TimeSpan.FromMinutes(11));
            AssertEqual(1, await names.RefreshAsync(connection, rig.Service));
            AssertEqual("Ada Lovelace", (await rig.Db.ChatPeople.ReadByAccountAsync(connection.Id, "U1"))!.AccountName);
            rig.Service.Names["U1"] = "Ada";
            AssertEqual(0, await names.RefreshAsync(connection, rig.Service), "known for a day");
            rig.Time.Advance(TimeSpan.FromHours(25));
            AssertEqual(1, await names.RefreshAsync(connection, rig.Service));
            rig.Service.Names.Clear();
            rig.Time.Advance(TimeSpan.FromHours(25));
            AssertEqual(0, await names.RefreshAsync(connection, rig.Service));
            AssertEqual("Ada", (await rig.Db.ChatPeople.ReadByAccountAsync(connection.Id, "U1"))!.AccountName, "the last known name stays");
            AssertEqual(2, changed);
        }

        private static async Task MessagesAsync(ChatRig rig, ChatNames names)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection);
            rig.Service.Names["U7"] = "Sam";
            rig.Service.Names["U8X"] = "Kim $1";
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("1", "ask @U8X and @U9X, not @UN", "U7"));
            await rig.Intake.AcceptAsync(connection, ChatRig.Says("2", "again", "U7"));
            AssertEqual(2, await rig.Intake.ProcessAsync(connection, rig.Service));
            ChatEvent first = (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "1"))!;
            AssertEqual("Sam: ask @Kim $1 and @U9X, not @UN", first.AccountName + ": " + first.Text);
            AssertEqual("Sam", (await rig.Db.ChatEvents.ReadMessageAsync(connection.Id, "C1", "2"))!.AccountName);
            AssertEqual(3, rig.Service.NamesAsked, "each is asked for once");
        }

        private static async Task NotAllowedAsync(ChatRig rig, ChatNames names)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.LinkPersonAsync(connection, rig.Fx.Admin, "U1");
            connection.MissingPermissions.Add(new ChatMissingPermission { Permission = "users:read" });
            rig.Service.Names["U1"] = "Ada";
            AssertEqual(0, await names.RefreshAsync(connection, rig.Service));
            AssertEqual(0, rig.Service.NamesAsked);
        }

        private static async Task SentAsync(ChatRig rig, ChatNames names)
        {
            ChatConnection connection = await rig.SlackAsync();
            await rig.OfficeAsync(connection);
            await rig.LinkPersonAsync(connection, rig.Fx.Admin, "U1");
            ChatIncoming incoming = ChatRig.Says("1", "hello");
            incoming.AccountName = "Ada L.";
            await rig.Intake.AcceptAsync(connection, incoming);
            await rig.Intake.ProcessAsync(connection, rig.Service);
            AssertEqual("Ada L.", (await rig.Db.ChatPeople.ReadByAccountAsync(connection.Id, "U1"))!.AccountName);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<ChatRig, ChatNames, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async token =>
            {
                await using ChatRig rig = new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
                ChatNames names = new ChatNames(rig.Db, rig.People, rig.Time, rig.Logging);
                rig.Intake.Names = names;
                await body(rig, names).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
