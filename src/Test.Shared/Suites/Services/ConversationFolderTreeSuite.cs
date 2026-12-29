namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The rules of a tree of conversation folders: order, depth, loops, damaged trees and totals.
    /// </summary>
    public sealed class ConversationFolderTreeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ConversationFolderTree";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("order_and_depth", "Folders come in tree order with their level and the number below them", TestTags.Positive, Order),
                Case("moves", "A folder does not move into itself, into its branch, or so deep that its deepest folder passes level 5", TestTags.Negative, Moves),
                Case("damaged", "Folders on a loop, without their parent, or under another executive's stand at the top, and none is lost", TestTags.Negative, Damaged),
                Case("totals", "Totals cover the whole branch", TestTags.Positive, Totals)
            };
            return new TestSuiteDescriptor(SuiteId, "Tree of conversation folders", cases);
        }

        private static void Order()
        {
            ConversationFolderTree tree = Tree(Folder("b", null, 1), Folder("a", null, 0), Folder("a2", "a", 5), Folder("a1", "a", 2), Folder("a1x", "a1", 0));
            AssertEqual("a a1 a1x a2 b", String.Join(" ", tree.Ordered.Select(f => f.Id)));
            AssertEqual("1 2 3 2 1", String.Join(" ", tree.Ordered.Select(f => f.Depth)));
            AssertEqual("3 1 0 0 0", String.Join(" ", tree.Ordered.Select(f => f.TotalFolders)));
            AssertEqual("a2 a1x a1 a", String.Join(" ", tree.BranchDeepestFirst(tree.Find("a")!).Select(f => f.Id)), "everything below a folder comes before it");
        }

        private static void Moves()
        {
            ConversationFolderTree tree = Tree(Folder("a", null, 0), Folder("b", "a", 0), Folder("c", "b", 0), Folder("p", null, 1), Folder("q", "p", 0), Folder("r", "q", 0));
            Refused(ConversationFolderRefusedException.CycleCode, () => tree.RequireMove(tree.Find("a")!, tree.Find("a")));
            Refused(ConversationFolderRefusedException.CycleCode, () => tree.RequireMove(tree.Find("a")!, tree.Find("c")));
            tree.RequireMove(tree.Find("a")!, tree.Find("q"));
            Refused(ConversationFolderRefusedException.TooDeepCode, () => tree.RequireMove(tree.Find("a")!, tree.Find("r")));
            tree.RequireMove(tree.Find("c")!, null);
            tree.RequireMove(tree.Find("c")!, tree.Find("r"));
        }

        private static void Damaged()
        {
            ConversationFolder foreign = Folder("other", null, 0);
            foreign.EmployeeId = "emp_2";
            ConversationFolderTree tree = Tree(Folder("x", "y", 0), Folder("y", "x", 0), Folder("z", "y", 0), Folder("self", "self", 0), Folder("orphan", "gone", 0), foreign, Folder("under", "other", 0));
            AssertEqual(7, tree.Ordered.Count, "all of them");
            foreach (string id in new[] { "x", "y", "self", "orphan", "other", "under" }) AssertEqual(1, tree.Find(id)!.Depth, id);
            AssertEqual("y", tree.Find("z")!.ParentFolderId, "one that hangs off a loop keeps its parent");
            AssertNull(tree.Find("x")!.ParentFolderId, "one on the loop is at the top");
        }

        private static void Totals()
        {
            ConversationFolderTree tree = Tree(Folder("a", null, 0), Folder("b", "a", 0), Folder("c", "b", 0), Folder("d", null, 1));
            tree.ApplyCounts(new[]
            {
                new ConversationFolderCount { FolderId = "a", Conversations = 1, Unread = 2 },
                new ConversationFolderCount { FolderId = "c", Conversations = 3, Unread = 4, Archived = 5, Pinned = 6 },
                new ConversationFolderCount { FolderId = "gone", Conversations = 9 }
            });
            ConversationFolder top = tree.Find("a")!;
            AssertEqual("1 4 6 5 6", String.Join(" ", top.ConversationCount, top.TotalConversations, top.TotalUnread, top.TotalArchived, top.TotalPinned));
            AssertEqual(0, tree.Find("b")!.ConversationCount, "nothing directly in b");
            AssertEqual(3, tree.Find("b")!.TotalConversations);
            AssertEqual(0, tree.Find("d")!.TotalConversations);
        }

        private static ConversationFolderTree Tree(params ConversationFolder[] folders)
        {
            return new ConversationFolderTree(folders);
        }

        private static ConversationFolder Folder(string id, string? parent, int position)
        {
            return new ConversationFolder { Id = id, EmployeeId = "emp_1", ParentFolderId = parent, Position = position, Name = id };
        }

        private static void Refused(string code, Action act)
        {
            try
            {
                act();
            }
            catch (ConversationFolderRefusedException ex)
            {
                AssertEqual(code, ex.Code);
                return;
            }

            throw new AssertionException("expected " + code);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct => { body(); return Task.CompletedTask; }, tags: new List<string> { tag });
        }
    }
}
