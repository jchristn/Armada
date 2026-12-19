namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Offices and who reads a conversation in one (AG-2.12).
    /// </summary>
    public sealed class OfficeServiceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OfficeService";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("built_in_office_is_for_everyone", "Anyone in the tenant talks to the built-in executive, which has no owner, and existing conversations are with it", TestTags.Positive, BuiltInAsync),
                Case("private_is_private", "Two people of one office do not read each other's conversations, and an admin does not either", TestTags.Negative, PrivateAsync),
                Case("shared_is_read_only_for_others", "A shared conversation is read and written by the owner and the members, with the name of each, changed by the person who started it, and closed again at once", TestTags.Positive, SharedAsync),
                Case("owned_office_takes_members", "An owned office takes messages from its owner, members and admins only, also after a member leaves", TestTags.Negative, OwnedAsync),
                Case("members_rules", "Only the owner or an admin changes members, of their own tenant, and a removed user leaves every office", TestTags.Negative, MembersAsync),
                Case("notices_without_an_owner", "A notice for an executive without an owner goes to the active admins of the tenant", TestTags.Positive, NoticesAsync),
                Case("retired_executive", "A retired executive takes no message and no new conversation", TestTags.Negative, RetiredAsync),
                Case("private_work_is_named_not_quoted", "Work a member started in a private conversation is in the executive's organization section with who asked, and nothing that was said", TestTags.Positive, PrivateWorkAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Offices and shared conversations (AG-2.12)", cases);
        }

        private static async Task BuiltInAsync(AskTestHarness h)
        {
            AuthContext user = await PersonAsync(h, "usr_plain", false).ConfigureAwait(false);
            Conversation before = await h.Threads.CreateConversationAsync(user, null).ConfigureAwait(false);
            AssertNull(before.EmployeeId, "no executive exists yet");
            Employee builtIn = await SeedAsync(h).ConfigureAwait(false);
            AssertNull(builtIn.OwnerUserId, "the upgrade names no owner");
            AssertEqual(builtIn.Id, (await h.Threads.GetConversationAsync(user, before.Id).ConfigureAwait(false))!.EmployeeId, "an existing conversation is with the built-in executive");
            AssertEqual(builtIn.Id, (await h.Threads.CreateConversationAsync(user, null).ConfigureAwait(false)).EmployeeId, "and so is a new one that names none");
            AssertTrue(await new OfficeService(h.Db.Driver).CanConverseAsync(user, builtIn).ConfigureAwait(false), "anyone in the tenant");
            AssertFalse(await new OfficeService(h.Db.Driver).CanConverseAsync(AuthContext.Authenticated("ten_other", "usr_other", false, true, "Test"), builtIn).ConfigureAwait(false), "nobody from another");
        }

        private static async Task PrivateAsync(AskTestHarness h)
        {
            AuthContext owner = await PersonAsync(h, "usr_boss", true).ConfigureAwait(false);
            AuthContext one = await PersonAsync(h, "usr_one", false).ConfigureAwait(false);
            AuthContext two = await PersonAsync(h, "usr_two", false).ConfigureAwait(false);
            Employee office = await OfficeAsync(h, owner, one, two).ConfigureAwait(false);
            Conversation mine = await h.Threads.CreateConversationAsync(one, new ConversationCreateRequest { EmployeeId = office.Id, Title = "Mine" }).ConfigureAwait(false);
            foreach (AuthContext other in new[] { two, owner })
            {
                AssertNull(await h.Threads.GetConversationDetailAsync(other, mine.Id).ConfigureAwait(false), other.UserId + " detail");
                AssertNull(await h.Threads.EnumerateMessagesAsync(other, mine.Id, null).ConfigureAwait(false), other.UserId + " messages");
                AssertEqual(0L, (await h.Threads.EnumerateConversationsAsync(other, new ConversationEnumerateRequest { SharedWithMe = true }).ConfigureAwait(false)).TotalRecords, other.UserId + " list");
            }

            h.Events.Clear();
            await h.Turns.SendMessageAsync(one, mine.Id, new ConversationMessageSendRequest { Content = "secret" }).ConfigureAwait(false);
            AssertTrue(h.Events.Count > 0 && h.Events.All(e => e.UserId == one.UserId), "every event goes to the one who started it");
        }

        private static async Task SharedAsync(AskTestHarness h)
        {
            AuthContext owner = await PersonAsync(h, "usr_boss", true).ConfigureAwait(false);
            AuthContext one = await PersonAsync(h, "usr_one", false).ConfigureAwait(false);
            AuthContext two = await PersonAsync(h, "usr_two", false).ConfigureAwait(false);
            AuthContext outside = await PersonAsync(h, "usr_outside", true).ConfigureAwait(false);
            Employee office = await OfficeAsync(h, owner, one, two).ConfigureAwait(false);
            Conversation shared = await h.Threads.CreateConversationAsync(one, new ConversationCreateRequest { EmployeeId = office.Id, Title = "Plan", Shared = true }).ConfigureAwait(false);
            await h.Turns.SendMessageAsync(one, shared.Id, new ConversationMessageSendRequest { Content = "hello" }).ConfigureAwait(false);

            foreach (AuthContext reader in new[] { two, owner })
            {
                AssertNotNull(await h.Threads.GetConversationDetailAsync(reader, shared.Id).ConfigureAwait(false), reader.UserId + " detail");
                AssertTrue((await h.Threads.EnumerateMessagesAsync(reader, shared.Id, null).ConfigureAwait(false))!.Messages.Any(m => m.ContentText == "hello"), reader.UserId + " messages");
                AssertEqual(shared.Id, (await h.Threads.EnumerateConversationsAsync(reader, new ConversationEnumerateRequest { SharedWithMe = true }).ConfigureAwait(false)).Objects.Single().Id, reader.UserId + " list");
                AssertEqual(0L, (await h.Threads.EnumerateConversationsAsync(reader, null).ConfigureAwait(false)).TotalRecords, "it is not one of their own");
                AssertNull(await h.Threads.UpdateConversationAsync(reader, shared.Id, new ConversationUpdateRequest { Title = "Taken" }).ConfigureAwait(false), reader.UserId + " update");
                AssertFalse(await h.Threads.DeleteConversationAsync(reader, shared.Id).ConfigureAwait(false), reader.UserId + " delete");
                AssertEqual(202, (await h.Turns.SendMessageAsync(reader, shared.Id, new ConversationMessageSendRequest { Content = "hi" }).ConfigureAwait(false)).StatusCode, reader.UserId + " send");
                AssertTrue(h.EventsFor(reader.UserId!, "conversation.message").Count > 0, reader.UserId + " events");
            }

            AssertNull(await h.Threads.GetConversationDetailAsync(outside, shared.Id).ConfigureAwait(false), "an admin who is not in the office reads nothing");
            AssertEqual(404, (await h.Turns.SendMessageAsync(outside, shared.Id, new ConversationMessageSendRequest { Content = "hi" }).ConfigureAwait(false)).StatusCode, "and writes nothing");
            AssertEqual(0, h.EventsFor(outside.UserId!, "conversation.message").Count, "and is told nothing");
            List<ConversationMessage> said = (await h.Threads.EnumerateMessagesAsync(one, shared.Id, null).ConfigureAwait(false))!.Messages.Where(m => m.Role == ConversationMessageRoleEnum.User).ToList();
            AssertTrue(said.Count == 3 && said.All(m => m.UserName != null && m.UserId != null) && said.Select(m => m.UserName).Distinct().Count() == 3, "each message names who wrote it");
            AssertNotNull((await h.Threads.GetConversationDetailAsync(two, shared.Id).ConfigureAwait(false))!.Conversation.UserName, "a member is told who shares it");
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => h.Turns.ActiveTurnId(shared.Id) == null && await h.PendingAsync(shared.Id).ConfigureAwait(false) == 0).ConfigureAwait(false), "everyone is answered");

            AssertFalse((await h.Threads.UpdateConversationAsync(one, shared.Id, new ConversationUpdateRequest { Shared = false }).ConfigureAwait(false))!.Shared, "closed");
            h.Events.Clear();
            await h.Turns.SendMessageAsync(one, shared.Id, new ConversationMessageSendRequest { Content = "private now" }).ConfigureAwait(false);
            AssertNull(await h.Threads.GetConversationDetailAsync(two, shared.Id).ConfigureAwait(false), "a reader loses it at once");
            AssertEqual(404, (await h.Turns.SendMessageAsync(two, shared.Id, new ConversationMessageSendRequest { Content = "hi" }).ConfigureAwait(false)).StatusCode, "and cannot write");
            AssertTrue(h.Events.All(e => e.UserId == one.UserId), "with its events");
        }

        private static async Task OwnedAsync(AskTestHarness h)
        {
            AuthContext owner = await PersonAsync(h, "usr_boss", true).ConfigureAwait(false);
            AuthContext member = await PersonAsync(h, "usr_one", false).ConfigureAwait(false);
            AuthContext outside = await PersonAsync(h, "usr_outside", false).ConfigureAwait(false);
            Employee office = await OfficeAsync(h, owner, member).ConfigureAwait(false);
            OfficeService offices = new OfficeService(h.Db.Driver);
            AssertNull(await offices.ReadAsync(outside, office.Id).ConfigureAwait(false), "hidden from everyone else");
            await AssertThrowsAsync<KeyNotFoundException>(() => offices.EnumerateMembersAsync(outside, office.Id, new EnumerationQuery()), "with its members").ConfigureAwait(false);
            bool refused = false;
            try { await h.Threads.CreateConversationAsync(outside, new ConversationCreateRequest { EmployeeId = office.Id }).ConfigureAwait(false); }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is ArgumentException || ex is UnauthorizedAccessException) { refused = true; }
            AssertTrue(refused, "and opens no conversation to them");

            Conversation kept = await h.Threads.CreateConversationAsync(member, new ConversationCreateRequest { EmployeeId = office.Id }).ConfigureAwait(false);
            AssertEqual(202, (await h.Turns.SendMessageAsync(member, kept.Id, new ConversationMessageSendRequest { Content = "one" }).ConfigureAwait(false)).StatusCode, "a member writes");
            AssertTrue(await offices.RemoveMemberAsync(owner, office.Id, member.UserId!).ConfigureAwait(false), "removed");
            AssertEqual(403, (await h.Turns.SendMessageAsync(member, kept.Id, new ConversationMessageSendRequest { Content = "two" }).ConfigureAwait(false)).StatusCode, "a former member does not");
            AssertNotNull(await h.Threads.GetConversationDetailAsync(member, kept.Id).ConfigureAwait(false), "but still reads what they wrote");
        }

        private static async Task MembersAsync(AskTestHarness h)
        {
            AuthContext owner = await PersonAsync(h, "usr_boss", true).ConfigureAwait(false);
            AuthContext member = await PersonAsync(h, "usr_one", false).ConfigureAwait(false);
            await PersonAsync(h, "usr_two", false).ConfigureAwait(false);
            Employee office = await OfficeAsync(h, owner, member).ConfigureAwait(false);
            OfficeService offices = new OfficeService(h.Db.Driver);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => offices.SetMemberAsync(member, office.Id, "usr_two", true), "a member adds nobody").ConfigureAwait(false);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => offices.SetMemberAsync(member, office.Id, member.UserId!, true), "and does not raise themselves").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => offices.SetMemberAsync(owner, office.Id, "usr_nobody", true), "an unknown person").ConfigureAwait(false);
            AssertFalse(await offices.RemoveMemberAsync(owner, office.Id, "usr_two").ConfigureAwait(false), "no member to remove");

            AssertTrue((await offices.SetMemberAsync(owner, office.Id, member.UserId!, true).ConfigureAwait(false)).CanApprove, "the owner lets a member approve");
            EnumerationResult<OfficeMember> page = await offices.EnumerateMembersAsync(member, office.Id, new EnumerationQuery { MaxResults = 1 }).ConfigureAwait(false);
            AssertEqual(1L, page.TotalRecords, "a second call changes the row and adds none");
            AssertEqual(owner.UserId, page.Objects[0].AddedByUserId);

            await h.Db.Driver.Users.DeleteAsync(Constants.DefaultTenantId, member.UserId!).ConfigureAwait(false);
            AssertEqual(0L, (await offices.EnumerateMembersAsync(owner, office.Id, new EnumerationQuery()).ConfigureAwait(false)).TotalRecords, "a deleted user is in no office");
        }

        private static async Task NoticesAsync(AskTestHarness h)
        {
            AuthContext owner = await PersonAsync(h, "usr_boss", true).ConfigureAwait(false);
            await PersonAsync(h, "usr_one", false).ConfigureAwait(false);
            Employee builtIn = await SeedAsync(h).ConfigureAwait(false);
            OfficeService offices = new OfficeService(h.Db.Driver);
            List<string> told = await offices.NoticeRecipientsAsync(builtIn).ConfigureAwait(false);
            AssertTrue(told.Contains(owner.UserId!), "the admin");
            AssertFalse(told.Contains("usr_one"), "and nobody else");
            builtIn.OwnerUserId = "usr_one";
            AssertEqual("usr_one", String.Join(",", await offices.NoticeRecipientsAsync(builtIn).ConfigureAwait(false)), "an owner is told alone");
        }

        private static async Task RetiredAsync(AskTestHarness h)
        {
            AuthContext owner = await PersonAsync(h, "usr_boss", true).ConfigureAwait(false);
            Employee office = await OfficeAsync(h, owner).ConfigureAwait(false);
            Conversation kept = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { EmployeeId = office.Id }).ConfigureAwait(false);
            office.Status = EmployeeStatusEnum.Retired;
            await h.Db.Driver.Employees.UpdateAsync(office, null, null).ConfigureAwait(false);
            AssertEqual(409, (await h.Turns.SendMessageAsync(owner, kept.Id, new ConversationMessageSendRequest { Content = "hi" }).ConfigureAwait(false)).StatusCode, "send");
            await AssertThrowsAsync<ArgumentException>(() => h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { EmployeeId = office.Id }), "create").ConfigureAwait(false);
            AssertNotNull(await h.Threads.GetConversationDetailAsync(owner, kept.Id).ConfigureAwait(false), "what was said stays");
        }

        private static async Task PrivateWorkAsync(AskTestHarness h)
        {
            AuthContext owner = await PersonAsync(h, "usr_boss", true).ConfigureAwait(false);
            AuthContext one = await PersonAsync(h, "usr_one", false).ConfigureAwait(false);
            Employee office = await OfficeAsync(h, owner, one).ConfigureAwait(false);
            Conversation mine = await h.Threads.CreateConversationAsync(one, new ConversationCreateRequest { EmployeeId = office.Id, Title = "Quiet plan" }).ConfigureAwait(false);
            await h.Db.Driver.ConversationMessages.CreateAsync(new ConversationMessage { ConversationId = mine.Id, TenantId = Constants.DefaultTenantId, UserId = one.UserId, ContentText = "the words nobody else reads" }, false).ConfigureAwait(false);
            LineageContext lineages = new LineageContext(h.Db.Driver, new Armada.Core.Settings.ArmadaSettings(), h.Logging);
            Lineage lineage = await lineages.OpenAsync(new LineageOpening { TenantId = Constants.DefaultTenantId, RootReference = mine.Id, RootEmployeeId = office.Id, UserIds = new List<string> { one.UserId! } }).ConfigureAwait(false);
            await h.Db.Driver.Missions.CreateAsync(new Mission("Fix the login page") { TenantId = Constants.DefaultTenantId, UserId = one.UserId, EmployeeId = office.Id, LineageId = lineage.Id }).ConfigureAwait(false);
            await h.Db.Driver.Missions.CreateAsync(new Mission("Old work") { TenantId = Constants.DefaultTenantId, UserId = one.UserId, EmployeeId = office.Id, LineageId = lineage.Id, Status = MissionStatusEnum.Complete }).ConfigureAwait(false);

            string section = await OrganizationSection.BuildAsync(h.Db.Driver, office).ConfigureAwait(false);
            AssertContains("Work under way:", section, "a list of work");
            AssertContains("Fix the login page", section, "the work is named");
            AssertContains("asked by usr_one", section, "with who asked");
            AssertFalse(section.Contains("Old work", StringComparison.Ordinal), "finished work is left out");
            AssertFalse(section.Contains("nobody else reads", StringComparison.Ordinal) || section.Contains("Quiet plan", StringComparison.Ordinal), "nothing of the conversation itself");
        }

        private static async Task<AuthContext> PersonAsync(AskTestHarness h, string userId, bool tenantAdmin)
        {
            await h.Db.Driver.Users.CreateAsync(new UserMaster { Id = userId, TenantId = Constants.DefaultTenantId, Email = userId + "@example.com", PasswordSha256 = "x", IsTenantAdmin = tenantAdmin }).ConfigureAwait(false);
            return AskTestHarness.User(userId, tenantAdmin);
        }

        private static async Task<Employee> SeedAsync(AskTestHarness h)
        {
            DatabaseDriver db = h.Db.Driver;
            await new EmployeeSeedService(db, new EmployeeService(db, new OrganizationTreeService(db)), h.Logging).SeedAsync().ConfigureAwait(false);
            return (await new OfficeService(db).ReadBuiltInAsync(Constants.DefaultTenantId).ConfigureAwait(false))!;
        }

        private static async Task<Employee> OfficeAsync(AskTestHarness h, AuthContext owner, params AuthContext[] members)
        {
            Employee executive = new Employee("Office of " + owner.UserId, "executive.system") { TenantId = Constants.DefaultTenantId, OwnerUserId = owner.UserId, HasOffice = true };
            await h.Db.Driver.Employees.CreateAsync(executive, new EmployeeRevision(executive, EmployeeRevisionOriginEnum.Person), null).ConfigureAwait(false);
            OfficeService offices = new OfficeService(h.Db.Driver);
            foreach (AuthContext member in members) await offices.SetMemberAsync(owner, executive.Id, member.UserId!, false).ConfigureAwait(false);
            return (await h.Db.Driver.Employees.ReadAsync(executive.Id).ConfigureAwait(false))!;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<AskTestHarness, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                await body(h).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
