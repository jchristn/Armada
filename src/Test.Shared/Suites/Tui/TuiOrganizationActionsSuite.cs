namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The working org tree in the TUI against a stubbed server (AG-3.23): move, retire, freeze and hire from the tree, each
    /// previewed and confirmed before anything is sent; the Directory tab; and the trials of an employee's draft revisions.
    /// </summary>
    public sealed class TuiOrganizationActionsSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.OrganizationActions";
        private const string Worker = "/api/v1/employees/emp_worker";
        private const string DirectoryPath = "/api/v1/directory";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "move_previews_then_confirms", "Move To asks for the manager, shows what the move takes away, and sends it only after yes", () =>
            {
                StubHttpHandler stub = TuiOrganizationSuite.Server();
                stub.Json("POST", Worker + "/move/preview", ArmadaJson.Serialize(MovePreview()));
                stub.Json("POST", Worker + "/move", "{\"Kind\":\"Move\"}");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OnWorker(host);
                host.Press("m");
                FormModal form = Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Choose a different manager."), "the same manager is not a move");
                SelectField<string> manager = Field<SelectField<string>>(form, "New manager");
                AssertFalse(manager.Options.Any(o => o.Value == "emp_worker"), "not under itself");
                manager.Choose(manager.Options.First(o => o.Value == "emp_root"));
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Move this employee?"), "the confirmation\n" + host.Screen());
                string frame = host.Screen();
                TuiCase.Contains(frame, "Worker moves from Lead to Armada.", "where it goes");
                TuiCase.Contains(frame, "Permissions taken back", "what it loses");
                TuiCase.Contains(frame, "Worker: Add employees to its team", "the permission, in words");
                AssertEqual("emp_root", stub.LastBody<MoveRequest>("POST", Worker + "/move/preview").ManagerId, "previewed");
                AssertEqual(0, stub.CountFor("POST", Worker + "/move"), "nothing moved before yes");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Worker + "/move") == 1, "moved");
                AssertEqual("emp_root", stub.LastBody<MoveRequest>("POST", Worker + "/move").ManagerId, "the manager sent");
                AssertTrue(TuiToasts.WaitForSuccess(host, "Worker moved."), "said");
            }));

            cases.Add(TuiCase.Sync(Suite, "move_refused_sends_nothing", "A move the server would refuse is shown and nothing is sent", () =>
            {
                StubHttpHandler stub = TuiOrganizationSuite.Server();
                MovePreview preview = MovePreview();
                preview.Refusals.Add(new OrganizationRefusal { Code = "GuardTripped", Message = "The tree would be deeper than 5." });
                stub.Json("POST", Worker + "/move/preview", ArmadaJson.Serialize(preview));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OnWorker(host);
                host.Press("m");
                FormModal form = Form(host);
                SelectField<string> manager = Field<SelectField<string>>(form, "New manager");
                manager.Choose(manager.Options.First(o => o.Value == ""));
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("The move is refused"), "said\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "The tree would be deeper than 5.", "why");
                AssertNull(stub.LastBody<MoveRequest>("POST", Worker + "/move/preview").ManagerId, "the top of the tree is no manager");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("POST", Worker + "/move"), "not sent");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "retire_previews_then_confirms", "Delete retires after a preview of the reports, open work and permissions; no keeps it", () =>
            {
                StubHttpHandler stub = TuiOrganizationSuite.Server();
                RetirePreview preview = new RetirePreview { EmployeeId = "emp_worker", EmployeeName = "Worker", SuccessorId = "emp_lead", SuccessorName = "Lead" };
                preview.OpenWork.Add(new OpenWorkItem { Kind = "Mission", Id = "msn_1", Title = "Fix the login", Status = "InProgress" });
                preview.Authority.Add(new AuthorityChange { ItemId = "aut_1", EmployeeId = "emp_worker", EmployeeName = "Worker", Kind = AuthorityKindEnum.Dispatch, Reason = "" });
                stub.Json("POST", Worker + "/retire/preview", ArmadaJson.Serialize(preview));
                stub.Json("POST", Worker + "/retire", "{\"Kind\":\"Retire\"}");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OnWorker(host);
                host.Press("del");
                Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Retire Worker"), "the confirmation\n" + host.Screen());
                string frame = host.Screen();
                TuiCase.Contains(frame, "Fix the login", "open work");
                TuiCase.Contains(frame, "Permissions that stop with it", "permissions");
                host.Press("n");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("POST", Worker + "/retire"), "declined");
                host.Press("del");
                Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Retire Worker"), "asked again");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Worker + "/retire") == 1, "retired");
                AssertNull(stub.LastBody<RetireRequest>("POST", Worker + "/retire").SuccessorId, "its manager takes the reports");
            }));

            cases.Add(TuiCase.Sync(Suite, "restore_from_tree", "u brings a retired employee back from the tree after a confirmation; no leaves it retired", () =>
            {
                StubHttpHandler stub = RetiredServer("usr_admin");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OnWorker(host);
                OrgTreeScreen screen = TuiEntityFixtures.Screen<OrgTreeScreen>(host);
                AssertFalse(screen.RunAction("retire"), "already retired");
                AssertTrue(screen.Hints.Any(h => h.Key == "u" && h.Value == "Bring back"), "the key is named");
                AssertRestores(host, stub);
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("GET", "/api/v1/organization/tree") > 1, "the tree is read again");
            }));

            cases.Add(TuiCase.Sync(Suite, "restore_from_list_and_page", "u brings a retired employee back from the Employees list and from its own page, where it cannot be edited or retired", () =>
            {
                StubHttpHandler listed = RetiredServer("usr_admin");
                using (TuiTestHost host = TuiEntityFixtures.Open(listed, "/organization?tab=employees"))
                {
                    EmployeesScreen screen = TuiEntityFixtures.Screen<EmployeesScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 1, "rows", 15000);
                    host.Press(".");
                    AssertTrue(host.WaitForText("Bring back"), "in the row menu\n" + host.Screen());
                    TuiCase.NotContains(host.Screen(), "Edit  ", "no edit while retired");
                    host.Press("esc");
                    AssertRestores(host, listed);
                }

                StubHttpHandler opened = RetiredServer("usr_admin");
                using (TuiTestHost host = TuiEntityFixtures.Open(opened, "/employees/emp_worker"))
                {
                    EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                    TuiEntityFixtures.WaitFor(host, () => screen.Entity != null, "employee", 15000);
                    IReadOnlyList<string> actions = screen.VisibleActions().ToList();
                    AssertTrue(actions.Contains("Bring back"), "offered: " + String.Join(", ", actions));
                    AssertFalse(actions.Contains("Retire") || actions.Contains("Edit") || actions.Contains("Freeze"), "nothing the server refuses: " + String.Join(", ", actions));
                    AssertRestores(host, opened);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "restore_refused_is_said", "A refusal of the server is shown and the employee stays retired", () =>
            {
                StubHttpHandler stub = RetiredServer("usr_admin");
                stub.Json("POST", Worker + "/restore", "{\"Error\":\"Conflict\",\"Message\":\"The organization is at its limit of 50 employees.\"}", HttpStatusCode.Conflict);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OnWorker(host);
                host.Press("u");
                AssertTrue(host.WaitForText("Bring Worker back?"), "asked\n" + host.Screen());
                host.Press("y");
                AssertTrue(host.WaitForText("limit of 50 employees"), "why\n" + host.Screen());
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "restore_not_for_others", "Bring back is offered only for a retired employee the person may edit", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server(true);
                Employee shared = Retired("usr_other");
                shared.Scope = ScopeEnum.TenantWide;
                string worker = ArmadaJson.Serialize(shared);
                stub.Json("GET", Worker, worker);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_worker");
                EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Entity != null, "employee", 15000);
                AssertFalse(screen.VisibleActions().Contains("Bring back"), "not theirs to bring back");
                shared.Status = EmployeeStatusEnum.Active;
                AssertFalse(OrgTreeDialogs.CanRestore(host.Tui.Context.Session, shared), "it works already");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "built_in_not_retired", "A built-in employee offers no retirement from the tree", () =>
            {
                StubHttpHandler stub = TuiEntityFixtures.Server();
                OrganizationTreeNode root = new OrganizationTreeNode(new Employee("Armada", "employee.worker") { Id = "emp_root", IsBuiltIn = true }, 0);
                stub.Json("GET", "/api/v1/organization/tree", TuiEntityFixtures.Page(ArmadaJson.Serialize(root)));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OrgTreeScreen screen = TuiEntityFixtures.Screen<OrgTreeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Tree.Current != null, "tree", 15000);
                AssertFalse(screen.RunAction("retire"), "no retirement");
                AssertTrue(screen.Actions.First(a => a.Id == "move").Available, "it can still move");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "freeze_from_tree", "f freezes the selected employee, with or without its team, after the count and a confirmation", () =>
            {
                StubHttpHandler stub = TuiOrganizationSuite.Server();
                stub.Json("POST", "/api/v1/freezes/preview", "{\"Work\":{\"HeldCount\":2,\"RunningCount\":1}}");
                stub.Json("POST", "/api/v1/freezes", "{\"Failures\":[]}");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OnWorker(host);
                host.Press("f");
                FormModal form = Form(host);
                SelectField<string> what = Field<SelectField<string>>(form, "What to freeze");
                AssertEqual("Subtree:emp_worker,Employee:emp_worker", String.Join(",", what.Options.Select(o => o.Value)), "this employee, with its team first");
                Field<InputField>(form, "Reason").Value = "bad reviews";
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Freeze now?"), "the confirmation\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Waiting work that does not start: 2.", "the count");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/freezes"), "nothing yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/freezes") == 1, "frozen");
                FreezeRequest body = stub.LastBody<FreezeRequest>("POST", "/api/v1/freezes");
                AssertEqual(FreezeScopeEnum.Subtree, body.Scope, "scope");
                AssertEqual("emp_worker", body.ScopeId, "employee");
            }));

            cases.Add(TuiCase.Sync(Suite, "hire_previews_then_hires", "n opens the hire form under the selected employee; the preview is confirmed before the hire", () =>
            {
                StubHttpHandler stub = HireServer(HireOutcomeEnum.Hired);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                OrgTreeScreen screen = TuiEntityFixtures.Screen<OrgTreeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Tree.Current != null, "tree", 15000);
                host.Press("down");
                AssertEqual("emp_lead", screen.Tree.Current!.Employee.Id, "on the lead");
                host.Press("n");
                FormModal form = Form(host);
                AssertEqual("emp_lead", Field<SelectField<string>>(form, "Reports to").Value, "under the selected employee");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter a name."), "a name is needed");
                Field<InputField>(form, "Name").Value = "Scribe";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Choose a template or at least one duty."), "what it does is needed");
                Field<MultiSelectField<DutyEnum>>(form, "Duties").SetValues(new[] { DutyEnum.Record });
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Hire this employee?"), "the confirmation\n" + host.Screen());
                string frame = host.Screen();
                TuiCase.Contains(frame, "Reports to: Lead", "where");
                TuiCase.Contains(frame, "It is hired now.", "what happens");
                HireRequest previewed = stub.LastBody<HireRequest>("POST", "/api/v1/employees/hire/preview");
                AssertEqual("Scribe", previewed.Name, "name");
                AssertEqual("emp_lead", previewed.ParentEmployeeId, "manager");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/employees/hire"), "nothing hired before yes");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/employees/hire") == 1, "hired");
                AssertEqual(DutyEnum.Record, stub.LastBody<HireRequest>("POST", "/api/v1/employees/hire").Duties!.Single(), "duties");
                AssertTrue(TuiToasts.WaitForSuccess(host, "Scribe is hired."), "said");
            }));

            cases.Add(TuiCase.Sync(Suite, "hire_request_and_refusal", "A hire outside the limits becomes a request in Needs You; a refused hire is shown and not sent", () =>
            {
                StubHttpHandler stub = HireServer(HireOutcomeEnum.Requested);
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/", stub))
                {
                    FormModal form = new OrgTreeDialogs(host.Tui.Context).Hire(new List<Employee>(), null);
                    host.Pump();
                    Field<InputField>(form, "Name").Value = "Scribe";
                    SelectField<string> template = Field<SelectField<string>>(form, "Template");
                    AssertTrue(host.PumpUntil(() => template.Options.Count == 2), "templates read");
                    template.Choose(template.Options.First(o => o.Value == "etp_writer"));
                    form.RunSubmit();
                    AssertTrue(host.WaitForText("Send this hire request?"), "the request\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "It goes to Needs You", "where it goes");
                    AssertEqual("etp_writer", stub.LastBody<HireRequest>("POST", "/api/v1/employees/hire/preview").TemplateId, "template");
                }

                StubHttpHandler refused = HireServer(HireOutcomeEnum.Refused);
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/", refused))
                {
                    FormModal form = new OrgTreeDialogs(host.Tui.Context).Hire(new List<Employee>(), null);
                    host.Pump();
                    Field<InputField>(form, "Name").Value = "Scribe";
                    Field<MultiSelectField<DutyEnum>>(form, "Duties").SetValues(new[] { DutyEnum.Build });
                    form.RunSubmit();
                    AssertTrue(host.WaitForText("The hire is refused"), "refused\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Span 12 reached.", "why");
                    host.SettleRequests();
                    AssertEqual(0, refused.CountFor("POST", "/api/v1/employees/hire"), "not sent");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "directory_searches", "The Directory tab finds employees by words and duty, shows how to reach them, and opens one", () =>
            {
                StubHttpHandler stub = TuiEntityFixtures.Server();
                DirectoryEntry entry = new DirectoryEntry { EmployeeId = "emp_rev", Name = "Reviewer", Title = "Code reviewer", ManagerName = "Lead", Reach = new DirectoryReach { Text = "Through Lead, its manager" } };
                entry.Duties.Add(DutyEnum.Judge);
                entry.Skills.Add("csharp");
                stub.Json("GET", DirectoryPath, TuiEntityFixtures.Page(ArmadaJson.Serialize(entry)));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=directory&duty=judge");
                DirectoryScreen screen = TuiEntityFixtures.Screen<DirectoryScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Grid.Rows.Count == 1, "found", 15000);
                TuiEntityFixtures.WaitForQuery(host, stub, "GET", DirectoryPath, "duty", "Judge");
                string frame = host.Screen();
                TuiCase.Contains(frame, "Reviewer", "name");
                TuiCase.Contains(frame, "Through Lead, its manager", "how to reach it");
                TuiCase.Contains(frame, "csharp", "skill");
                screen.TextFilter.Value = "review";
                screen.Filters.RaiseApplied();
                TuiEntityFixtures.WaitForQuery(host, stub, "GET", DirectoryPath, "text", "review");
                screen.DutyFilter.SetValue("");
                AssertNull(screen.Request().Duty, "any duty");
                host.Press("enter");
                TuiEntityFixtures.WaitFor(host, () => host.Tui.Context.Router.Current!.FullPath == "/employees/emp_rev", "opened");
            }));

            cases.Add(TuiCase.Sync(Suite, "directory_is_a_tab", "Organization has a Directory tab beside the Org Chart and Employees", () =>
            {
                RouteMatch m = Router.Resolve("/organization?tab=directory");
                AssertEqual("DirectoryScreen", m.Tab?.ScreenName, "tab");
            }));

            cases.Add(TuiCase.Sync(Suite, "trials_listed_and_stopped", "History lists trials beside revisions; a running one stops after a reason and a confirmation", () =>
            {
                StubHttpHandler stub = TuiOrganizationSuite.Server();
                RetuneTrial trial = new RetuneTrial { Id = "trl_1", EmployeeId = "emp_worker", Kind = RetuneTrialKindEnum.Shadow, State = RetuneTrialStateEnum.Running, RevisionNumber = 2, CandidateRuns = 4, CandidatePassed = 3, Reason = "reviews fail on tests" };
                stub.Page("/api/v1/trials/enumerate", "[" + ArmadaJson.Serialize(trial) + "]");
                stub.Json("POST", "/api/v1/trials/trl_1/stop", ArmadaJson.Serialize(trial));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_worker?tab=history");
                EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Entity != null && screen.Trials.Grid.Rows.Count == 1, "trials", 15000);
                AssertEqual("emp_worker", stub.LastBody<TrialEnumerateRequest>("POST", "/api/v1/trials/enumerate").EmployeeId, "this employee's");
                string frame = host.Screen();
                TuiCase.Contains(frame, "Shadow run", "kind");
                TuiCase.Contains(frame, "3/4", "counts");
                AssertTrue(screen.VisibleActions().Contains("Stop Trial"), "a running trial can stop");
                screen.RunAction("stop-trial");
                FormModal form = Form(host);
                TuiCase.Contains(host.Screen(), "The revision is rolled back", "says what stopping does");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/trials/trl_1/stop"), "nothing yet");
                Field<InputField>(form, "Reason (optional)").Value = "enough";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/trials/trl_1/stop") == 1, "stopped");
                AssertEqual("enough", stub.LastBody<TrialStopRequest>("POST", "/api/v1/trials/trl_1/stop").Reason, "reason");
            }));

            cases.Add(TuiCase.Sync(Suite, "draft_revision_tried", "A draft revision is tried as a shadow run after the confirmation", () =>
            {
                StubHttpHandler stub = TuiOrganizationSuite.Server();
                EmployeeRevision draft = new EmployeeRevision { Id = "erv_3", EmployeeId = "emp_worker", Number = 3, State = EmployeeRevisionStateEnum.Draft, Reason = "Third words", Definition = new EmployeeDefinition { Description = "Third" } };
                string first = ArmadaJson.Serialize(new EmployeeRevision { Id = "erv_1", EmployeeId = "emp_worker", Number = 1, State = EmployeeRevisionStateEnum.Superseded, Definition = new EmployeeDefinition() });
                string second = ArmadaJson.Serialize(new EmployeeRevision { Id = "erv_2", EmployeeId = "emp_worker", Number = 2, State = EmployeeRevisionStateEnum.Active, Definition = new EmployeeDefinition() });
                stub.Json("POST", "/api/v1/employees/emp_worker/revisions/enumerate", TuiEntityFixtures.Page(ArmadaJson.Serialize(draft), second, first));
                stub.Json("POST", Worker + "/trials", "{\"Id\":\"trl_2\",\"EmployeeId\":\"emp_worker\",\"RevisionNumber\":3}");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_worker?tab=history");
                EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Entity != null && screen.Revisions.Grid.Rows.Count == 3, "revisions", 15000);
                AssertTrue(screen.VisibleActions().Contains("Try This Revision"), "a draft can be tried");
                screen.Revisions.Grid.MoveCursor(1);
                AssertFalse(screen.VisibleActions().Contains("Try This Revision"), "the one in use cannot");
                screen.Revisions.Grid.MoveCursor(-1);
                screen.RunAction("try-revision");
                FormModal form = Form(host);
                Field<InputField>(form, "Share of missions (%)").Value = "0";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter a share from 1 to 100."), "a share is checked");
                SelectField<string> kind = Field<SelectField<string>>(form, "How to try it");
                kind.Choose(kind.Options.First(o => o.Value == "Shadow"));
                AssertFalse(Field<InputField>(form, "Share of missions (%)").Visible, "no share for a shadow run");
                Field<InputField>(form, "Missions to replay").Value = "5";
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Start this trial?"), "the confirmation\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "replays 5 finished missions", "what it does");
                AssertEqual(0, stub.CountFor("POST", Worker + "/trials"), "nothing yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Worker + "/trials") == 1, "started");
                TrialStartRequest body = stub.LastBody<TrialStartRequest>("POST", Worker + "/trials");
                AssertEqual(3, body.RevisionNumber, "revision");
                AssertEqual(RetuneTrialKindEnum.Shadow, body.Options.Kind, "kind");
                AssertEqual(5, body.Options.ReplayCount ?? 0, "replays");
            }));

            cases.Add(TuiCase.Sync(Suite, "words_translated", "Every phrase of the tree actions, the Directory and the trials is in every catalog locale", () =>
            {
                string path = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json");
                I18nCatalog? catalog = ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(path));
                AssertNotNull(catalog, "catalog");
                List<string> missing = new List<string>();
                foreach (KeyValuePair<string, I18nLocalePack> locale in catalog!.Locales)
                {
                    foreach (string phrase in Phrases)
                    {
                        string? text = Lookup(locale.Value, phrase);
                        if (text == null) missing.Add(locale.Key + ": " + phrase);
                        else if (String.IsNullOrWhiteSpace(text)) missing.Add(locale.Key + " (empty): " + phrase);
                        else
                        {
                            foreach (string token in new[] { "{{name}}", "{{from}}", "{{to}}", "{{count}}", "{{successor}}", "{{number}}", "{{percent}}" })
                                if (phrase.Contains(token, StringComparison.Ordinal) && !text!.Contains(token, StringComparison.Ordinal)) missing.Add(locale.Key + " (" + token + " lost): " + phrase);
                        }
                    }
                }

                AssertTrue(catalog.Locales.Count >= 8, "locales: " + catalog.Locales.Count);
                if (missing.Count > 0) throw new AssertionException("untranslated: " + String.Join("; ", missing));
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI organization actions", cases: cases);
        }

        /// <summary>
        /// The phrases this item added, each of which every shipped locale translates.
        /// </summary>
        internal static readonly string[] Phrases = new[]
        {
            "Hire",
            "Move",
            "Move To",
            "Hire, move, freeze, retire",
            "New manager",
            "No manager (top of the tree)",
            "Everyone below it moves with it.",
            "Choose a different manager.",
            "The move is refused",
            "Move this employee?",
            "{{name}} moved.",
            "The employee could not be moved.",
            "Who takes its reports",
            "Its manager",
            "The retirement is refused",
            "The employee could not be retired.",
            "A retired employee takes no new work until a person brings it back. Its record, its revisions and its missions stay, and its name stays taken.",
            "Bring back",
            "Bring {{name}} back?",
            "It takes work again with the definition it had, under its old manager if that one still works here. Permissions that stopped stay stopped, and the employees that moved stay where they are.",
            "{{name}} is back.",
            "The employee could not be brought back.",
            "Title (optional)",
            "None, I choose the duties",
            "Reports to",
            "A hire inside the limits happens at once; one outside them goes to Needs You for a person to approve.",
            "Enter a name.",
            "Choose a template or at least one duty.",
            "The hire is refused",
            "Hire this employee?",
            "Send this hire request?",
            "{{name}} is hired.",
            "The hire waits in Needs You for a person to approve it.",
            "The employee could not be hired.",
            "Send",
            "{{name}} moves from {{from}} to {{to}}.",
            "{count, plural, one {# employee below it moves with it.} other {# employees below it move with it.}}",
            "No permission is taken back.",
            "Permissions taken back, because the new manager cannot pass them on:",
            "It cannot move:",
            "{{name}} takes no new work. Its inbox closes, its permissions stop, and every record stays.",
            "It has no direct reports.",
            "Its direct reports move to {{successor}}:",
            "Work that is not finished:",
            "Permissions that stop with it:",
            "Standing orders it holds: {{count}}.",
            "Secret grants it holds: {{count}}.",
            "It cannot be retired:",
            "not given",
            "given narrower than asked",
            "It is hired now.",
            "It goes to Needs You as a hire request, for a person to approve.",
            "It is refused.",
            "the top of the tree",
            "Find an employee by what it does, and see how to reach it.",
            "Name, title or words...",
            "Any",
            "Skill",
            "Skills",
            "How to reach it",
            "No employee matches.",
            "No trials yet. A draft revision is tried from the Revisions list.",
            "Trials",
            "Shadow run",
            "New revision",
            "Before",
            "Better",
            "Worse",
            "Inconclusive",
            "Trial of revision {{number}}",
            "How to try it",
            "Trial: a share of real missions use it",
            "Shadow run: replay finished missions; nothing is written",
            "Share of missions (%)",
            "Missions that end the trial",
            "Missions to replay",
            "Try this revision",
            "Try This Revision",
            "Read Trial",
            "Stop Trial",
            "Enter a share from 1 to 100.",
            "Enter a number of missions from 1 to 200.",
            "Start this trial?",
            "The trial started.",
            "The trial could not be started.",
            "Stop the trial of revision {{number}}? The revision is rolled back and the one before it is used again.",
            "The trial stopped.",
            "{{percent}}% of missions, until {{count}} have finished.",
            "{{percent}}% of the missions of {{name}} use revision {{number}} until {{count}} have finished; then the better revision stays.",
            "Revision {{number}} replays {{count}} finished missions of {{name}}. Nothing it does is written or landed."
        };

        private static string? Lookup(I18nLocalePack pack, string phrase)
        {
            if (pack.Phrases != null && pack.Phrases.TryGetValue(phrase, out string? text)) return text;
            if (pack.Terms != null && pack.Terms.TryGetValue(phrase, out string? term)) return term;
            return null;
        }

        private static MovePreview MovePreview()
        {
            MovePreview preview = new MovePreview { EmployeeId = "emp_worker", EmployeeName = "Worker", FromManagerId = "emp_lead", FromManagerName = "Lead", ToManagerId = "emp_root", ToManagerName = "Armada", Moving = 1 };
            preview.AuthorityLost.Add(new AuthorityChange { ItemId = "aut_1", EmployeeId = "emp_worker", EmployeeName = "Worker", Kind = AuthorityKindEnum.Hire, Reason = "" });
            return preview;
        }

        private static StubHttpHandler HireServer(HireOutcomeEnum outcome)
        {
            StubHttpHandler stub = TuiOrganizationSuite.Server();
            Employee hired = new Employee("Scribe", "employee.worker") { ParentEmployeeId = "emp_lead" };
            hired.Duties = new List<DutyEnum> { DutyEnum.Record };
            HirePreview preview = new HirePreview { Outcome = outcome, Employee = hired, Message = outcome == HireOutcomeEnum.Refused ? "Span 12 reached." : null };
            stub.Json("POST", "/api/v1/employees/hire/preview", ArmadaJson.Serialize(preview));
            stub.Json("POST", "/api/v1/employees/hire", ArmadaJson.Serialize(new HireResult { Outcome = outcome, Employee = hired, Message = "ok" }));
            stub.Page("/api/v1/employee-templates/enumerate", "[{\"Id\":\"etp_writer\",\"Name\":\"technical-writer\",\"Title\":\"Technical Writer\"}]");
            return stub;
        }

        private static Employee Retired(string userId)
        {
            return new Employee("Worker", "employee.worker") { Id = "emp_worker", ParentEmployeeId = "emp_lead", TenantId = "ten_default", UserId = userId, Status = EmployeeStatusEnum.Retired };
        }

        private static StubHttpHandler RetiredServer(string userId)
        {
            StubHttpHandler stub = TuiOrganizationSuite.Server();
            string worker = ArmadaJson.Serialize(Retired(userId));
            OrganizationTreeNode root = new OrganizationTreeNode(new Employee("Armada", "employee.worker") { Id = "emp_root" }, 0);
            root.Reports.Add(new OrganizationTreeNode(Retired(userId), 1));
            stub.Json("GET", "/api/v1/organization/tree", TuiEntityFixtures.Page(ArmadaJson.Serialize(root)));
            stub.Page("/api/v1/employees/enumerate", "[" + worker + "]");
            stub.Json("GET", Worker, worker);
            stub.Json("POST", Worker + "/restore", "{\"Kind\":\"Restore\"}");
            return stub;
        }

        private static void AssertRestores(TuiTestHost host, StubHttpHandler stub)
        {
            host.Press("u");
            AssertTrue(host.WaitForText("Bring Worker back?"), "the confirmation\n" + host.Screen());
            TuiCase.Contains(host.Screen(), "Permissions that stopped stay stopped", "what does not come back");
            host.Press("n");
            host.SettleRequests();
            AssertEqual(0, stub.CountFor("POST", Worker + "/restore"), "declined");
            host.Press("u");
            AssertTrue(host.WaitForText("Bring Worker back?"), "asked again");
            host.Press("y");
            TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Worker + "/restore") == 1, "brought back");
            AssertTrue(TuiToasts.WaitForSuccess(host, "Worker is back."), "said");
        }

        private static void OnWorker(TuiTestHost host)
        {
            OrgTreeScreen screen = TuiEntityFixtures.Screen<OrgTreeScreen>(host);
            TuiEntityFixtures.WaitFor(host, () => screen.Tree.Current != null, "tree", 15000);
            host.Press("end");
            AssertEqual("emp_worker", screen.Tree.Current!.Employee.Id, "on the worker");
        }

        private static FormModal Form(TuiTestHost host)
        {
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "form\n" + host.Screen());
            return (FormModal)host.App.Modals.Top!;
        }

        private static T Field<T>(FormModal form, string label) where T : class
        {
            return (form.Form.Rows.First(r => r.Label == label).Field as T) ?? throw new AssertionException("field " + label);
        }
    }
}
