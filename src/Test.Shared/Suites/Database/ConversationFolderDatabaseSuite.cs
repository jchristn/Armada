namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Folders of conversations and the place of a conversation in one, on both providers.
    /// </summary>
    public sealed class ConversationFolderDatabaseSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.ConversationFolders";
        private static readonly string Tenant = Constants.DefaultTenantId;
        private const string User = "usr_folders";
        private const string Executive = "emp_folders";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("folder_roundtrip", "A new folder goes to the top of its parent, and is read by its owner only", TestTags.Positive, RoundTripAsync),
                Case("folder_order", "A folder moves in front of another, last, under a parent and back to the top", TestTags.Positive, OrderAsync),
                Case("conversation_places", "Conversations go to the top, in front of one, or last, several at once and in the order given", TestTags.Positive, PlacesAsync),
                Case("moves_are_whole", "A move with one wrong conversation, folder or place changes nothing", TestTags.Negative, WholeAsync),
                Case("stale_update_keeps_the_place", "Saving a conversation that was read before a move does not undo the move", TestTags.Positive, StaleAsync),
                Case("opposite_moves_make_no_loop", "Two folders moved into each other at the same time do not make a loop", TestTags.Reliability, OppositeAsync),
                Case("dissolve", "Removing only a folder moves its conversations to the top of the one above, and its subfolders into its place", TestTags.Positive, DissolveAsync),
                Case("limits", "A folder over 1000 conversations, and one person's 201st folder, are refused", TestTags.Negative, LimitsAsync),
                Case("counts", "Counts leave archived conversations out and tell them apart", TestTags.Positive, CountsAsync),
                Case("lost_folder", "A conversation whose folder no longer exists is listed outside folders", TestTags.Negative, LostAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Folders of conversations", cases);
        }

        private static async Task RoundTripAsync(DatabaseDriver db)
        {
            ConversationFolder first = await FolderAsync(db, "First").ConfigureAwait(false);
            ConversationFolder second = await FolderAsync(db, "Second").ConfigureAwait(false);
            ConversationFolder inner = await FolderAsync(db, "Inner", first.Id).ConfigureAwait(false);
            AssertEqual("Second First Inner", await NamesAsync(db).ConfigureAwait(false));
            ConversationFolder read = (await db.ConversationFolders.ReadAsync(Tenant, User, inner.Id).ConfigureAwait(false))!;
            AssertEqual(first.Id, read.ParentFolderId);
            AssertEqual(Executive, read.EmployeeId);
            AssertStartsWith("cfl_", read.Id);
            AssertNull(await db.ConversationFolders.ReadAsync(Tenant, "usr_other", inner.Id).ConfigureAwait(false), "another person");
            AssertNull(await db.ConversationFolders.ReadAsync("ten_other", User, inner.Id).ConfigureAwait(false), "another tenant");
            AssertEqual(0, (await db.ConversationFolders.EnumerateAsync(Tenant, User, "emp_other").ConfigureAwait(false)).Count, "another executive");
            AssertFalse(await db.ConversationFolders.UpdateAsync(Tenant, "usr_other", second.Id, new ConversationFolderUpdateRequest { Name = "Taken" }).ConfigureAwait(false), "another person's change");
            AssertFalse(await db.ConversationFolders.DeleteEmptyAsync(Tenant, "usr_other", second.Id).ConfigureAwait(false), "another person's delete");
            AssertFalse(await db.ConversationFolders.DeleteEmptyAsync(Tenant, User, first.Id).ConfigureAwait(false), "one with a subfolder stays");
            AssertTrue(await db.ConversationFolders.DeleteEmptyAsync(Tenant, User, inner.Id).ConfigureAwait(false), "an empty one goes");
        }

        private static async Task OrderAsync(DatabaseDriver db)
        {
            ConversationFolder c = await FolderAsync(db, "C").ConfigureAwait(false);
            ConversationFolder b = await FolderAsync(db, "B").ConfigureAwait(false);
            ConversationFolder a = await FolderAsync(db, "A").ConfigureAwait(false);
            await ChangeAsync(db, a, new ConversationFolderUpdateRequest { BeforeFolderId = c.Id }).ConfigureAwait(false);
            AssertEqual("B A C", await NamesAsync(db).ConfigureAwait(false), "in front of C");
            await ChangeAsync(db, b, new ConversationFolderUpdateRequest { BeforeFolderId = "" }).ConfigureAwait(false);
            AssertEqual("A C B", await NamesAsync(db).ConfigureAwait(false), "last");
            await ChangeAsync(db, a, new ConversationFolderUpdateRequest { ParentFolderId = b.Id }).ConfigureAwait(false);
            await ChangeAsync(db, c, new ConversationFolderUpdateRequest { ParentFolderId = b.Id, BeforeFolderId = "" }).ConfigureAwait(false);
            AssertEqual("B A C", await NamesAsync(db).ConfigureAwait(false), "both under B");
            await ChangeAsync(db, c, new ConversationFolderUpdateRequest { Name = "D", Collapsed = true }).ConfigureAwait(false);
            ConversationFolder renamed = (await db.ConversationFolders.ReadAsync(Tenant, User, c.Id).ConfigureAwait(false))!;
            AssertTrue(renamed.Collapsed && renamed.ParentFolderId == b.Id && renamed.Name == "D", "a rename keeps the place");
            await AssertThrowsAsync<ArgumentException>(() => ChangeAsync(db, a, new ConversationFolderUpdateRequest { ParentFolderId = "", BeforeFolderId = c.Id }), "a place under another parent").ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => ChangeAsync(db, a, new ConversationFolderUpdateRequest { ParentFolderId = "cfl_gone" }), "no such parent").ConfigureAwait(false);
            await AssertThrowsAsync<ConversationFolderRefusedException>(() => ChangeAsync(db, b, new ConversationFolderUpdateRequest { ParentFolderId = a.Id }), "into its own branch").ConfigureAwait(false);
            await ChangeAsync(db, a, new ConversationFolderUpdateRequest { ParentFolderId = "" }).ConfigureAwait(false);
            AssertEqual("A B D", await NamesAsync(db).ConfigureAwait(false), "back to the top level, first");
        }

        private static async Task PlacesAsync(DatabaseDriver db)
        {
            ConversationFolder folder = await FolderAsync(db, "F").ConfigureAwait(false);
            string[] c = await TalksAsync(db, 6).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, null, c[0], c[1]).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, null, c[2]).ConfigureAwait(false);
            await ExpectAsync(db, folder, c[2], c[0], c[1]).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, c[1], c[3], c[4]).ConfigureAwait(false);
            await ExpectAsync(db, folder, c[2], c[0], c[3], c[4], c[1]).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, "", c[5], c[2]).ConfigureAwait(false);
            await ExpectAsync(db, folder, c[0], c[3], c[4], c[1], c[5], c[2]).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, c[0], c[4]).ConfigureAwait(false);
            await ExpectAsync(db, folder, c[4], c[0], c[3], c[1], c[5], c[2]).ConfigureAwait(false);
            await MoveAsync(db, null, null, c[0], c[3], c[4], c[5]).ConfigureAwait(false);
            await ExpectAsync(db, folder, c[1], c[2]).ConfigureAwait(false);
            EnumerationResult<Conversation> listed = await db.Conversations.EnumerateAsync(Tenant, User, new ConversationEnumerateRequest { FolderId = folder.Id }).ConfigureAwait(false);
            AssertEqual(c[1] + " " + c[2], String.Join(" ", listed.Objects.Select(t => t.Id)), "the list has the order of the folder");
            AssertEqual(4L, (await db.Conversations.EnumerateAsync(Tenant, User, new ConversationEnumerateRequest { Unfiled = true }).ConfigureAwait(false)).TotalRecords, "outside folders");
            AssertEqual(6L, (await db.Conversations.EnumerateAsync(Tenant, User, new ConversationEnumerateRequest()).ConfigureAwait(false)).TotalRecords, "without a filter, all of them");
        }

        private static async Task WholeAsync(DatabaseDriver db)
        {
            ConversationFolder folder = await FolderAsync(db, "F").ConfigureAwait(false);
            string[] c = await TalksAsync(db, 3).ConfigureAwait(false);
            string stranger = (await db.Conversations.CreateAsync(new Conversation { TenantId = Tenant, UserId = "usr_other", EmployeeId = Executive }).ConfigureAwait(false)).Id;
            string elsewhere = (await db.Conversations.CreateAsync(new Conversation { TenantId = Tenant, UserId = User, EmployeeId = "emp_other" }).ConfigureAwait(false)).Id;
            await MoveAsync(db, folder.Id, null, c[0]).ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => MoveAsync(db, folder.Id, null, c[1], stranger), "another person's conversation").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => MoveAsync(db, folder.Id, null, c[1], elsewhere), "another executive").ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => MoveAsync(db, "cfl_gone", null, c[1]), "no such folder").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => MoveAsync(db, folder.Id, c[2], c[1]), "a place outside the folder").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => MoveAsync(db, folder.Id, c[0], c[1], c[0]), "a place that moves itself").ConfigureAwait(false);
            await ExpectAsync(db, folder, c[0]).ConfigureAwait(false);
        }

        private static async Task StaleAsync(DatabaseDriver db)
        {
            ConversationFolder folder = await FolderAsync(db, "F").ConfigureAwait(false);
            string[] c = await TalksAsync(db, 2).ConfigureAwait(false);
            Conversation stale = (await db.Conversations.ReadAsync(Tenant, User, c[1]).ConfigureAwait(false))!;
            await MoveAsync(db, folder.Id, null, c[0], c[1]).ConfigureAwait(false);
            stale.Title = "Renamed";
            Conversation saved = await db.Conversations.UpdateAsync(stale).ConfigureAwait(false);
            Conversation read = (await db.Conversations.ReadAsync(Tenant, User, c[1]).ConfigureAwait(false))!;
            AssertEqual("Renamed", read.Title);
            AssertEqual(folder.Id, read.FolderId, "still in the folder");
            AssertEqual(1, read.FolderPosition, "at its place");
            AssertEqual(folder.Id, saved.FolderId, "what the update returns, which clients are told, is current too");
        }

        private static async Task OppositeAsync(DatabaseDriver db)
        {
            for (int round = 0; round < 10; round++)
            {
                ConversationFolder a = await FolderAsync(db, "A" + round).ConfigureAwait(false);
                ConversationFolder b = await FolderAsync(db, "B" + round).ConfigureAwait(false);
                bool[] moved = await Task.WhenAll(TryNestAsync(db, a, b), TryNestAsync(db, b, a)).ConfigureAwait(false);
                AssertEqual(1, moved.Count(m => m), "exactly one of two opposite moves holds");
                ConversationFolder one = (await db.ConversationFolders.ReadAsync(Tenant, User, a.Id).ConfigureAwait(false))!;
                ConversationFolder two = (await db.ConversationFolders.ReadAsync(Tenant, User, b.Id).ConfigureAwait(false))!;
                AssertTrue(one.ParentFolderId == null || two.ParentFolderId == null, "no loop is stored");
            }
        }

        private static async Task DissolveAsync(DatabaseDriver db)
        {
            ConversationFolder z = await FolderAsync(db, "Z").ConfigureAwait(false);
            ConversationFolder middle = await FolderAsync(db, "Middle").ConfigureAwait(false);
            ConversationFolder y = await FolderAsync(db, "Y").ConfigureAwait(false);
            ConversationFolder c2 = await FolderAsync(db, "C2", middle.Id).ConfigureAwait(false);
            await FolderAsync(db, "C1", middle.Id).ConfigureAwait(false);
            string[] c = await TalksAsync(db, 4).ConfigureAwait(false);
            await MoveAsync(db, middle.Id, null, c[0]).ConfigureAwait(false);
            await MoveAsync(db, c2.Id, null, c[1], c[2]).ConfigureAwait(false);
            AssertTrue(await db.ConversationFolders.DissolveAsync(Tenant, User, c2.Id).ConfigureAwait(false), "the inner one");
            await ExpectAsync(db, middle, c[1], c[2], c[0]).ConfigureAwait(false);
            AssertTrue(await db.ConversationFolders.DissolveAsync(Tenant, User, middle.Id).ConfigureAwait(false), "the outer one");
            AssertEqual("Y C1 Z", await NamesAsync(db).ConfigureAwait(false), "the subfolder stands where its parent was");
            AssertEqual(4L, (await db.Conversations.EnumerateAsync(Tenant, User, new ConversationEnumerateRequest { Unfiled = true }).ConfigureAwait(false)).TotalRecords, "no conversation is lost");
            AssertFalse(await db.ConversationFolders.DissolveAsync(Tenant, User, middle.Id).ConfigureAwait(false), "gone");
            AssertNotNull(await db.ConversationFolders.ReadAsync(Tenant, User, y.Id).ConfigureAwait(false), "siblings stay");
            AssertNotNull(await db.ConversationFolders.ReadAsync(Tenant, User, z.Id).ConfigureAwait(false), "siblings stay");
        }

        private static async Task LimitsAsync(DatabaseDriver db)
        {
            ConversationFolder folder = await FolderAsync(db, "Full").ConfigureAwait(false);
            string[] c = await TalksAsync(db, ConversationFolder.MaxConversations + 1).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, null, c.Take(ConversationFolder.MaxConversations).ToArray()).ConfigureAwait(false);
            await RefusedAsync(ConversationFolderRefusedException.FullCode, () => MoveAsync(db, folder.Id, null, c[^1])).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, "", c[0]).ConfigureAwait(false);
            List<string> ids = await db.ConversationFolders.EnumerateConversationIdsAsync(Tenant, User, folder.Id).ConfigureAwait(false);
            AssertEqual(ConversationFolder.MaxConversations, ids.Count, "a full folder can still be put in another order");
            AssertEqual(c[0], ids[^1]);
            for (int i = 1; i < ConversationFolder.MaxFolders; i++) await FolderAsync(db, "F" + i).ConfigureAwait(false);
            await RefusedAsync(ConversationFolderRefusedException.TooManyCode, () => FolderAsync(db, "One more")).ConfigureAwait(false);
            await db.ConversationFolders.CreateAsync(new ConversationFolder { TenantId = Tenant, UserId = User, EmployeeId = "emp_other", Name = "Elsewhere" }).ConfigureAwait(false);
        }

        private static async Task CountsAsync(DatabaseDriver db)
        {
            ConversationFolder top = await FolderAsync(db, "Top").ConfigureAwait(false);
            ConversationFolder inner = await FolderAsync(db, "Inner", top.Id).ConfigureAwait(false);
            List<string> ids = new List<string>();
            foreach (Conversation talk in new[]
            {
                new Conversation { UnreadCount = 2 }, new Conversation { UnreadCount = 3, Pinned = true }, new Conversation { UnreadCount = 7, Archived = true, Pinned = true }
            })
            {
                talk.TenantId = Tenant;
                talk.UserId = User;
                talk.EmployeeId = Executive;
                ids.Add((await db.Conversations.CreateAsync(talk).ConfigureAwait(false)).Id);
            }

            await MoveAsync(db, inner.Id, null, ids.ToArray()).ConfigureAwait(false);
            ConversationFolder read = (await db.ConversationFolders.EnumerateAsync(Tenant, User, null).ConfigureAwait(false))[0];
            AssertEqual("0 1 2 5 1 2", String.Join(" ", read.ConversationCount, read.TotalFolders, read.TotalConversations, read.TotalUnread, read.TotalArchived, read.TotalPinned));
        }

        private static async Task LostAsync(DatabaseDriver db)
        {
            ConversationFolder folder = await FolderAsync(db, "F").ConfigureAwait(false);
            string[] c = await TalksAsync(db, 1).ConfigureAwait(false);
            await MoveAsync(db, folder.Id, null, c[0]).ConfigureAwait(false);
            AssertFalse(await db.ConversationFolders.DeleteEmptyAsync(Tenant, User, folder.Id).ConfigureAwait(false), "a folder that holds a conversation stays");
            await db.Conversations.CreateAsync(new Conversation { TenantId = Tenant, UserId = User, EmployeeId = Executive, FolderId = "cfl_gone" }).ConfigureAwait(false);
            EnumerationResult<Conversation> unfiled = await db.Conversations.EnumerateAsync(Tenant, User, new ConversationEnumerateRequest { Unfiled = true }).ConfigureAwait(false);
            AssertEqual(1L, unfiled.TotalRecords, "one outside folders");
        }

        private static Task<ConversationFolder> FolderAsync(DatabaseDriver db, string name, string? parentId = null)
        {
            return db.ConversationFolders.CreateAsync(new ConversationFolder { TenantId = Tenant, UserId = User, EmployeeId = Executive, Name = name, ParentFolderId = parentId });
        }

        private static async Task<string[]> TalksAsync(DatabaseDriver db, int count)
        {
            string[] ids = new string[count];
            for (int i = 0; i < count; i++) ids[i] = (await db.Conversations.CreateAsync(new Conversation { TenantId = Tenant, UserId = User, EmployeeId = Executive, Title = "T" + i }).ConfigureAwait(false)).Id;
            return ids;
        }

        private static Task<List<string>> MoveAsync(DatabaseDriver db, string? folderId, string? before, params string[] ids)
        {
            return db.ConversationFolders.MoveConversationsAsync(Tenant, User, ids, folderId, before);
        }

        private static Task<bool> ChangeAsync(DatabaseDriver db, ConversationFolder folder, ConversationFolderUpdateRequest change)
        {
            return db.ConversationFolders.UpdateAsync(Tenant, User, folder.Id, change);
        }

        private static Task<bool> TryNestAsync(DatabaseDriver db, ConversationFolder folder, ConversationFolder parent)
        {
            return Task.Run(async () =>
            {
                try
                {
                    return await ChangeAsync(db, folder, new ConversationFolderUpdateRequest { ParentFolderId = parent.Id }).ConfigureAwait(false);
                }
                catch (ConversationFolderRefusedException)
                {
                    return false;
                }
            });
        }

        private static async Task<string> NamesAsync(DatabaseDriver db)
        {
            return String.Join(" ", (await db.ConversationFolders.EnumerateAsync(Tenant, User, Executive).ConfigureAwait(false)).Select(f => f.Name));
        }

        private static async Task ExpectAsync(DatabaseDriver db, ConversationFolder folder, params string[] ids)
        {
            AssertEqual(String.Join(" ", ids), String.Join(" ", await db.ConversationFolders.EnumerateConversationIdsAsync(Tenant, User, folder.Id).ConfigureAwait(false)));
        }

        private static async Task RefusedAsync(string code, Func<Task> act)
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (ConversationFolderRefusedException ex)
            {
                AssertEqual(code, ex.Code);
                return;
            }

            throw new AssertionException("expected " + code);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<DatabaseDriver, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await body(testDb.Driver).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
