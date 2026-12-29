namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Tui.Ask.Folders;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <see cref="ConversationFolderLogic"/>, with the cases of the dashboard's <c>lib/conversationFolders.test.ts</c>: rows,
    /// drops, steps, live changes, paths and the repeated delete. The sample is a &gt; (a1, a2), b; a holds x y z, a1 holds p,
    /// and u v stand outside.
    /// </summary>
    public sealed class TuiFolderLogicSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Tui.FolderLogic";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "rows_order", "Subfolders stand above conversations, and folders above what is outside them", () =>
            {
                List<FolderListRow> rows = ConversationFolderLogic.BuildRows(Sample());
                AssertEqual("a@1 a1@2 p@3 a2@2 loading:a2@3 x@2 y@2 z@2 b@1 loading:b@2 u@1 v@1", String.Join(" ", rows.Select(r => r.Key + "@" + r.Depth)), "rows");
            }));

            cases.Add(TuiCase.Sync(Suite, "rows_closed", "A closed folder hides what is in it, unless it is open for now", () =>
            {
                FolderList list = Sample();
                list = list.WithFolders(list.Folders.Select(f => { if (f.Id == "a") f.Collapsed = true; return f; }));
                AssertEqual("a b loading:b u v", Keys(ConversationFolderLogic.BuildRows(list)), "closed");
                AssertTrue(ConversationFolderLogic.BuildRows(list, new HashSet<string> { "a" }).Any(r => r.Key == "x"), "open for now");
                AssertEqual("a", ConversationFolderLogic.VisibleFolderOf(list.Folders, "a1")?.Id, "the outermost closed folder");
                AssertNull(ConversationFolderLogic.VisibleFolderOf(Sample().Folders, "a1"), "its row is on screen");
            }));

            cases.Add(TuiCase.Sync(Suite, "rows_empty_and_more", "A folder says when it is empty and when there is more of it", () =>
            {
                FolderList list = Sample().WithPart("b", new ConversationPart());
                list = list.WithPart("a", new ConversationPart(list.Part("a")!.Items, true));
                List<string> keys = ConversationFolderLogic.BuildRows(list).Select(r => r.Key).ToList();
                AssertTrue(keys.Contains("empty:b"), "empty");
                AssertEqual(keys.IndexOf("z") + 1, keys.IndexOf("more:a"), "more below the last");
            }));

            cases.Add(TuiCase.Sync(Suite, "rows_lost_parent", "A folder whose parent is not there stands at the top", () =>
            {
                AssertEqual("lost a", String.Join(" ", ConversationFolderLogic.TreeOrder(new List<ConversationFolder> { Folder("lost", "gone"), Folder("a", null, 1) }).Select(f => f.Id)), "order");
            }));

            cases.Add(TuiCase.Sync(Suite, "rows_of_several_executives", "With several executives, folders stand under the name of theirs", () =>
            {
                ConversationFolder other = Folder("other", null, 0);
                other.EmployeeId = "emp_2";
                FolderList list = Sample().WithPart("other", new ConversationPart());
                list = list.WithFolders(list.Folders.Append(other));
                List<FolderListRow> rows = ConversationFolderLogic.BuildRows(list, null, new List<string> { "emp_2", "emp_1" });
                AssertEqual("heading:emp_2 other empty:other heading:emp_1 a a1 p a2 loading:a2 x y z b loading:b heading: u v", Keys(rows), "rows");
                AssertFalse(rows[0].Selectable, "a heading is not a stop of the cursor");
            }));

            cases.Add(TuiCase.Sync(Suite, "drop_into", "Conversations go to the top of a folder", () =>
            {
                FolderList list = Drop(Sample(), Talks("v"), To(FolderDropTargetKindEnum.Into, "a"));
                AssertEqual("v x y z", Ids(list, "a"), "folder");
                AssertEqual("u", Ids(list, ""), "outside");
                AssertEqual(5, list.Folders.First(f => f.Id == "a").TotalConversations, "count");
            }));

            cases.Add(TuiCase.Sync(Suite, "drop_before", "Conversations go exactly in front of a row, also when several move", () =>
            {
                ConversationMoveRequest request = ConversationFolderLogic.PlanDrop(Sample(), Talks("u", "v"), Before("a", "z")).Move!.Conversations!;
                AssertEqual("u v a z", String.Join(" ", request.ConversationIds) + " " + request.FolderId + " " + request.BeforeConversationId, "request");
                AssertEqual("z x y", Ids(Drop(Sample(), Talks("z"), Before("a", "x")), "a"), "first");
                AssertEqual("y x z", Ids(Drop(Sample(), Talks("y", "x"), Before("a", "y")), "a"), "onto itself");
                AssertEqual("y z x", Ids(Drop(Sample(), Talks("x"), To(FolderDropTargetKindEnum.EndOfFolder, "a")), "a"), "end");
            }));

            cases.Add(TuiCase.Sync(Suite, "drop_out", "A conversation leaves its folder and takes its place by date", () =>
            {
                FolderList list = Sample();
                ConversationFolderLogic.FindConversation(list, "x")!.LastMessageUtc = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc);
                AssertEqual("u x v", Ids(Drop(list, Talks("x"), To(FolderDropTargetKindEnum.Unfiled)), ""), "by date");
                ConversationMoveRequest request = ConversationFolderLogic.PlanDrop(list, Talks("x"), To(FolderDropTargetKindEnum.Unfiled)).Move!.Conversations!;
                AssertTrue(request.FolderIdSpecified && request.FolderId == null && request.BeforeConversationId == null, "no folder, said so");
            }));

            cases.Add(TuiCase.Sync(Suite, "drop_refused", "A drop that changes nothing, or is with another executive, is refused", () =>
            {
                AssertEqual(FolderDropRefusalEnum.Nothing, Refusal(Sample(), Talks("x"), Before("a", "y")), "where it stands");
                AssertEqual(FolderDropRefusalEnum.Nothing, Refusal(Sample(), Talks("x"), Before("a", "x")), "itself");
                AssertEqual(FolderDropRefusalEnum.Nothing, Refusal(Sample(), Talks("u"), To(FolderDropTargetKindEnum.Unfiled)), "already outside");
                AssertEqual(FolderDropRefusalEnum.Nothing, Refusal(Sample(), Talks("u"), To(FolderDropTargetKindEnum.BeforeFolder, "a")), "between folders");
                ConversationFolder other = Folder("other", null, 9);
                other.EmployeeId = "emp_2";
                FolderList list = Sample();
                AssertEqual(FolderDropRefusalEnum.OtherExecutive, Refusal(list.WithFolders(list.Folders.Append(other)), Talks("u"), To(FolderDropTargetKindEnum.Into, "other")), "another executive");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "drop_unknown", "A conversation that is not read yet can be moved into a folder that is", () =>
            {
                AssertNotNull(ConversationFolderLogic.PlanDrop(Sample(), Talks("far"), To(FolderDropTargetKindEnum.Into, "a")).Move, "the list looks the same after it, and it still moves");
            }));

            cases.Add(TuiCase.Sync(Suite, "drop_counts", "The counts of the branch stay right", () =>
            {
                FolderList list = Sample();
                Conversation u = ConversationFolderLogic.FindConversation(list, "u")!;
                u.UnreadCount = 4;
                u.Pinned = true;
                FolderList after = Drop(list, Talks("u"), To(FolderDropTargetKindEnum.Into, "a1"));
                ConversationFolder a = after.Folders[0];
                ConversationFolder a1 = after.Folders[1];
                AssertEqual("3 5 4 1", a.ConversationCount + " " + a.TotalConversations + " " + a.TotalUnread + " " + a.TotalPinned, "around");
                AssertEqual("2 2 4", a1.ConversationCount + " " + a1.TotalConversations + " " + a1.TotalUnread, "itself");
                AssertEqual(4, list.Folders[0].TotalConversations, "the list before is as it was");
            }));

            cases.Add(TuiCase.Sync(Suite, "folder_into", "A folder becomes the first subfolder of a folder", () =>
            {
                FolderMove move = ConversationFolderLogic.PlanDrop(Sample(), Dir("b"), To(FolderDropTargetKindEnum.Into, "a")).Move!;
                AssertEqual("b a a1", move.FolderId + " " + move.Folder!.ParentFolderId + " " + move.Folder.BeforeFolderId, "request");
                AssertEqual("a1 b2 a12 a22", Names(ConversationFolderLogic.ApplyMove(Sample(), move)), "tree");
            }));

            cases.Add(TuiCase.Sync(Suite, "folder_between", "A folder goes between two folders, at their level, or out of all folders", () =>
            {
                AssertEqual("a1 a12 b2 a22", Names(Drop(Sample(), Dir("b"), To(FolderDropTargetKindEnum.BeforeFolder, "a2"))), "between");
                AssertEqual("a21 a1 a12 b1", Names(Drop(Sample(), Dir("a2"), To(FolderDropTargetKindEnum.BeforeFolder, "a"))), "up a level");
                AssertEqual("a1 a22 b1 a11", Names(Drop(Sample(), Dir("a1"), To(FolderDropTargetKindEnum.Unfiled))), "out");
                AssertEqual("b1 a1 a12 a22", Names(Drop(Sample(), Dir("a"), To(FolderDropTargetKindEnum.LastFolder))), "last");
            }));

            cases.Add(TuiCase.Sync(Suite, "folder_refused", "A folder is not accepted in itself, in its branch, where it stands, or too deep", () =>
            {
                AssertEqual(FolderDropRefusalEnum.OwnBranch, Refusal(Sample(), Dir("a"), To(FolderDropTargetKindEnum.Into, "a")), "itself");
                AssertEqual(FolderDropRefusalEnum.OwnBranch, Refusal(Sample(), Dir("a"), To(FolderDropTargetKindEnum.BeforeFolder, "a1")), "its branch");
                AssertEqual(FolderDropRefusalEnum.Nothing, Refusal(Sample(), Dir("a"), To(FolderDropTargetKindEnum.BeforeFolder, "b")), "where it stands");
                FolderList list = Sample();
                list = list.WithFolders(ConversationFolderLogic.TreeOrder(list.Folders.Concat(new[] { Folder("c", "b"), Folder("d", "c"), Folder("e", "d") }).ToList()));
                AssertNotNull(ConversationFolderLogic.PlanDrop(list, Dir("a"), To(FolderDropTargetKindEnum.Into, "d")).Move, "five levels");
                AssertEqual(FolderDropRefusalEnum.TooDeep, Refusal(list, Dir("a"), To(FolderDropTargetKindEnum.Into, "e")), "six levels");
                AssertEqual("B|B / C|B / C / D", String.Join("|", ConversationFolderLogic.FolderChoices(list, Dir("a")).Where(c => c.Refused == null).Select(c => c.Path)), "choices");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "step", "One step stays in the folder and stops at its ends", () =>
            {
                FolderList list = Sample();
                AssertEqual("x z y", Ids(Step(list, Talks("z"), true), "a"), "up");
                AssertEqual("y x z", Ids(Step(list, Talks("x"), false), "a"), "down");
                AssertNull(ConversationFolderLogic.PlanStep(list, Talks("x"), true), "first");
                AssertNull(ConversationFolderLogic.PlanStep(list, Talks("z"), false), "last");
                AssertNull(ConversationFolderLogic.PlanStep(list, Talks("u"), false), "outside folders the date decides");
                AssertEqual("b1 a1 a12 a22", Names(Step(list, Dir("a"), false)), "folder down");
                AssertNull(ConversationFolderLogic.PlanStep(list, Dir("a2"), false), "last folder");
            }));

            cases.Add(TuiCase.Sync(Suite, "step_with_more", "The last row that is read is not called the end of the folder", () =>
            {
                FolderList list = Sample();
                list = list.WithPart("a", new ConversationPart(list.Part("a")!.Items, true));
                AssertNull(ConversationFolderLogic.PlanStep(list, Talks("y"), false), "its place is not known");
                AssertNotNull(ConversationFolderLogic.PlanStep(list, Talks("x"), false), "known");
            }));

            cases.Add(TuiCase.Sync(Suite, "changed_moves", "A changed conversation goes to its folder and its place, or out of its folder", () =>
            {
                FolderList list = ConversationFolderLogic.ApplyConversation(Sample(), Talk("u", "a", 1), false);
                AssertEqual("v", Ids(list, ""), "left");
                AssertEqual("x y u z", Ids(list, "a"), "in its place");
                list = ConversationFolderLogic.ApplyConversation(Sample(), Talk("x"), false);
                AssertEqual("y z", Ids(list, "a"), "a change without a folder takes it out");
                AssertTrue(Ids(list, "").Split(' ').Contains("x"), "outside");
            }));

            cases.Add(TuiCase.Sync(Suite, "changed_filters", "An archived one leaves, another executive's is ignored, and an unread folder is left alone", () =>
            {
                Conversation archived = Talk("x", "a");
                archived.Archived = true;
                AssertEqual("y z", Ids(ConversationFolderLogic.ApplyConversation(Sample(), archived, false), "a"), "archived");
                FolderList list = Sample();
                Conversation other = Talk("new");
                other.EmployeeId = "emp_2";
                AssertTrue(ReferenceEquals(list, ConversationFolderLogic.ApplyConversation(list, other, false, null, "emp_1")), "another executive");
                AssertNull(ConversationFolderLogic.ApplyConversation(list, Talk("new", "b"), false).Part("b"), "not read");
                AssertEqual("y z", Ids(ConversationFolderLogic.RemoveConversations(list, new[] { "x", "u" }), "a"), "removed");
            }));

            cases.Add(TuiCase.Sync(Suite, "changed_lost_folder", "A conversation whose folder is gone stands outside folders", () =>
            {
                AssertTrue(Ids(ConversationFolderLogic.ApplyConversation(Sample(), Talk("q", "gone"), false), "").Split(' ').Contains("q"), "kept");
            }));

            cases.Add(TuiCase.Sync(Suite, "without_folders", "A 404 of the folder list means an Admiral without folders; another error does not", () =>
            {
                AssertTrue(ConversationFolderLogic.IsWithoutFolders(Failure(404)), "404");
                AssertFalse(ConversationFolderLogic.IsWithoutFolders(Failure(0)), "offline");
            }));

            cases.Add(TuiCase.Sync(Suite, "path", "The path of a folder names the ones around it", () =>
            {
                AssertEqual("A / A1", ConversationFolderLogic.FolderPath(Sample().Folders, "a1"), "path");
                AssertEqual("", ConversationFolderLogic.FolderPath(Sample().Folders, null), "none");
            }));

            cases.Add(TuiCase.Async(Suite, "delete_repeats", "A delete is repeated until the folder is gone, and stops when nothing more goes", async () =>
            {
                Queue<ConversationFolderDeleteResult> answers = new Queue<ConversationFolderDeleteResult>(new[]
                {
                    new ConversationFolderDeleteResult { Complete = false, DeletedFolders = 1, DeletedConversations = 1000, RemainingConversations = 5 },
                    new ConversationFolderDeleteResult { Complete = true, DeletedFolders = 1, DeletedConversations = 5 }
                });
                List<string> seen = new List<string>();
                ConversationFolderDeleteResult done = await ConversationFolderLogic.DeleteWholeFolderAsync(() => Task.FromResult<ConversationFolderDeleteResult?>(answers.Dequeue()), (deleted, left) => seen.Add(deleted + "/" + left)).ConfigureAwait(false);
                AssertEqual("True 2 1005", done.Complete + " " + done.DeletedFolders + " " + done.DeletedConversations, "all of it");
                AssertEqual("1000/5", String.Join(" ", seen), "progress");
                int calls = 0;
                ConversationFolderDeleteResult stuck = await ConversationFolderLogic.DeleteWholeFolderAsync(() =>
                {
                    calls++;
                    return Task.FromResult<ConversationFolderDeleteResult?>(new ConversationFolderDeleteResult { Complete = false, RemainingConversations = 1 });
                }).ConfigureAwait(false);
                AssertEqual(1, calls, "asked once");
                AssertFalse(stuck.Complete, "said so");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI: rules of conversation folders", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static ConversationFolder Folder(string id, string? parentId = null, int position = 0)
        {
            return new ConversationFolder { Id = id, EmployeeId = "emp_1", ParentFolderId = parentId, Name = id.ToUpperInvariant(), Position = position };
        }

        private static Conversation Talk(string id, string? folderId = null, int position = 0)
        {
            return new Conversation { Id = id, Title = id, EmployeeId = "emp_1", FolderId = folderId, FolderPosition = position };
        }

        private static FolderList Sample()
        {
            ConversationFolder a = Folder("a");
            a.TotalConversations = 4;
            a.ConversationCount = 3;
            ConversationFolder a1 = Folder("a1", "a");
            a1.TotalConversations = 1;
            a1.ConversationCount = 1;
            Conversation u = Talk("u");
            u.LastMessageUtc = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
            Conversation v = Talk("v");
            v.LastMessageUtc = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
            return new FolderList(ConversationFolderLogic.TreeOrder(new List<ConversationFolder> { a, Folder("b", null, 1), a1, Folder("a2", "a", 1) }))
                .WithPart("", new ConversationPart(new List<Conversation> { u, v }))
                .WithPart("a", new ConversationPart(new List<Conversation> { Talk("x", "a", 0), Talk("y", "a", 1), Talk("z", "a", 2) }))
                .WithPart("a1", new ConversationPart(new List<Conversation> { Talk("p", "a1") }));
        }

        private static FolderDragItem Talks(params string[] ids)
        {
            return FolderDragItem.OfConversations(ids);
        }

        private static FolderDragItem Dir(string id)
        {
            return FolderDragItem.OfFolder(id);
        }

        private static FolderDropTarget To(FolderDropTargetKindEnum kind, string? folderId = null)
        {
            return new FolderDropTarget(kind, folderId);
        }

        private static FolderDropTarget Before(string folderId, string conversationId)
        {
            return new FolderDropTarget(FolderDropTargetKindEnum.BeforeConversation, folderId, conversationId);
        }

        private static FolderDropRefusalEnum? Refusal(FolderList list, FolderDragItem item, FolderDropTarget target)
        {
            return ConversationFolderLogic.PlanDrop(list, item, target).Refused;
        }

        private static FolderList Drop(FolderList list, FolderDragItem item, FolderDropTarget target)
        {
            FolderDropPlan plan = ConversationFolderLogic.PlanDrop(list, item, target);
            return ConversationFolderLogic.ApplyMove(list, plan.Move ?? throw new AssertionException("refused: " + plan.Refused));
        }

        private static FolderList Step(FolderList list, FolderDragItem item, bool up)
        {
            return ConversationFolderLogic.ApplyMove(list, ConversationFolderLogic.PlanStep(list, item, up) ?? throw new AssertionException("no step"));
        }

        private static string Ids(FolderList list, string key)
        {
            return String.Join(" ", list.Part(key)!.Items.Select(c => c.Id));
        }

        private static string Keys(List<FolderListRow> rows)
        {
            return String.Join(" ", rows.Select(r => r.Key));
        }

        private static string Names(FolderList list)
        {
            return String.Join(" ", list.Folders.Select(f => f.Id + f.Depth));
        }

        private static ArmadaApiException Failure(int status)
        {
            return new ArmadaApiException("No", status, null, null, null, "POST", "/api/v1/conversation-folders/enumerate", null, null);
        }

        #endregion
    }
}
