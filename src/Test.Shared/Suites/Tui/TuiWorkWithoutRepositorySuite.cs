namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Screens.Workspaces;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Work without a repository in the TUI (AG-6.24): dispatching it, finding its answer as an artifact, its scratch directory, and the tool servers employees are given.
    /// </summary>
    public sealed class TuiWorkWithoutRepositorySuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.WithoutRepository";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "question_dispatched", "Work without a repository is dispatched with a kind of workspace, an employee and files, and no vessel", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/missions");
                host.SettleRequests();
                host.Press("N");
                FormModal form = TuiOutsideFixtures.Form(host);
                string frame = host.Screen();
                foreach (string word in new[] { "Vessel", "Branch", "Pipeline", "Landing" }) AssertFalse(form.Form.Rows.Any(r => (r.Label ?? "").Contains(word, StringComparison.Ordinal)), "no " + word);
                TuiCase.Contains(frame, "Nothing is committed or landed", "what it is");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Say what should be done."), "needs text");
                TuiOutsideFixtures.Field<MultilineField>(form, "What to do").Value = "Which offer costs less?\nRead both.";
                SelectField<string> employee = TuiOutsideFixtures.Field<SelectField<string>>(form, "Who does it");
                AssertTrue(host.PumpUntil(() => employee.Options.Count == 4), "employees");
                CheckField keeps = (CheckField)form.Form.Rows.Last().Field!;
                AssertFalse(keeps.Visible, "a kept directory needs an employee");
                employee.Choose(employee.Options.First(o => o.Value == "emp_res"));
                AssertTrue(keeps.Visible, "now offered");
                MultiSelectField<string> seeds = TuiOutsideFixtures.Field<MultiSelectField<string>>(form, "Start with files");
                AssertTrue(host.PumpUntil(() => seeds.Options.Count == 3), "artifacts");
                seeds.SetValues(new List<string> { "atf_table" });
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path == "/missions/" + TuiPlanningFixtures.QuestionId), "opened\n" + host.Screen());
                Mission sent = stub.LastBody<Mission>("POST", "/api/v1/missions");
                AssertEqual("Which offer costs less?", sent.Title, "title from the first line");
                AssertNull(sent.VesselId, "no vessel");
                AssertEqual(WorkspaceKindEnum.Scratch, sent.WorkspaceKind, "kind");
                AssertEqual("emp_res", sent.EmployeeId, "employee");
                AssertEqual("atf_table", sent.Workspace!.SeedArtifactIds.Single(), "file");
            }));

            cases.Add(TuiCase.Sync(Suite, "text_only_hides_files", "A question that needs no files asks nothing about files, from the dispatch page too", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/dispatch");
                host.SettleRequests();
                host.Press("alt+n");
                FormModal form = TuiOutsideFixtures.Form(host);
                SelectField<WorkspaceKindEnum> kind = TuiOutsideFixtures.Field<SelectField<WorkspaceKindEnum>>(form, "Needs files?");
                kind.Choose(kind.Options.Last());
                AssertFalse(TuiOutsideFixtures.Field<InputField>(form, "Folder template").Visible, "no template");
                TuiOutsideFixtures.Field<MultilineField>(form, "What to do").Value = "Is this a bug or a question?";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/missions") == 1, "sent");
                Mission sent = stub.LastBody<Mission>("POST", "/api/v1/missions");
                AssertEqual(WorkspaceKindEnum.None, sent.WorkspaceKind, "no workspace");
                AssertNull(sent.Workspace, "nothing asked about one");
            }));

            cases.Add(TuiCase.Sync(Suite, "mission_has_no_empty_repository_fields", "A mission without a repository shows its answer and directory, and no empty repository field or action", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/missions/" + TuiPlanningFixtures.QuestionId, 160, 70);
                AssertTrue(host.WaitForText("answer.md") && host.WaitForText("[ Open Scratch Directory w ]"), "answer\n" + host.Screen());
                string frame = host.Screen();
                TuiCase.Contains(frame, "A scratch directory, no repository (Ready", "where");
                foreach (string word in new[] { "Branch Name", "Dock ", "PR URL", "Commit Hash", "Landing Preview", "Ready To Land", "[ Diff", "Linked Deployments" }) TuiCase.NotContains(frame, word, "no repository field");
                AssertEqual(0, stub.CountFor("GET", "/api/v1/missions/" + TuiPlanningFixtures.QuestionId + "/landing-preview"), "no preview asked for");
                host.Press("W");
                AssertTrue(host.WaitForText("You named Researcher."), "who and why\n" + host.Screen());
                foreach (string text in new[] { "Small one (small-model, Economy)", "Its work passed the first time in 9 of 10 missions like this one.", "Strong one: Busy with another mission" }) TuiCase.Contains(host.Screen(), text, "why");
                host.Press("esc").Press("a");
                AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path.StartsWith("/artifacts", StringComparison.Ordinal)), "the answer opens");
            }));

            cases.Add(TuiCase.Sync(Suite, "artifacts_previewed", "The list opens a preview: Markdown as text, a table as columns, and a picture only as a file to save", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/artifacts");
                AssertTrue(host.WaitForText("offers.csv"), "list\n" + host.Screen());
                AssertTrue(host.WaitForText("Researcher"), "who made it");
                host.Press("enter");
                AssertTrue(host.WaitForText("The second proposal costs 12 percent less."), "markdown\n" + host.Screen());
                host.Tui.Context.Navigate("/artifacts/atf_table");
                AssertTrue(host.WaitForText("Ready, signed"), "quoted cell\n" + host.Screen());
                TuiCase.NotContains(host.Screen(), "\"1,200\"", "no quotes");
                host.Tui.Context.Navigate("/artifacts/atf_picture");
                AssertTrue(host.WaitForText("chart.png"), "picture");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("GET", "/api/v1/artifacts/atf_picture/content"), "nothing read that cannot be shown");
                AssertFalse(TuiEntityFixtures.Screen<ArtifactScreen>(host).VisibleActions().Contains("copy"), "nothing to copy");
            }));

            cases.Add(TuiCase.Sync(Suite, "artifact_saved_and_deleted", "An artifact is saved to a new file and never over another one; deleting says it is gone for everyone", () =>
            {
                string directory = Path.Combine(Path.GetTempPath(), "armada-tui-artifact-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(directory);
                try
                {
                    StubHttpHandler stub = TuiPlanningFixtures.Server();
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/artifacts/atf_table");
                    AssertTrue(host.WaitForText("Ready, signed"), "shown");
                    string target = Path.Combine(directory, "offers.csv");
                    File.WriteAllText(target, "mine");
                    host.Press("s");
                    TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top != null, "asks where");
                    host.Press("ctrl+u").Type(target).Press("ctrl+s");
                    TuiEntityFixtures.WaitFor(host, () => Directory.GetFiles(directory).Length == 2 || host.Screen().Contains("already", StringComparison.Ordinal) || host.Screen().Contains("exists", StringComparison.Ordinal), "answered");
                    AssertEqual("mine", File.ReadAllText(target), "never written over");
                }
                finally
                {
                    Directory.Delete(directory, true);
                }

                StubHttpHandler second = TuiPlanningFixtures.Server();
                using (TuiTestHost host = TuiEntityFixtures.Open(second, "/artifacts/atf_table"))
                {
                    AssertTrue(host.WaitForText("Ready, signed"), "shown");
                    host.Press("del");
                    TuiCase.Contains(TuiPlanningFixtures.Confirmation(host, "Delete this artifact?").Message, "deleted for everyone", "consequence");
                    AssertEqual(0, second.CountFor("DELETE", "/api/v1/artifacts/atf_table"), "nothing before yes");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path == "/artifacts"), "back to the list");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "regular_user_limits", "A person who administers nothing cannot delete another one's artifact or change tool servers", () =>
            {
                using (TuiTestHost host = TuiEntityFixtures.Open(TuiPlanningFixtures.Server(true), "/artifacts/atf_table"))
                {
                    AssertTrue(host.WaitForText("Ready, signed"), "read");
                    AssertFalse(TuiEntityFixtures.Screen<ArtifactScreen>(host).VisibleActions().Contains("delete"), "no delete");
                }

                using (TuiTestHost host = TuiEntityFixtures.Open(TuiPlanningFixtures.Server(true), "/tool-servers/tsv_docs"))
                {
                    AssertTrue(host.WaitForText("Searches the handbook"), "read\n" + host.Screen());
                    List<string> actions = TuiEntityFixtures.Screen<Armada.Tui.Screens.Tools.ToolServerScreen>(host).VisibleActions().ToList();
                    foreach (string action in new[] { "give", "probe", "edit", "remove" }) AssertFalse(actions.Contains(action), "no " + action);
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "writing_server_says_what_is_refused", "Granting a tool server that writes says that shadow runs leave it out, before anything is granted", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_eng?tab=limits");
                AssertTrue(host.WaitForText("Only reads"), "what it has\n" + host.Screen());
                host.SettleRequests();
                host.Press("g");
                TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top != null && host.Screen().Contains("tickets", StringComparison.Ordinal), "choice");
                TuiCase.NotContains(host.App.Modals.Top!.ToString() ?? "", "docs", "one it has is not offered");
                host.Press("enter");
                ConfirmDialog question = TuiPlanningFixtures.Confirmation(host, "Give it this tool server?");
                TuiCase.Contains(question.Message, "shadow", "what is refused");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/employees/emp_eng/tool-grants"), "nothing before yes");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/employees/emp_eng/tool-grants") == 1, "granted");
                AssertEqual("tsv_tickets", stub.LastBody<ToolGrantRequest>("POST", "/api/v1/employees/emp_eng/tool-grants").ToolServerId, "which");
            }));

            cases.Add(TuiCase.Sync(Suite, "tool_server_registered", "A tool server is added after a warning that shows its command, checked, and removed", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/configuration?tab=tool-servers");
                AssertTrue(host.WaitForText("tickets"), "list\n" + host.Screen());
                host.SettleRequests();
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error != null), "needs a name");
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "files";
                TuiOutsideFixtures.Field<InputField>(form, "Command").Value = "files-mcp";
                SelectField<ToolServerEffectClassEnum> effect = TuiOutsideFixtures.Field<SelectField<ToolServerEffectClassEnum>>(form, "What its tools can do");
                effect.Choose(effect.Options.First(o => o.Value == ToolServerEffectClassEnum.ReadOnly));
                host.Press("ctrl+s");
                TuiCase.Contains(TuiPlanningFixtures.Confirmation(host, "Add this tool server?").Message, "files-mcp", "the command");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/tool-servers"), "nothing before yes");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/tool-servers") == 1, "added");
                AssertEqual("files-mcp", stub.LastBody<ToolServerRequest>("POST", "/api/v1/tool-servers").Command, "command");
                host.Tui.Context.Navigate("/tool-servers/tsv_docs");
                AssertTrue(host.WaitForText("Searches the handbook"), "opened");
                host.SettleRequests();
                host.Press("k");
                AssertTrue(TuiPlanningFixtures.Toasted(host, "docs works and has 2 tools."), "checked\n" + host.Screen());
                host.SettleRequests();
                host.Press("del");
                TuiCase.Contains(TuiPlanningFixtures.Confirmation(host, "Remove this tool server?").Message, "loses it from its next run on", "consequence");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("DELETE", "/api/v1/tool-servers/tsv_docs") == 1, "removed");
            }));

            cases.Add(TuiCase.Sync(Suite, "scratch_beside_vessels", "Scratch workspaces sit beside the vessel workspace; their files are read, searched, changed and cleaned up", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/vessels?tab=workspace&section=scratch");
                AssertTrue(host.WaitForText("Researcher"), "list\n" + host.Screen());
                TuiEntityFixtures.Screen<ScratchWorkspacesScreen>(host);
                host.Tui.Context.Navigate("/workspace/scratch/swk_1");
                AssertTrue(host.WaitForText("summary.md"), "files\n" + host.Screen());
                host.SettleRequests();
                host.Press("down").Press("enter");
                AssertTrue(host.WaitForText("The second one costs less."), "read\n" + host.Screen());
                host.Press("esc").Press("e");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<MultilineField>(form, "Content").Value = "The second one costs 12 percent less.\n";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", "/api/v1/workspace/scratch/swk_1/file") == 1, "saved");
                AssertEqual("hash_1", stub.LastBody<WorkspaceSaveRequest>("PUT", "/api/v1/workspace/scratch/swk_1/file").ExpectedHash, "never over a newer version");
                host.SettleRequests();
                host.Press("del");
                TuiCase.Contains(TuiPlanningFixtures.Confirmation(host, "Clean this workspace now?").Message, "cannot be brought back", "consequence");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/scratch-workspaces/swk_1/clean") == 1, "cleaned");
            }));

            cases.Add(TuiCase.Sync(Suite, "nothing_there_yet", "Empty lists say what would fill them, and an error offers a retry", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                stub.Page("/api/v1/artifacts/enumerate", "[]");
                stub.Page("/api/v1/tool-servers/enumerate", "[]");
                stub.Page("/api/v1/scratch-workspaces/enumerate", "[]");
                foreach (KeyValuePair<string, string> page in new Dictionary<string, string> { { "/artifacts", "No artifact yet." }, { "/configuration?tab=tool-servers", "No tool server" }, { "/vessels?tab=workspace&section=scratch", "No scratch workspace." } })
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, page.Key, 80, 24);
                    AssertTrue(host.WaitForText(page.Value), page.Key + "\n" + host.Screen());
                }

                stub.Json("POST", "/api/v1/artifacts/enumerate", "{\"Error\":\"InternalError\",\"Message\":\"The store did not answer.\"}", HttpStatusCode.InternalServerError);
                using TuiTestHost failed = TuiEntityFixtures.Open(stub, "/artifacts", 80, 24);
                AssertTrue(failed.WaitForText("F5 Retry"), "retry\n" + failed.Screen());
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "artifacts_of_one_thing", "The artifacts of a lineage and of a conversation ask for those only, and d offers to save one", () =>
            {
                foreach (KeyValuePair<string, string> of in new Dictionary<string, string> { { "lineage=lin_1", "lin_1" }, { "conversation=ath_1", "ath_1" } })
                {
                    StubHttpHandler stub = TuiPlanningFixtures.Server();
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/artifacts?" + of.Key, 80, 24);
                    AssertTrue(host.WaitForText("answer.md") || host.WaitForText("offers.csv"), "list\n" + host.Screen());
                    EnumerationQuery sent = stub.LastBody<EnumerationQuery>("POST", "/api/v1/artifacts/enumerate");
                    AssertEqual(of.Value, sent.LineageId ?? sent.ConversationId, of.Key);
                    host.Press("d");
                    TuiOutsideFixtures.Form(host);
                    TuiCase.Contains(host.Screen(), "Save the artifact", "where to");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI work without a repository", cases: cases);
        }
    }
}
