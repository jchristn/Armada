namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Plans;
    using Armada.Tui.Screens.Tools;
    using Armada.Tui.Screens.Workspaces;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// UX pass of plan review, artifacts, tool servers and scratch workspaces (AG-6.32) at 80x24 and 120x40: long text, many rows, every
    /// confirmation read to its end, and every phrase in every catalog locale. Frames are written to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class TuiPlanningUxSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.PlanningUx";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(TuiCase.Sync(Suite, "no_estimate_summary", "A plan whose slices have no estimate says so, instead of that they were not checked", () =>
            {
                Armada.Client.Localization.LocalizationService loc = new Armada.Client.Localization.LocalizationService();
                PlanFitReport report = new PlanFitReport { Fits = true, Result = SliceFitResultEnum.Unknown };
                report.Slices.Add(new SliceFit { Slice = 1, Result = SliceFitResultEnum.Unknown });
                AssertEqual("1 slice has no estimate, so its size is not checked", PlanSliceText.Summary(loc, report));
                report.Slices.Add(new SliceFit { Slice = 2, Result = SliceFitResultEnum.Unknown, Estimate = new SliceEstimate { Files = 2 } });
                AssertEqual("2 of 2 slices not checked for size", PlanSliceText.Summary(loc, report));
            }));
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                string suffix = width + "x" + height;

                cases.Add(TuiCase.Sync(Suite, "plan_" + suffix, "A plan with many long slices: the marks stay readable and the reason can be read to its end at " + suffix, () =>
                {
                    StubHttpHandler stub = TuiPlanningFixtures.Server();
                    using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/plans/" + TuiPlanningFixtures.PlanId, width, height))
                    {
                        AssertTrue(host.WaitForText("Add the export"), "slices\n" + host.Screen());
                        string frame = TuiUxCaptureSuite.Save(host, "plan-" + suffix);
                        foreach (string text in new[] { "Engineer", "Fits", "Too large", "Small one" }) TuiCase.Contains(frame, text, "who and the mark");
                        host.Press("down");
                        TuiUxCaptureSuite.Save(host, "plan-too-large-" + suffix);
                        TuiCase.Contains(host.Screen(), "Too large", "why");
                        host.Press("w");
                        TuiOutsideFixtures.Form(host);
                        host.SettleRequests();
                        TuiUxCaptureSuite.Save(host, "plan-change-" + suffix);
                    }

                    PlanFitReport many = TuiPlanningFixtures.Plan();
                    SliceFit large = many.Slices[1];
                    many.Slices.Clear();
                    many.Findings.Clear();
                    for (int i = 1; i <= 40; i++)
                    {
                        SliceFit copy = ArmadaJson.Deserialize<SliceFit>(ArmadaJson.Serialize(large))!;
                        copy.Slice = i;
                        copy.Title = "Move table " + i + " of the invoices, its readers, its writers and every report that still reads the old columns by name";
                        copy.EmployeeName = "Principal Data Platform Engineer for Billing and Settlement";
                        many.Slices.Add(copy);
                    }

                    stub.Json("GET", "/api/v1/plans/" + TuiPlanningFixtures.PlanId + "/fit", ArmadaJson.Serialize(many));
                    using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/plans/" + TuiPlanningFixtures.PlanId, width, height))
                    {
                        AssertTrue(host.WaitForText("40 of 40 slices do not fit"), "summary\n" + host.Screen());
                        TuiCase.Contains(TuiUxCaptureSuite.Save(host, "plan-many-" + suffix), "Too large", "the mark stays");
                        host.Press("end");
                        TuiCase.Contains(host.Screen(), "Move table 40", "the last is reached");
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "question_" + suffix, "Dispatching without a repository, the mission and its answer at " + suffix, () =>
                {
                    StubHttpHandler stub = TuiPlanningFixtures.Server();
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/missions", width, height);
                    host.SettleRequests();
                    host.Press("N");
                    TuiOutsideFixtures.Form(host);
                    host.SettleRequests();
                    string form = TuiUxCaptureSuite.Save(host, "no-repository-" + suffix);
                    TuiCase.Contains(form, "What to do", "the question");
                    host.Press("esc");
                    foreach (KeyValuePair<string, string> page in new Dictionary<string, string>
                    {
                        { "/missions/" + TuiPlanningFixtures.QuestionId, "answer.md" }, { "/artifacts", "offers.csv" }, { "/artifacts/atf_report", "12 percent less" }, { "/artifacts/atf_table", "Ready, signed" }, { "/artifacts/atf_picture", "chart.png" },
                        { "/vessels?tab=workspace&section=scratch", "Researcher" }, { "/workspace/scratch/swk_1", "summary.md" }
                    })
                    {
                        host.Tui.Context.Navigate(page.Key);
                        AssertTrue(host.WaitForText(page.Value), page.Key + "\n" + host.Screen());
                        host.SettleRequests();
                        TuiUxCaptureSuite.Save(host, "work" + Regex.Replace(page.Key, "[^a-z0-9]+", "-") + "-" + suffix);
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "tools_" + suffix, "Tool servers, the form, and what a writing server is refused at " + suffix, () =>
                {
                    StubHttpHandler stub = TuiPlanningFixtures.Server();
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/configuration?tab=tool-servers", width, height);
                    AssertTrue(host.WaitForText("tickets"), "list\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "tool-servers-" + suffix);
                    host.Press("n");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "tool-server-form-" + suffix);
                    TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "files";
                    TuiOutsideFixtures.Field<InputField>(form, "Command").Value = "files-mcp";
                    SelectField<ToolServerEffectClassEnum> effect = TuiOutsideFixtures.Field<SelectField<ToolServerEffectClassEnum>>(form, "What its tools can do");
                    effect.Choose(effect.Options.First(o => o.Value == ToolServerEffectClassEnum.Writes));
                    host.Press("ctrl+s");
                    Whole(host, "tool-server-confirm-" + suffix);
                    host.Press("esc");
                    host.Tui.Context.Navigate("/tool-servers/tsv_docs");
                    AssertTrue(host.WaitForText("Searches the handbook"), "page");
                    TuiUxCaptureSuite.Save(host, "tool-server-" + suffix);
                    host.Tui.Context.Navigate("/employees/emp_eng?tab=limits");
                    AssertTrue(host.WaitForText("3 files"), "limits\n" + host.Screen());
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "employee-limits-" + suffix);
                    host.Press("n");
                    TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "employee-size-form-" + suffix);
                    host.Press("esc").Press("g");
                    TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top != null && host.Screen().Contains("tickets", StringComparison.Ordinal), "choice");
                    host.Press("enter");
                    Whole(host, "tool-grant-confirm-" + suffix);
                }));
            }

            cases.Add(TuiCase.Sync(Suite, "german_80x24", "The same screens and forms in German at 80 columns", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiPlanningFixtures.Server(), "/artifacts", 80, 24);
                TuiPlanningFixtures.InGerman(host);
                foreach (KeyValuePair<string, string> page in new Dictionary<string, string>
                {
                    { "/plans/" + TuiPlanningFixtures.PlanId, "w" }, { "/missions/" + TuiPlanningFixtures.QuestionId, "" }, { "/missions", "N" }, { "/artifacts", "" }, { "/artifacts/atf_table", "" },
                    { "/configuration?tab=tool-servers", "n" }, { "/tool-servers/tsv_docs", "" }, { "/employees/emp_eng?tab=limits", "n" }, { "/vessels?tab=workspace&section=scratch", "" }, { "/workspace/scratch/swk_1", "" }
                })
                {
                    host.Tui.Context.Navigate(page.Key);
                    host.SettleRequests();
                    string name = "de" + Regex.Replace(page.Key, "[^a-z0-9]+", "-");
                    string frame = TuiUxCaptureSuite.Save(host, name);
                    foreach (string english in new[] { "Loading", "Employee", "Nothing", "Failed" }) TuiCase.NotContains(frame, english, page.Key);
                    if (page.Value.Length == 0) continue;
                    host.Press(page.Value);
                    TuiOutsideFixtures.Form(host);
                    host.SettleRequests();
                    TuiCase.NotContains(TuiUxCaptureSuite.Save(host, name + "-form"), "Save", page.Key + " form");
                    host.Press("esc");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "words_translated", "Every phrase of these screens is in every catalog locale with its placeholders", () =>
            {
                string path = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json");
                I18nCatalog catalog = ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(path)) ?? throw new AssertionException("catalog");
                AssertTrue(catalog.Locales.Count >= 8, "locales: " + catalog.Locales.Count);
                List<string> missing = new List<string>();
                foreach (KeyValuePair<string, I18nLocalePack> locale in catalog.Locales)
                {
                    foreach (string phrase in Spoken())
                    {
                        string? text = locale.Value.Phrases?.GetValueOrDefault(phrase) ?? locale.Value.Terms?.GetValueOrDefault(phrase);
                        if (String.IsNullOrWhiteSpace(text)) missing.Add(locale.Key + ": " + phrase);
                        else if (Placeholders(phrase) != Placeholders(text)) missing.Add(locale.Key + " (placeholders): " + phrase);
                    }
                }

                if (missing.Count > 0) throw new AssertionException("untranslated: " + String.Join("; ", missing));
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI plans, artifacts, tool servers and scratch UX", cases: cases);
        }

        // The confirmation on top is read to its last line, scrolling when the screen is too small for all of it.
        private static void Whole(TuiTestHost host, string name)
        {
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "confirmation\n" + host.Screen());
            ConfirmDialog confirm = (ConfirmDialog)host.App.Modals.Top!;
            TuiUxCaptureSuite.Save(host, name);
            string end = confirm.Message.TrimEnd().Split(' ', '\n').Last();
            for (int i = 0; i < 30 && !host.Screen().Contains(end, StringComparison.Ordinal); i++) host.Press("down");
            TuiCase.Contains(host.Screen(), end, "the end of the confirmation can be read");
        }

        // What the screens can say by value is read from the enums, so that a new value is caught.
        private static IEnumerable<string> Spoken()
        {
            List<string> words = new List<string>(TuiPlanningPhrases.All);
            foreach (SliceFitResultEnum result in Enum.GetValues<SliceFitResultEnum>()) words.AddRange(new[] { PlanSliceText.Fit(result), PlanSliceText.ShortFit(result) });
            foreach (SliceChoiceSourceEnum source in Enum.GetValues<SliceChoiceSourceEnum>()) words.Add(PlanSliceText.ChosenBy(source));
            foreach (RoutingChooserEnum chooser in Enum.GetValues<RoutingChooserEnum>()) words.Add(PlanSliceText.Chooser(chooser));
            foreach (ToolServerEffectClassEnum effect in Enum.GetValues<ToolServerEffectClassEnum>()) words.AddRange(new[] { ToolServerText.Effect(effect), ToolServerText.EffectMeaning(effect) });
            foreach (ToolServerHealthEnum health in Enum.GetValues<ToolServerHealthEnum>()) words.Add(ToolServerText.Health(health));
            foreach (ArtifactOriginEnum origin in Enum.GetValues<ArtifactOriginEnum>()) words.Add(ArtifactWords.Origin(origin));
            foreach (ScratchWorkspaceKindEnum kind in Enum.GetValues<ScratchWorkspaceKindEnum>()) words.Add(ScratchText.Kind(kind));
            foreach (ScratchWorkspaceStatusEnum status in Enum.GetValues<ScratchWorkspaceStatusEnum>()) words.AddRange(new[] { ScratchText.Status(status), ScratchText.NoFiles(status) ?? "Files" });
            foreach (CaptainTierEnum tier in Enum.GetValues<CaptainTierEnum>()) words.Add(tier.ToString());
            return words.Distinct();
        }

        private static string Placeholders(string text)
        {
            return String.Join(",", Regex.Matches(text, "\\{\\{[a-zA-Z]+\\}\\}").Select(m => m.Value).Distinct().OrderBy(v => v, StringComparer.Ordinal));
        }
    }
}
