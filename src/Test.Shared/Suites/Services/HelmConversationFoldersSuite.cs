namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <c>armada executive folders</c>, and the folder options of <c>executive conversations</c> and <c>executive say</c>: what
    /// they send, how a folder is named, and what a delete says before and after.
    /// </summary>
    public sealed class HelmConversationFoldersSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HelmConversationFolders";
        private const string FolderRoute = "/api/v1/conversation-folders";
        private const string LongId = "cfl_abcdefghijklmnopqrst";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("list_tree", "folders list prints the tree with counts and whole ids at 80 columns, or JSON", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, true, "folders", "list", "Product").ConfigureAwait(false);
                AssertContains("Release 2.1", run.Output);
                AssertContains("  Docs", run.Output, "indented");
                AssertContains(LongId, run.Output, "whole id");
                AssertTrue(run.Output.Split('\n').All(l => l.TrimEnd().Length <= 80), run.Output);
                AssertEqual("emp_product", ArmadaJson.Deserialize<ConversationFolderEnumerateRequest>(Last(stub, "POST", FolderRoute + "/enumerate"))!.EmployeeId, "of the executive");
                run = await RunAsync(stub, true, "folders", "list", "Product", "--json").ConfigureAwait(false);
                AssertEqual(4, ArmadaJson.Deserialize<EnumerationResult<ConversationFolder>>(run.StandardOutput)!.Objects.Count, "JSON");
            }));

            cases.Add(CaseAsync("create", "folders create makes a folder in a parent named by its path", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["POST " + FolderRoute] = Json(Folder("cfl_new", "Notes", "cfl_docs"));
                HelmCliRun run = await RunAsync(stub, true, "folders", "create", "Product", "Notes", "--parent", "Release 2.1/Docs").ConfigureAwait(false);
                AssertContains("Release 2.1 / Docs / Notes", run.Output);
                ConversationFolderCreateRequest sent = ArmadaJson.Deserialize<ConversationFolderCreateRequest>(Last(stub, "POST", FolderRoute))!;
                AssertEqual("emp_product Notes cfl_docs", sent.EmployeeId + " " + sent.Name + " " + sent.ParentFolderId, "request");
            }));

            cases.Add(CaseAsync("ambiguous", "A path that fits several folders is refused with their ids, and one that fits none says where to look", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, false, "folders", "delete", "Product", "Twice", "--yes").ConfigureAwait(false);
                AssertContains("cfl_twice", run.StandardError + run.Output);
                AssertContains(LongId, run.StandardError + run.Output);
                run = await RunAsync(stub, false, "folders", "delete", "Product", "Docs", "--yes").ConfigureAwait(false);
                AssertContains("executive folders list", Flat(run.StandardError + run.Output));
                AssertFalse(stub.Requests().Any(r => r.Method == "DELETE"), "nothing deleted");
            }));

            cases.Add(CaseAsync("update", "folders update sends only what changes, and --before moves to where that folder is", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["PUT " + FolderRoute + "/cfl_docs"] = Json(Folder("cfl_docs", "Docs", null));
                await RunAsync(stub, true, "folders", "update", "Product", "release 2.1 / docs", "--name", "Papers", "--collapse").ConfigureAwait(false);
                ConversationFolderUpdateRequest sent = Update(stub);
                AssertEqual("Papers True", sent.Name + " " + sent.Collapsed, "request");
                AssertTrue(sent.ParentFolderId == null && sent.BeforeFolderId == null, "its place stays");
                await RunAsync(stub, true, "folders", "update", "Product", "cfl_docs", "--before", "cfl_rel").ConfigureAwait(false);
                sent = Update(stub);
                AssertTrue(sent.ParentFolderId == "" && sent.BeforeFolderId == "cfl_rel" && sent.Name == null, "to the top level, in front of it");
                await RunAsync(stub, true, "folders", "update", "Product", "cfl_docs", "--top", "--last").ConfigureAwait(false);
                sent = Update(stub);
                AssertTrue(sent.ParentFolderId == "" && sent.BeforeFolderId == "", "the last of the top level");
            }));

            cases.Add(CaseAsync("options_refused", "Options that contradict each other, or change nothing, are refused before anything is sent", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                await RunAsync(stub, false, "folders", "update", "Product", "cfl_docs").ConfigureAwait(false);
                await RunAsync(stub, false, "folders", "update", "Product", "cfl_docs", "--parent", "cfl_rel", "--top").ConfigureAwait(false);
                await RunAsync(stub, false, "folders", "update", "Product", "cfl_docs", "--collapse", "--expand").ConfigureAwait(false);
                await RunAsync(stub, false, "folders", "move", "Product", "ath_1").ConfigureAwait(false);
                await RunAsync(stub, false, "folders", "move", "Product", "ath_1", "--to", "cfl_rel", "--out").ConfigureAwait(false);
                await RunAsync(stub, false, "folders", "move", "Product", "ath_1", "--out", "--last").ConfigureAwait(false);
                await RunAsync(stub, false, "conversations", "Product", "--folder", "cfl_rel", "--unfiled").ConfigureAwait(false);
                await RunAsync(stub, false, "say", "Product", "Hello", "--folder", "cfl_rel", "--conversation", "ath_1").ConfigureAwait(false);
                AssertFalse(stub.Requests().Any(r => r.Method == "PUT" || r.Path.StartsWith("/api/v1/conversations", StringComparison.Ordinal)), "nothing sent");
            }));

            cases.Add(CaseAsync("delete_asks", "folders delete states the counts and needs a yes", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                HelmCliRun run = await RunAsync(stub, false, "folders", "delete", "Product", "cfl_rel").ConfigureAwait(false);
                string said = Flat(run.StandardError);
                AssertContains("This deletes 12 conversations and 1 subfolders in it. 2 of the conversations are archived. 1 of the conversations are pinned.", said);
                AssertContains("--yes", said);
                AssertFalse(stub.Requests().Any(r => r.Method == "DELETE"), "nothing deleted");
            }));

            cases.Add(CaseAsync("delete_stuck", "A delete that stops says what is left and fails", TestTags.Negative, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["DELETE " + FolderRoute + "/cfl_rel"] = Json(new ConversationFolderDeleteResult { Complete = false, RemainingConversations = 2 });
                HelmCliRun run = await RunAsync(stub, false, "folders", "delete", "Product", "cfl_rel", "--yes").ConfigureAwait(false);
                AssertContains("2 conversations could not be deleted, so the folder is still there.", Flat(run.StandardError));
                AssertEqual(1, stub.Requests().Count(r => r.Method == "DELETE"), "not asked again");
                run = await RunAsync(stub, false, "folders", "delete", "Product", "cfl_rel", "--yes", "--json").ConfigureAwait(false);
                AssertFalse(ArmadaJson.Deserialize<ConversationFolderDeleteResult>(run.StandardOutput)!.Complete, "JSON says so too");
            }));

            cases.Add(CaseAsync("delete_keep", "--keep-conversations deletes only the folder", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["DELETE " + FolderRoute + "/cfl_rel?keepConversations=true"] = Json(new ConversationFolderDeleteResult { Complete = true, DeletedFolders = 1 });
                stub.Replies["DELETE " + FolderRoute + "/cfl_rel"] = Json(new ConversationFolderDeleteResult { Complete = true, DeletedFolders = 1 });
                HelmCliRun run = await RunAsync(stub, true, "folders", "delete", "Product", "cfl_rel", "--keep-conversations", "--yes").ConfigureAwait(false);
                AssertContains("one level up", Flat(run.Output));
            }));

            cases.Add(CaseAsync("move", "folders move files conversations at a place, and --out says no folder explicitly", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["POST /api/v1/conversations/move"] = Json(new ConversationMoveResult { Moved = 2 });
                await RunAsync(stub, true, "folders", "move", "Product", "ath_1", "ath_2", "--to", "Release 2.1/Docs", "--before", "ath_9").ConfigureAwait(false);
                ConversationMoveRequest sent = ArmadaJson.Deserialize<ConversationMoveRequest>(Last(stub, "POST", "/api/v1/conversations/move"))!;
                AssertEqual("ath_1 ath_2 cfl_docs ath_9", String.Join(" ", sent.ConversationIds) + " " + sent.FolderId + " " + sent.BeforeConversationId, "request");
                await RunAsync(stub, true, "folders", "move", "Product", "ath_1", "--out").ConfigureAwait(false);
                sent = ArmadaJson.Deserialize<ConversationMoveRequest>(Last(stub, "POST", "/api/v1/conversations/move"))!;
                AssertTrue(sent.FolderIdSpecified && sent.FolderId == null, "a folder that is null is sent");
            }));

            cases.Add(CaseAsync("conversations_and_say", "conversations --folder and --unfiled filter, and say --folder starts the conversation there", TestTags.Positive, async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["POST /api/v1/conversations/enumerate"] = Page(new Conversation { Id = "ath_1", Title = "Write docs" });
                HelmCliRun run = await RunAsync(stub, true, "conversations", "Product", "--folder", "Release 2.1/Docs").ConfigureAwait(false);
                AssertContains("Write docs", run.Output);
                AssertEqual("cfl_docs", ArmadaJson.Deserialize<ConversationEnumerateRequest>(Last(stub, "POST", "/api/v1/conversations/enumerate"))!.FolderId, "folder");
                await RunAsync(stub, true, "conversations", "Product", "--unfiled").ConfigureAwait(false);
                AssertTrue(ArmadaJson.Deserialize<ConversationEnumerateRequest>(Last(stub, "POST", "/api/v1/conversations/enumerate"))!.Unfiled, "unfiled");
                stub.Replies["POST /api/v1/conversations"] = Json(new Conversation { Id = "ath_1", Title = "New" });
                stub.Replies["POST /api/v1/conversations/ath_1/messages"] = StubAdmiralReply.Json("{\"MessageId\":\"amg_1\",\"TurnId\":\"atn_1\"}");
                await RunAsync(stub, true, "say", "Product", "Hello", "--folder", "Release 2.1/Docs").ConfigureAwait(false);
                AssertEqual("cfl_docs", ArmadaJson.Deserialize<ConversationCreateRequest>(Last(stub, "POST", "/api/v1/conversations"))!.FolderId, "made in the folder");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm conversation folder commands", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RecordingAdmiralStub Stub()
        {
            RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Employee product = new Employee { Id = "emp_product", Name = "Product", HasOffice = true };
            stub.Replies["GET /api/v1/employees"] = Page(product);
            stub.Replies["POST /api/v1/employees/enumerate"] = Page(product);
            stub.Replies["GET /api/v1/employees/by-name/Product"] = Json(product);
            stub.Replies["GET /api/v1/employees/emp_product"] = Json(product);
            ConversationFolder release = Folder("cfl_rel", "Release 2.1", null);
            release.TotalFolders = 1;
            release.TotalConversations = 10;
            release.TotalArchived = 2;
            release.TotalPinned = 1;
            stub.Replies["POST " + FolderRoute + "/enumerate"] = Page(release, Folder("cfl_docs", "Docs", "cfl_rel"), Folder("cfl_twice", "Twice", null), Folder(LongId, "Twice", null));
            return stub;
        }

        private static ConversationFolder Folder(string id, string name, string? parentId)
        {
            return new ConversationFolder { Id = id, EmployeeId = "emp_product", Name = name, ParentFolderId = parentId, Depth = parentId == null ? 1 : 2 };
        }

        private static ConversationFolderUpdateRequest Update(RecordingAdmiralStub stub)
        {
            return ArmadaJson.Deserialize<ConversationFolderUpdateRequest>(Last(stub, "PUT", FolderRoute + "/cfl_docs"))!;
        }

        private static string Last(RecordingAdmiralStub stub, string method, string path)
        {
            return stub.Requests().Last(r => r.Method == method && r.Path == path).Body;
        }

        // Without the line breaks of the terminal width.
        private static string Flat(string text)
        {
            return String.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        private static StubAdmiralReply Json(object value)
        {
            return StubAdmiralReply.Json(ArmadaJson.Serialize(value));
        }

        private static StubAdmiralReply Page<T>(params T[] items)
        {
            return Json(new EnumerationResult<T> { Objects = items.ToList(), TotalRecords = items.Length });
        }

        private static async Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, bool succeeds, params string[] args)
        {
            HelmCliRun run = await HelmCliHarness.RunHandledAsync(new[] { "executive" }.Concat(args).Concat(new[] { "--server", stub.BaseUrl, "--token", "folder-token" }).ToArray()).ConfigureAwait(false);
            AssertEqual(succeeds, run.ExitCode == 0, String.Join(" ", args) + "\n" + run.StandardError + run.Output);
            return run;
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }

        #endregion
    }
}
