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
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ConversationFolderService: what a request may say, who is told, and deleting a branch in parts.
    /// </summary>
    public sealed class ConversationFolderServiceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ConversationFolders";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("names_and_executives", "A name is trimmed and 1 to 100 characters, and a folder belongs to the executive of its parent", TestTags.Negative, NamesAsync),
                Case("move_requests", "A move without FolderId, without conversations, or with a place outside folders is refused", TestTags.Negative, MoveRequestsAsync),
                Case("start_in_a_folder", "A conversation starts at the top of a folder with the folder's executive", TestTags.Positive, StartAsync),
                Case("only_the_owner_is_told", "Changes of folders are announced to their owner only, and office members get conversations without the folder", TestTags.Negative, PrivacyAsync),
                Case("delete_takes_the_branch", "Deleting a folder deletes its subfolders and all conversations, pinned and archived ones too", TestTags.Positive, DeleteAsync),
                Case("delete_in_parts", "One delete stops at 1000 conversations, leaves a whole tree, and the next one goes on", TestTags.Reliability, PartsAsync),
                Case("delete_again_after_a_failure", "A conversation that cannot be deleted is named and keeps its folders, and the same request finishes later", TestTags.Negative, FailureAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Folders of conversations: service", cases);
        }

        private static async Task NamesAsync(Rig r)
        {
            AssertEqual("Release 2.1", (await r.FolderAsync("  Release 2.1 ").ConfigureAwait(false)).Name);
            foreach (string? bad in new[] { null, "", "   ", new string('x', 101) })
                await AssertThrowsAsync<ArgumentException>(() => r.FolderAsync(bad), "name " + bad).ConfigureAwait(false);
            ConversationFolder parent = await r.FolderAsync("Parent").ConfigureAwait(false);
            AssertEqual(r.BuiltIn.Id, parent.EmployeeId, "the built-in executive without a name");
            Employee other = new Employee("Other", "executive.system") { TenantId = Constants.DefaultTenantId, HasOffice = true };
            await r.H.Db.Driver.Employees.CreateAsync(other, new EmployeeRevision(other, EmployeeRevisionOriginEnum.Person), null).ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => r.Folders.CreateAsync(r.Owner, new ConversationFolderCreateRequest { Name = "x", ParentFolderId = parent.Id, EmployeeId = other.Id }), "a parent of another executive").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => r.Folders.CreateAsync(r.Owner, new ConversationFolderCreateRequest { Name = "x", EmployeeId = "emp_missing" }), "unknown executive").ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => r.Folders.CreateAsync(AskTestHarness.User("usr_other"), new ConversationFolderCreateRequest { Name = "x", ParentFolderId = parent.Id }), "another person's parent").ConfigureAwait(false);
            AssertNull(await r.Folders.UpdateAsync(AskTestHarness.User("usr_other"), parent.Id, new ConversationFolderUpdateRequest { Name = "x" }).ConfigureAwait(false), "another person's folder");
            ConversationFolder deep = parent;
            for (int i = 2; i <= ConversationFolder.MaxDepth; i++) deep = await r.FolderAsync("Level " + i, deep.Id).ConfigureAwait(false);
            await AssertThrowsAsync<ConversationFolderRefusedException>(() => r.FolderAsync("Level 6", deep.Id), "level 6").ConfigureAwait(false);
        }

        private static async Task MoveRequestsAsync(Rig r)
        {
            Conversation talk = await r.TalkAsync().ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => r.Folders.MoveConversationsAsync(r.Owner, JsonHelper.Deserialize<ConversationMoveRequest>("{\"ConversationIds\":[\"" + talk.Id + "\"]}")), "no FolderId").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => r.Folders.MoveConversationsAsync(r.Owner, new ConversationMoveRequest { FolderId = null }), "no conversation").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => r.Folders.MoveConversationsAsync(r.Owner, new ConversationMoveRequest { ConversationIds = new List<string> { talk.Id }, FolderId = "", BeforeConversationId = talk.Id }), "a place outside folders").ConfigureAwait(false);
            AssertEqual(1, (await r.Folders.MoveConversationsAsync(r.Owner, JsonHelper.Deserialize<ConversationMoveRequest>("{\"ConversationIds\":[\"" + talk.Id + "\"],\"FolderId\":null}")).ConfigureAwait(false)).Moved, "an explicit null takes it out");
        }

        private static async Task StartAsync(Rig r)
        {
            ConversationFolder folder = await r.FolderAsync("Work").ConfigureAwait(false);
            Conversation older = await r.TalkAsync(folder.Id).ConfigureAwait(false);
            Conversation newer = await r.TalkAsync(folder.Id).ConfigureAwait(false);
            AssertEqual(folder.Id, newer.FolderId);
            AssertEqual(folder.EmployeeId, newer.EmployeeId);
            EnumerationResult<Conversation> listed = await r.H.Threads.EnumerateConversationsAsync(r.Owner, new ConversationEnumerateRequest { FolderId = folder.Id }).ConfigureAwait(false);
            AssertEqual(newer.Id + " " + older.Id, String.Join(" ", listed.Objects.Select(c => c.Id)), "the newest at the top");
            await AssertThrowsAsync<ArgumentException>(() => r.TalkAsync("cfl_gone"), "no such folder").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => r.H.Threads.EnumerateConversationsAsync(r.Owner, new ConversationEnumerateRequest { FolderId = folder.Id, Unfiled = true }), "both filters").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => r.H.Threads.EnumerateConversationsAsync(r.Owner, new ConversationEnumerateRequest { SharedWithMe = true, Unfiled = true }), "shared ones have no folders").ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => r.H.Threads.EnumerateConversationsAsync(AskTestHarness.User("usr_other"), new ConversationEnumerateRequest { FolderId = folder.Id }), "another person's folder").ConfigureAwait(false);
        }

        private static async Task PrivacyAsync(Rig r)
        {
            DatabaseDriver db = r.H.Db.Driver;
            AuthContext member = AskTestHarness.User("usr_member", false);
            await db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, "member@example.com", "password") { Id = member.UserId! }).ConfigureAwait(false);
            await db.OfficeMembers.SetAsync(new OfficeMember { TenantId = Constants.DefaultTenantId, EmployeeId = r.BuiltIn.Id, UserId = member.UserId! }).ConfigureAwait(false);
            ConversationFolder folder = await r.FolderAsync("Secret plans").ConfigureAwait(false);
            Conversation shared = await r.H.Threads.CreateConversationAsync(r.Owner, new ConversationCreateRequest { Title = "Open", Shared = true, FolderId = folder.Id }).ConfigureAwait(false);
            AssertEqual(folder.Id, shared.FolderId, "its owner sees the folder");
            await r.H.Threads.UpdateConversationAsync(r.Owner, shared.Id, new ConversationUpdateRequest { Title = "Still open" }).ConfigureAwait(false);

            AssertContains(folder.Id, JsonHelper.Serialize((await r.H.Threads.GetConversationDetailAsync(r.Owner, shared.Id).ConfigureAwait(false))!), "the owner's detail");
            string detail = JsonHelper.Serialize((await r.H.Threads.GetConversationDetailAsync(member, shared.Id).ConfigureAwait(false))!);
            AssertContains(shared.Id, detail);
            AssertFalse(detail.Contains(folder.Id, StringComparison.Ordinal), "a member's detail");
            EnumerationResult<Conversation> list = await r.H.Threads.EnumerateConversationsAsync(member, new ConversationEnumerateRequest { SharedWithMe = true }).ConfigureAwait(false);
            AssertEqual(shared.Id, list.Objects.Single().Id);
            AssertNull(list.Objects.Single().FolderId, "a member's list");
            List<AskRecordedEvent> told = r.H.EventsFor(member.UserId!, "conversation.changed");
            AssertTrue(told.Count > 0, "a member is told of the conversation");
            foreach (AskRecordedEvent item in told) AssertFalse(JsonHelper.Serialize(item.Payload).Contains(folder.Id, StringComparison.Ordinal), "a member's event");
            AssertTrue(r.H.EventsFor(r.Owner.UserId!, "conversation.changed").Any(e => JsonHelper.Serialize(e.Payload).Contains(folder.Id, StringComparison.Ordinal)), "the owner's event has it");
            AssertTrue(r.H.EventsFor(r.Owner.UserId!, ConversationFolderService.ChangedEvent).Count >= 2, "the owner is told of the folder and of the conversation in it");
            AssertEqual(0, r.H.EventsFor(member.UserId!, ConversationFolderService.ChangedEvent).Count, "nobody else is");
        }

        private static async Task DeleteAsync(Rig r)
        {
            ConversationFolder top = await r.FolderAsync("Top").ConfigureAwait(false);
            ConversationFolder inner = await r.FolderAsync("Inner", top.Id).ConfigureAwait(false);
            Conversation pinned = await r.TalkAsync(top.Id).ConfigureAwait(false);
            Conversation archived = await r.TalkAsync(inner.Id).ConfigureAwait(false);
            Conversation outside = await r.TalkAsync().ConfigureAwait(false);
            await r.H.Threads.UpdateConversationAsync(r.Owner, pinned.Id, new ConversationUpdateRequest { Pinned = true }).ConfigureAwait(false);
            await r.H.Threads.UpdateConversationAsync(r.Owner, archived.Id, new ConversationUpdateRequest { Archived = true }).ConfigureAwait(false);
            AssertNull(await r.Folders.DeleteAsync(AskTestHarness.User("usr_other"), top.Id, false, r.Remover).ConfigureAwait(false), "another person");
            ConversationFolderDeleteResult result = (await r.Folders.DeleteAsync(r.Owner, top.Id, false, r.Remover).ConfigureAwait(false))!;
            AssertTrue(result.Complete, "complete");
            AssertEqual("2 2 0 0", String.Join(" ", result.DeletedFolders, result.DeletedConversations, result.RemainingConversations, result.Skipped.Count));
            AssertNull(await r.H.Threads.GetConversationAsync(r.Owner, archived.Id).ConfigureAwait(false), "the archived one went");
            AssertNotNull(await r.H.Threads.GetConversationAsync(r.Owner, outside.Id).ConfigureAwait(false), "one outside stays");

            ConversationFolder again = await r.FolderAsync("Again").ConfigureAwait(false);
            Conversation kept = await r.TalkAsync(again.Id).ConfigureAwait(false);
            result = (await r.Folders.DeleteAsync(r.Owner, again.Id, true, r.Remover).ConfigureAwait(false))!;
            AssertTrue(result.Complete && result.DeletedFolders == 1 && result.DeletedConversations == 0, "only the folder");
            AssertNull((await r.H.Threads.GetConversationAsync(r.Owner, kept.Id).ConfigureAwait(false))!.FolderId, "the conversation is outside folders now");
        }

        private static async Task PartsAsync(Rig r)
        {
            DatabaseDriver db = r.H.Db.Driver;
            ConversationFolder top = await r.FolderAsync("Top").ConfigureAwait(false);
            ConversationFolder inner = await r.FolderAsync("Inner", top.Id).ConfigureAwait(false);
            foreach (ConversationFolder folder in new[] { top, inner })
            {
                List<string> ids = new List<string>();
                for (int i = 0; i < 600; i++) ids.Add((await db.Conversations.CreateAsync(new Conversation { TenantId = Constants.DefaultTenantId, UserId = r.Owner.UserId, EmployeeId = r.BuiltIn.Id }).ConfigureAwait(false)).Id);
                await db.ConversationFolders.MoveConversationsAsync(Constants.DefaultTenantId, r.Owner.UserId!, ids, folder.Id, null).ConfigureAwait(false);
            }

            ConversationFolderDeleteResult first = (await r.Folders.DeleteAsync(r.Owner, top.Id, false, r.Remover).ConfigureAwait(false))!;
            AssertFalse(first.Complete, "not yet");
            AssertEqual("1 1000 200", String.Join(" ", first.DeletedFolders, first.DeletedConversations, first.RemainingConversations));
            AssertEqual("Top", String.Join(" ", (await r.Folders.EnumerateAsync(r.Owner, null).ConfigureAwait(false)).Objects.Select(f => f.Name)), "the deepest folder went first");
            ConversationFolderDeleteResult second = (await r.Folders.DeleteAsync(r.Owner, top.Id, false, r.Remover).ConfigureAwait(false))!;
            AssertTrue(second.Complete, "complete");
            AssertEqual("1 200 0", String.Join(" ", second.DeletedFolders, second.DeletedConversations, second.RemainingConversations));
        }

        private static async Task FailureAsync(Rig r)
        {
            ConversationFolder top = await r.FolderAsync("Top").ConfigureAwait(false);
            ConversationFolder inner = await r.FolderAsync("Inner", top.Id).ConfigureAwait(false);
            Conversation stuck = await r.TalkAsync(inner.Id).ConfigureAwait(false);
            await r.TalkAsync(top.Id).ConfigureAwait(false);
            ConversationFolderDeleteResult first = (await r.Folders.DeleteAsync(r.Owner, top.Id, false, new StuckRemover(r.Remover, stuck.Id)).ConfigureAwait(false))!;
            AssertFalse(first.Complete, "not complete");
            AssertEqual("0 1 1", String.Join(" ", first.DeletedFolders, first.DeletedConversations, first.RemainingConversations));
            AssertEqual(stuck.Id, first.Skipped.Single().Id);
            AssertEqual("Top Inner", String.Join(" ", (await r.Folders.EnumerateAsync(r.Owner, null).ConfigureAwait(false)).Objects.Select(f => f.Name)), "a whole tree is left");
            AssertTrue((await r.Folders.DeleteAsync(r.Owner, top.Id, false, r.Remover).ConfigureAwait(false))!.Complete, "the same request finishes");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                await body(await Rig.CreateAsync(h).ConfigureAwait(false)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Rig
        {
            internal AskTestHarness H { get; private set; } = null!;

            internal AuthContext Owner { get; } = AskTestHarness.User("usr_owner");

            internal Employee BuiltIn { get; private set; } = null!;

            internal ConversationFolderService Folders { get; private set; } = null!;

            internal ConversationDeletion Remover { get; private set; } = null!;

            internal static async Task<Rig> CreateAsync(AskTestHarness h)
            {
                return new Rig
                {
                    H = h,
                    BuiltIn = await SeedAsync(h).ConfigureAwait(false),
                    Folders = new ConversationFolderService(h.Db.Driver, h.Threads, h.Logging),
                    Remover = new ConversationDeletion(h.Threads, h.Turns)
                };
            }

            private static async Task<Employee> SeedAsync(AskTestHarness h)
            {
                DatabaseDriver db = h.Db.Driver;
                await new EmployeeSeedService(db, new EmployeeService(db, new OrganizationTreeService(db)), h.Logging).SeedAsync().ConfigureAwait(false);
                return (await new OfficeService(db).ReadBuiltInAsync(Constants.DefaultTenantId).ConfigureAwait(false))!;
            }

            internal Task<ConversationFolder> FolderAsync(string? name, string? parentId = null)
            {
                return Folders.CreateAsync(Owner, new ConversationFolderCreateRequest { Name = name, ParentFolderId = parentId });
            }

            internal Task<Conversation> TalkAsync(string? folderId = null)
            {
                return H.Threads.CreateConversationAsync(Owner, new ConversationCreateRequest { FolderId = folderId });
            }
        }

        private sealed class StuckRemover : IConversationRemover
        {
            private readonly IConversationRemover _Inner;
            private readonly string _Stuck;

            internal StuckRemover(IConversationRemover inner, string stuck)
            {
                _Inner = inner;
                _Stuck = stuck;
            }

            public Task<bool> RemoveAsync(AuthContext auth, string conversationId, CancellationToken token = default)
            {
                if (conversationId == _Stuck) throw new InvalidOperationException("stuck");
                return _Inner.RemoveAsync(auth, conversationId, token);
            }
        }
    }
}
