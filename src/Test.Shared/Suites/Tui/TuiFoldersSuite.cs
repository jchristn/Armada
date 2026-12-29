namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Models;
    using Armada.Tui.Ask;
    using Armada.Tui.Ask.Folders;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Ask;
    using Armada.Tui.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Conversation folders in the terminal's conversation list: the tree and what is read for it, the keys and their hints,
    /// the row menu, the move and delete dialogs, a refused move, live changes, several executives, the mouse, and an Admiral
    /// without folders.
    /// </summary>
    public sealed class TuiFoldersSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Tui.Folders";
        private const string MoveRoute = "/api/v1/conversations/move";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "tree", "The list shows folders with counts and unread totals, reads only what is open, and opens a folder when asked", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    AssertEqual("cfl_rel cfl_docs ath_d1 ath_r1 ath_r2 cfl_later ath_u1 ath_u2", Rows(host), "rows");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "- Release", "an open folder");
                    TuiCase.Contains(frame, "+ Later", "a closed folder");
                    TuiCase.Contains(frame, "1 (3)", "its count and unread total");
                    List<ConversationEnumerateQuery> read = fx.Ask.Stub.BodiesFor<ConversationEnumerateQuery>("POST", "/api/v1/conversations/enumerate");
                    AssertFalse(read.Any(q => q.FolderId == "cfl_later"), "a closed folder is not read");
                    AssertTrue(read.Any(q => q.Unfiled), "the conversations outside folders");
                    To(host, "cfl_later").Press("right");
                    AssertTrue(host.PumpUntil(() => Rows(host).Contains("cfl_later ath_l1", StringComparison.Ordinal)), "read when it opens: " + Rows(host));
                    AssertTrue(host.PumpUntil(() => !fx.Folders.First(f => f.Id == "cfl_later").Collapsed), "stored on the server");
                    host.Press("right");
                    AssertEqual("ath_l1", List(host).CurrentRow()?.Key, "Right steps in");
                    host.Press("left");
                    AssertEqual("cfl_later", List(host).CurrentRow()?.Key, "Left goes to the folder");
                    host.Press("left");
                    AssertTrue(host.PumpUntil(() => fx.Folders.First(f => f.Id == "cfl_later").Collapsed), "Left closes it");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "hints", "The status bar shows the folder keys only while the list has focus, and the search box says how to leave", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    To(host, "cfl_later");
                    string hints = Hints(host);
                    foreach (string text in new[] { "Enter Open", "n New conversation here", "N New folder here", "m Move to folder...", "e Rename", "Del Delete", ". Actions" }) TuiCase.Contains(hints, text, "folder row");
                    TuiCase.Contains(StatusLine(host), "N New folder here", "on the status bar at 160 columns");
                    To(host, "ath_u1");
                    TuiCase.Contains(Hints(host), "m Move to folder...", "conversation row");
                    AssertFalse(Hints(host).Contains("Alt+Up/Down", StringComparison.Ordinal), "outside folders the date decides");
                    To(host, "ath_r1");
                    TuiCase.Contains(Hints(host), "Alt+Up/Down Move", "in a folder");
                    host.Press("/");
                    AssertTrue(Hints(host).StartsWith("Esc ", StringComparison.Ordinal), "the search box: " + Hints(host));
                    AssertFalse(Hints(host).Contains("New folder", StringComparison.Ordinal), "no folder keys while typing");
                    host.Press("esc");
                    Screen(host).Scope.Focus(Screen(host).Composer);
                    AssertFalse(StatusLine(host).Contains("New folder", StringComparison.Ordinal), "no folder keys in the message box");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "menu", "The row menus hold every action of the keys", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    To(host, "cfl_later").Press(".");
                    string frame = host.Screen();
                    foreach (string text in new[] { "Folder actions for Later", "Expand Later", "New conversation here", "New folder here", "Rename", "Move to folder...", "Move up", "Move down", "Delete" }) TuiCase.Contains(frame, text, "folder menu");
                    host.Press("esc");
                    To(host, "ath_r1").Press(".");
                    frame = host.Screen();
                    foreach (string text in new[] { "Move to folder...", "Move up", "Move down", "Take out of folder", "New conversation here", "New folder here" }) TuiCase.Contains(frame, text, "conversation menu");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "step", "Alt+Down and Alt+Up move the row within its folder and keep the cursor on it", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    To(host, "ath_r1").Press("alt+down");
                    TuiCase.Contains(Rows(host), "ath_r2 ath_r1", "at once");
                    AssertTrue(host.PumpUntil(() => fx.Ids("cfl_rel") == "ath_r2 ath_r1"), "on the server");
                    AssertEqual("ath_r1", List(host).CurrentRow()?.Key, "cursor");
                    To(host, "cfl_later").Press("alt+up");
                    AssertTrue(host.PumpUntil(() => fx.Folders.First(f => f.Id == "cfl_later").Position == 0), "a folder");
                    AssertTrue(host.PumpUntil(() => Rows(host).StartsWith("cfl_later cfl_rel", StringComparison.Ordinal)), "first: " + Rows(host));
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "refused_move", "A move the server refuses is put back, and the error is shown", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    fx.Refuse = HttpStatusCode.Conflict;
                    string before = Rows(host);
                    To(host, "ath_r1").Press("alt+down");
                    AssertTrue(host.WaitForText("The conversations could not be moved."), "error\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "The server says no.", "why");
                    AssertEqual(before, Rows(host), "as it was");
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "move_dialog", "m offers no folder and the paths, moves a conversation, and says where it went", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    To(host, "ath_u1").Press("m");
                    string frame = host.Screen();
                    foreach (string text in new[] { "No folder", "Release / Docs", "Later", "New folder" }) TuiCase.Contains(frame, text, "choices");
                    host.Type("Docs").Press("enter");
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Moved to Release / Docs."), "toast\n" + host.Screen());
                    AssertEqual("ath_u1 ath_d1", fx.Ids("cfl_docs"), "at the top of the folder");
                    AssertTrue(host.PumpUntil(() => Rows(host).Contains("cfl_docs ath_u1 ath_d1", StringComparison.Ordinal)), "shown: " + Rows(host));
                    To(host, "ath_u1").Press("m").Type("No folder").Press("enter");
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Taken out of the folder."), "out");
                    ConversationMoveRequest sent = fx.Ask.Stub.LastBody<ConversationMoveRequest>("POST", MoveRoute);
                    AssertTrue(sent.FolderIdSpecified && sent.FolderId == null, "says no folder");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "create_and_rename", "N makes a folder in the folder at the cursor, and e renames it in place", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    To(host, "cfl_later").Press("N");
                    AssertTrue(host.WaitForText("Folder name"), "form\n" + host.Screen());
                    host.Type("Ideas").Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => List(host).CurrentRow()?.Key == "cfl_new"), "the cursor is on it: " + Rows(host));
                    AssertEqual("cfl_later", fx.Folders.First(f => f.Id == "cfl_new").ParentFolderId, "in the folder at the cursor");
                    host.Press("e").Press("ctrl+u").Type("Plans").Press("enter");
                    AssertTrue(host.PumpUntil(() => fx.Folders.First(f => f.Id == "cfl_new").Name == "Plans"), "renamed");
                    AssertTrue(host.WaitForText("Plans"), "shown");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "new_conversation", "n on a folder starts a conversation that is made in it", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    To(host, "cfl_docs").Press("n");
                    AssertTrue(host.WaitForText("New conversation  (Release / Docs)"), "the header says where\n" + host.Screen());
                    AssertTrue(ReferenceEquals(Screen(host).Scope.Focused, Screen(host).Composer), "the message box has the focus");
                    host.Type("Hello").Press("enter");
                    AssertTrue(host.PumpUntil(() => fx.Ask.Stub.CountFor("POST", "/api/v1/conversations") == 1), "created");
                    ConversationCreateRequest sent = fx.Ask.Stub.LastBody<ConversationCreateRequest>("POST", "/api/v1/conversations");
                    AssertEqual("cfl_docs emp_1", sent.FolderId + " " + sent.EmployeeId, "in the folder, with its executive");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "delete_dialog", "The delete dialog states the counts, preselects Cancel, and offers to keep the conversations", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                fx.Ask.Threads.First(t => t.Id == "ath_d1").Pinned = true;
                using (TuiTestHost host = Open(fx))
                {
                    To(host, "cfl_rel").Press("del");
                    FolderDeleteDialog dialog = (FolderDeleteDialog)host.App.Modals.Top!;
                    AssertEqual("Delete the folder \"Release\"? This deletes 3 conversations and 1 subfolders in it. 1 of the conversations are pinned. There is no undo. Keep the conversations to move everything in the folder up one level instead.", dialog.Message, "text");
                    foreach (string text in new[] { "[ Delete everything ]", "[ Keep the conversations ]", "[ Cancel ]" }) TuiCase.Contains(host.Screen(), text, "choices");
                    host.Press("enter");
                    AssertFalse(host.App.Modals.IsActive, "Enter cancels");
                    AssertEqual(0, fx.Ask.Stub.CountFor("DELETE", "/api/v1/conversation-folders/cfl_rel"), "nothing deleted");
                    host.Press("del").Press("k");
                    AssertTrue(host.PumpUntil(() => fx.Ask.Stub.CountFor("DELETE", "/api/v1/conversation-folders/cfl_rel") == 1 && !host.App.Modals.IsActive), "kept");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "delete_partly", "A long delete shows its progress, and what could not be deleted is said", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                int calls = 0;
                using (System.Threading.ManualResetEventSlim hold = new System.Threading.ManualResetEventSlim(false))
                using (TuiTestHost host = Open(fx))
                {
                    fx.Ask.Stub.On("DELETE", "/api/v1/conversation-folders/cfl_rel", body =>
                    {
                        calls++;
                        if (calls == 1) return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Complete\":false,\"DeletedConversations\":1000,\"RemainingConversations\":2}");
                        hold.Wait(5000);
                        return StubHttpHandler.Response(HttpStatusCode.OK, "{\"Complete\":false,\"RemainingConversations\":2}");
                    });
                    To(host, "cfl_rel").Press("del").Press("d");
                    AssertTrue(host.WaitForText("Deleted 1000 conversations, 2 left."), "progress\n" + host.Screen());
                    host.Press("esc");
                    AssertTrue(host.App.Modals.IsActive, "it cannot be closed while it runs");
                    hold.Set();
                    AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FolderDeleteDialog d && d.Message.StartsWith("Not everything went: 2 conversations", StringComparison.Ordinal)), "partial\n" + host.Screen());
                    host.Press("enter");
                    AssertFalse(host.App.Modals.IsActive, "closed");
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "delete_open_conversation", "Deleting the folder of the open conversation starts a new one", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx, "/conversations/ath_d1"))
                {
                    host.PumpUntil(() => host.Tui.Ask.Conversation.Thread != null);
                    To(host, "cfl_docs").Press("del").Press("d");
                    AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.ConversationId == null), "left");
                    AssertTrue(host.PumpUntil(() => !Rows(host).Contains("cfl_docs", StringComparison.Ordinal)), "gone: " + Rows(host));
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "events", "A folder change elsewhere is read once for a burst, and a conversation filed elsewhere moves", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    host.Tui.Ask.Folders.ReloadDelayMs = 100;
                    fx.Folders[0].Name = "Launch";
                    int before = fx.Ask.Stub.CountFor("POST", "/api/v1/conversation-folders/enumerate");
                    for (int i = 0; i < 5; i++) host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.folders.changed", new ConversationFoldersChangedEvent { EmployeeId = "emp_1" }));
                    AssertTrue(host.WaitForText("Launch"), "read again");
                    AssertEqual(before + 1, fx.Ask.Stub.CountFor("POST", "/api/v1/conversation-folders/enumerate"), "once");
                    Conversation filed = AskFixtures.Thread("ath_u1", "Loose end");
                    filed.EmployeeId = "emp_1";
                    filed.FolderId = "cfl_docs";
                    filed.FolderPosition = 5;
                    host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.changed", new ConversationChangedEvent { ConversationId = "ath_u1", Conversation = filed }));
                    AssertTrue(host.PumpUntil(() => Rows(host).Contains("ath_d1 ath_u1", StringComparison.Ordinal)), "moved: " + Rows(host));
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "load_more", "A folder and the conversations outside have a Load more of their own", () =>
            {
                FolderFixtures fx = new FolderFixtures { PageSize = 1 };
                using (TuiTestHost host = Open(fx, "/executives", 5))
                {
                    AssertTrue(host.PumpUntil(() => Rows(host) == "cfl_rel cfl_docs ath_d1 ath_r1 more:cfl_rel cfl_later ath_u1 more:"), "rows: " + Rows(host));
                    To(host, "more:cfl_rel").Press("enter");
                    AssertTrue(host.PumpUntil(() => Rows(host).Contains("ath_r1 ath_r2 cfl_later", StringComparison.Ordinal)), "the folder: " + Rows(host));
                    TuiCase.Contains(Rows(host), "ath_u1 more:", "the others wait");
                    host.Press("end");
                    AssertTrue(host.PumpUntil(() => Rows(host).EndsWith("ath_u1 ath_u2", StringComparison.Ordinal)), "outside: " + Rows(host));
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "search", "A search is one flat list with the folder of each result, without the tree's keys", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    host.Tui.Ask.SearchDebounceMs = 0;
                    Screen(host).Scope.Focus(List(host));
                    host.Press("/").Type("docs").Press("enter");
                    AssertTrue(host.PumpUntil(() => Rows(host) == "ath_d1"), "flat: " + Rows(host));
                    TuiCase.Contains(host.Screen(), "Release / Docs", "its folder");
                    AssertFalse(Hints(host).Contains("New folder", StringComparison.Ordinal), "no tree: " + Hints(host));
                    TuiCase.Contains(Hints(host), "m Move to folder...", "it can still be filed");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "older_admiral", "An Admiral without folders gets the flat list and no folder keys", () =>
            {
                AskFixtures ask = new AskFixtures();
                ask.AddThread(AskFixtures.Thread("ath_1", "One"));
                using (TuiTestHost host = TuiCase.SignedIn(160, 45, "/executives", ask.Stub))
                {
                    AssertTrue(host.PumpUntil(() => host.Tui.Ask.Threads.Count == 1), "list");
                    To(host, "ath_1");
                    AssertFalse(Hints(host).Contains("folder", StringComparison.OrdinalIgnoreCase), "hints: " + Hints(host));
                    host.Press("N").Press("m");
                    AssertFalse(host.App.Modals.IsActive, "the keys do nothing");
                    host.Press(".");
                    AssertFalse(host.Screen().Contains("folder", StringComparison.OrdinalIgnoreCase), "menu\n" + host.Screen());
                    AssertFalse(ask.Stub.BodiesFor<ConversationEnumerateQuery>("POST", "/api/v1/conversations/enumerate").Any(q => q.Unfiled), "it does not know the filter");
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "several_executives", "With all executives shown, folders stand under the name of theirs", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                fx.Folders.Add(new ConversationFolder { Id = "cfl_ops", EmployeeId = "emp_2", Name = "Outages", Collapsed = true });
                fx.Ask.Stub.Json("POST", "/api/v1/executives/enumerate", "{\"Success\":true,\"TotalRecords\":2,\"Objects\":[{\"Id\":\"emp_1\",\"Name\":\"Product\"},{\"Id\":\"emp_2\",\"Name\":\"Operations\"}]}");
                using (TuiTestHost host = Open(fx))
                {
                    AssertTrue(host.PumpUntil(() => Rows(host).Contains("heading:emp_2 cfl_ops", StringComparison.Ordinal)), "rows: " + Rows(host));
                    TuiCase.Contains(Rows(host), "heading: ath_u1", "the ones outside");
                    To(host, "ath_u1").Press("m");
                    PickerModal<string> picker = (PickerModal<string>)host.App.Modals.Top!;
                    AssertTrue(picker.List.Visible.Any(o => o.Value == "cfl_rel"), "the folders of its executive");
                    AssertFalse(picker.List.Visible.Any(o => o.Value == "cfl_ops"), "and no others");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "mouse", "A click toggles a folder and opens a conversation, [.] opens the menu, and a drag files and takes out", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = Open(fx))
                {
                    host.StartApp();
                    Click(host, "+ Later");
                    AssertTrue(host.PumpUntil(() => Rows(host).Contains("ath_l1", StringComparison.Ordinal)), "opened: " + Rows(host));
                    Drag(host, "Loose end", "Docs");
                    AssertTrue(host.PumpUntil(() => fx.Ids("cfl_docs") == "ath_u1 ath_d1"), "into: " + fx.Ids("cfl_docs"));
                    Settle(host);
                    Drag(host, "Second cut", "First cut");
                    AssertTrue(host.PumpUntil(() => fx.Ids("cfl_rel") == "ath_r2 ath_r1"), "in front of: " + fx.Ids("cfl_rel"));
                    Settle(host);
                    Drag(host, "Some day", "Other end");
                    AssertTrue(host.PumpUntil(() => fx.Ids("cfl_later") == ""), "out");
                    Settle(host);
                    Drag(host, "- Release", "Docs");
                    AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Warning, "A folder cannot go into itself or into a folder inside it.")), "refused, and why");
                    To(host, "cfl_later");
                    Click(host, "[.]");
                    TuiCase.Contains(host.Screen(), "Folder actions for Later", "menu");
                    host.Press("esc");
                    Click(host, "Other end");
                    AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.ConversationId == "ath_u2"), "opened a conversation");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "narrow", "At 80 columns the overlay shows the tree, and the open conversation's closed folder is marked", () =>
            {
                FolderFixtures fx = new FolderFixtures();
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/conversations/ath_l1", fx.Ask.Stub))
                {
                    host.PumpUntil(() => Rows(host).EndsWith("ath_u2", StringComparison.Ordinal) && host.Tui.Ask.Conversation.Thread != null);
                    host.Screen();
                    host.Press("ctrl+t");
                    TuiCase.Contains(host.Screen(), ">+ Later", "marked with a sign");
                    AssertEqual("cfl_later", List(host).CurrentRow()?.Key, "the cursor starts there");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI: conversation folders", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TuiTestHost Open(FolderFixtures fx, string route = "/executives", int rows = 8)
        {
            TuiTestHost host = TuiCase.SignedIn(160, 45, route, fx.Ask.Stub);
            if (!host.PumpUntil(() => Rows(host).Contains("ath_d1", StringComparison.Ordinal) && Rows(host).Contains("ath_r1", StringComparison.Ordinal) && Rows(host).Split(' ').Length >= rows))
                throw new AssertionException("The list was not read: " + Rows(host));
            Settle(host);
            Screen(host).Scope.Focus(List(host));
            return host;
        }

        private static AskScreen Screen(TuiTestHost host)
        {
            return (AskScreen)host.Tui.Shell.Screen!;
        }

        private static AskThreadListView List(TuiTestHost host)
        {
            return Screen(host).ThreadList;
        }

        private static string Rows(TuiTestHost host)
        {
            return String.Join(" ", host.Tui.Ask.Folders.Rows().Select(r => r.Key));
        }

        private static string Hints(TuiTestHost host)
        {
            host.Pump();
            return String.Join("  ", Screen(host).Hints.Select(h => h.Key + " " + h.Value.Split('|')[0]));
        }

        private static string StatusLine(TuiTestHost host)
        {
            return host.Screen().TrimEnd('\n').Split('\n').Last();
        }

        private static void Settle(TuiTestHost host)
        {
            host.SettleRequests();
        }

        private static TuiTestHost To(TuiTestHost host, string key)
        {
            Screen(host).Scope.Focus(List(host));
            host.Press("home");
            for (int i = 0; i < 40 && List(host).CurrentRow()?.Key != key; i++) host.Press("down");
            AssertEqual(key, List(host).CurrentRow()?.Key, "cursor");
            return host;
        }

        // The cell where a text of the list starts.
        private static void Find(TuiTestHost host, string text, out int x, out int y)
        {
            string frame = host.Screen();
            string[] lines = frame.Split('\n');
            for (y = 3; y < lines.Length; y++)
            {
                x = lines[y].IndexOf(text, StringComparison.Ordinal);
                if (x >= 0 && x < 60) return;
            }

            throw new AssertionException("\"" + text + "\" is not in the list:\n" + frame);
        }

        private static void Click(TuiTestHost host, string text)
        {
            Find(host, text, out int x, out int y);
            host.Click(x, y);
        }

        private static void Drag(TuiTestHost host, string from, string to)
        {
            Find(host, from, out int x0, out int y0);
            Find(host, to, out int x1, out int y1);
            host.App.RenderOnce();
            host.Backend.FeedDrag(x0, y0, x1, y1);
            host.Pump();
        }

        #endregion
    }
}
