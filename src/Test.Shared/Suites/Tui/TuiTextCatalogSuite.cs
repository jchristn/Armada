namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Armada.Tui.Theming;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using TUIKit.Testing;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every text the terminal UI shows comes from the translation catalog in every shipped locale. The sources are read
    /// with <see cref="TuiTextScanner"/>; what may stay English is in <see cref="TuiTextAllowlist"/>, with the reason.
    /// </summary>
    public sealed class TuiTextCatalogSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.TextCatalog";
        private static readonly Regex _Placeholder = new Regex(@"\{\{[^}]+\}\}", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(2));

        // Enum values the TUI writes as words (EnumWords, StatusBadge, EntityUi.Badge). Runtime and model provider names and
        // the effort and priority codes (XS, P0) read the same in every language.
        private static readonly Type[] _ShownEnums =
        {
            typeof(AgentTaskCallerKindEnum), typeof(AgentTaskKindEnum), typeof(ApprovalTimeoutDecisionEnum), typeof(AuthorityItemStateEnum),
            typeof(BatteryRunStatusEnum), typeof(BlackBoxCaptureModeEnum), typeof(BlackBoxCascadeEdgeKindEnum), typeof(BlackBoxConfidenceEnum),
            typeof(BlackBoxConfigSourceEnum), typeof(BlackBoxDetectionGapEnum), typeof(BlackBoxNoteAuthorKindEnum), typeof(BlackBoxPhaseEnum),
            typeof(BlackBoxResolutionEnum), typeof(BlackBoxSelfHealableEnum), typeof(BlackBoxSeverityEnum), typeof(BlackBoxStepEnum),
            typeof(BlackBoxTimelineSourceEnum), typeof(BlackBoxTriageEnum), typeof(BranchCleanupPolicyEnum), typeof(CaptainStateEnum),
            typeof(CaptainTierEnum), typeof(CheckRunSourceEnum), typeof(CheckRunStatusEnum), typeof(CheckRunTypeEnum),
            typeof(CredentialKindEnum), typeof(DeploymentStatusEnum), typeof(DeploymentVerificationStatusEnum), typeof(DoctorCheckStatusEnum),
            typeof(EmployeePriorityAvailabilityEnum), typeof(EmployeePriorityExhaustionEnum), typeof(EmployeeStatusEnum), typeof(EndpointHealthStatusEnum),
            typeof(EnvironmentKindEnum), typeof(FleetActionKindEnum), typeof(FreezePlacerEnum), typeof(GitChangeKindEnum),
            typeof(HarborConnectionStatusEnum), typeof(IncidentSeverityEnum), typeof(IncidentStatusEnum), typeof(InferenceStreamingModeEnum),
            typeof(JobKindEnum), typeof(JobStatusEnum), typeof(JudgeStrengthPolicyEnum), typeof(LandingModeEnum),
            typeof(LineageStateEnum), typeof(MemoryTypeEnum), typeof(MergeStatusEnum), typeof(MissionFailureKindEnum),
            typeof(MissionModeEnum), typeof(MissionStatusEnum), typeof(ModelEndpointAuthTypeEnum), typeof(ModelEndpointKindEnum),
            typeof(ModelProbeDepthEnum), typeof(ModelProbeKindEnum), typeof(ModelProbeOutcomeEnum), typeof(ModelProbeRunStatusEnum),
            typeof(ObjectiveBacklogStateEnum), typeof(ObjectiveKindEnum), typeof(ObjectiveStatusEnum), typeof(ProjectProfileScopeEnum),
            typeof(ProposalStatusEnum), typeof(ReadinessSeverityEnum), typeof(ReleaseStatusEnum), typeof(RemoteTunnelStateEnum),
            typeof(RetuneTrialOutcomeEnum), typeof(RetuneTrialStateEnum), typeof(ReviewDenyActionEnum), typeof(RunbookExecutionStatusEnum),
            typeof(RuntimeFailureKindEnum), typeof(RuntimeLoginModeEnum), typeof(ScopeEnum),
            typeof(StageDispositionEnum), typeof(StandingOrderStateEnum), typeof(UsageSelectionBandEnum), typeof(VesselCleanupItemStatusEnum), typeof(VesselCleanupResourceTypeEnum),
            typeof(VesselHealthStatusEnum), typeof(VoyageStatusEnum), typeof(WorkflowInputReferenceProviderEnum), typeof(WorkflowProfileResolutionModeEnum),
            typeof(WorkflowProfileScopeEnum), typeof(Armada.Tui.Input.CommandMenuEnum), typeof(Armada.Tui.Services.NotificationSeverityEnum), typeof(Armada.Tui.Widgets.StatusSeverityEnum),
            typeof(Armada.Tui.Widgets.TriStateEnum)
        };

        // Values that are the name of a product.
        private static readonly HashSet<string> _Names = new HashSet<string>(StringComparer.Ordinal) { "Armada", "AwsSecretsManager", "AzureKeyVaultSecret", "HashiCorpVault", "OnePassword" };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "text_is_in_the_catalog", "Every text in the TUI sources is in the catalog of every locale or on the allowlist with a reason", () =>
            {
                List<TuiTextLiteral> literals = Sources();
                AssertTrue(literals.Count > 10000, "read " + literals.Count + " literals");
                TuiTextRules rules = new TuiTextRules(Catalog());
                None(rules.NotInCatalog(literals), "Add the text to every locale of src/Armada.Core/Resources/i18n/armada.json (docs/LOCALIZATION.md), or to TuiTextAllowlist with a reason if it is not prose");
            }));

            cases.Add(TuiCase.Sync(Suite, "text_is_translated_where_drawn", "No text is joined to other text or has values written into it without asking the catalog", () =>
            {
                None(new TuiTextRules(Catalog()).DrawnRaw(Sources()), "Write one sentence with {{name}} placeholders and pass it to T(...)");
            }));

            cases.Add(TuiCase.Sync(Suite, "allowlist_is_used", "Every allowlist entry has a reason and still matches something", () =>
            {
                List<TuiTextLiteral> literals = Sources();
                TuiTextRules rules = new TuiTextRules(Catalog());
                rules.NotInCatalog(literals);
                rules.DrawnRaw(literals);
                None(rules.UnusedAllowances(), "Remove the entry from TuiTextAllowlist");
                foreach (IReadOnlyDictionary<string, string> part in new[] { TuiTextAllowlist.Files, TuiTextAllowlist.Members, TuiTextAllowlist.Texts, TuiTextAllowlist.Calls })
                    foreach (KeyValuePair<string, string> entry in part) AssertTrue(entry.Value.Length > 3, "reason for " + entry.Key);
            }));

            cases.Add(TuiCase.Sync(Suite, "entity_labels_compose", "\"New <kind>\" and \"Delete <kind>\" of every entity screen are in the catalog", () =>
            {
                TuiTextRules rules = new TuiTextRules(Catalog());
                List<string> labels = Sources().Where(l => l.Member == "EntityLabel" && l.File.StartsWith("Screens/", StringComparison.Ordinal)).Select(l => l.Text.Split('|')[0]).Distinct().ToList();
                AssertTrue(labels.Count >= 15, "found " + labels.Count + " labels");
                None(labels.SelectMany(l => new[] { l, "New " + l, "Delete " + l }).Where(t => rules.Missing(t).Count > 0), "Add the text to every locale");
            }));

            cases.Add(TuiCase.Sync(Suite, "shown_enum_values", "Every value of the enums the TUI writes as words is in the catalog", () =>
            {
                TuiTextRules rules = new TuiTextRules(Catalog());
                None(_ShownEnums.SelectMany(t => Enum.GetNames(t).Where(n => !_Names.Contains(n) && rules.Missing(n).Count > 0).Select(n => t.Name + "." + n)), "Add the value to every locale");
            }));

            cases.Add(TuiCase.Sync(Suite, "placeholders_kept", "A translation has the placeholders of its English text and no others", () =>
            {
                List<string> problems = new List<string>();
                foreach (KeyValuePair<string, I18nLocalePack> locale in Catalog().Locales)
                    foreach (KeyValuePair<string, string> phrase in locale.Value.Phrases!)
                        if (phrase.Key.Contains(' ') && !Placeholders(phrase.Key).SetEquals(Placeholders(phrase.Value))) problems.Add(locale.Key + " \"" + phrase.Key + "\"");
                None(problems, "Keep every {{name}} as it is");
            }));

            cases.Add(TuiCase.Sync(Suite, "longer_translations_get_room", "A longer translation widens a label or a grid column, and a long dialog footer keeps the key that closes it", () =>
            {
                LocalizationService loc = new LocalizationService();
                loc.SetCatalog(Catalog());
                loc.SetLocale("it");
                OpsDocument doc = new OpsDocument(ThemePalettes.Dark(), loc) { LabelWidth = 10 };
                string line = doc.Field("Test Exit Code", "0").Lines[0].ToPlainString();
                AssertEqual(loc.T("Test Exit Code") + " 0", line, "label of a document");

                ArmadaGrid<TestGridRow> grid = new ArmadaGrid<TestGridRow>(r => r.Id);
                grid.AddColumn(new GridColumn<TestGridRow>("name", "Name", r => r.Name) { Pinned = true });
                grid.AddColumn(new GridColumn<TestGridRow>("count", "Exit code", r => "0") { Width = 9 });
                grid.Localizer = loc;
                grid.SetLocalRows(new List<TestGridRow> { new TestGridRow { Id = "r1", Name = "Row 1" } });
                string header = Snapshot.RenderWidget(grid, 80, 3);
                AssertTrue(header.Contains(loc.T("Exit code"), StringComparison.Ordinal), "column title: " + header);

                const string hints = " Enter Save and close  Ctrl+A Select all of them  Esc Cancel ";
                AssertEqual(hints, ArmadaDialog.FitHints(hints, 80), "a footer that fits");
                AssertEqual(" Enter Save and close  Esc Cancel ", ArmadaDialog.FitHints(hints, 40), "a footer that does not");
            }));

            cases.Add(TuiCase.Sync(Suite, "new_text_is_caught", "The rules report a new text and leave keys, argument names and allowed text alone", () =>
            {
                const string source = "class S { void Build() { Button(T(\"Frobnicate the gizmo\")); form.Text(\"Gizmo count\", v); form.Text(\"Set A Gizmo\", w); Draw(\"Total \" + count); Draw($\"{n} gizmos left over\");"
                    + " T(Context, \"Cancel\", \"gizmo\", id); Find(\"gizmo\"); if (x == \"Some Gizmo\") throw new InvalidOperationException(\"Gizmo is not set.\"); Hint = \" Enter \" + T(\"Close\"); } }";
                List<TuiTextLiteral> literals = TuiTextScanner.Source("Screens/S.cs", source);
                TuiTextRules rules = new TuiTextRules(Catalog());
                string missing = String.Join("\n", rules.NotInCatalog(literals));
                AssertTrue(missing.Contains("Frobnicate the gizmo", StringComparison.Ordinal), "text in T: " + missing);
                AssertTrue(missing.Contains("Gizmo count", StringComparison.Ordinal), "text passed to a widget: " + missing);
                AssertTrue(missing.Contains("Set A Gizmo", StringComparison.Ordinal), "words around a single letter: " + missing);
                AssertEqual(3, missing.Split('\n').Length, "nothing else: " + missing);
                string raw = String.Join("\n", rules.DrawnRaw(literals));
                AssertTrue(raw.Contains("Total ", StringComparison.Ordinal) && raw.Contains("gizmos left over", StringComparison.Ordinal), "joined text: " + raw);
                AssertEqual(2, raw.Split('\n').Length, "nothing else joined: " + raw);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI: text in the catalog", cases: cases);
        }

        private static List<TuiTextLiteral> Sources()
        {
            return TuiTextScanner.Folder(Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Tui"));
        }

        private static I18nCatalog Catalog()
        {
            string json = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json"));
            I18nCatalog? catalog = JsonSerializer.Deserialize<I18nCatalog>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            AssertTrue(catalog != null && catalog.Locales.Count >= 8, "catalog locales");
            return catalog!;
        }

        private static HashSet<string> Placeholders(string text)
        {
            return _Placeholder.Matches(text).Select(m => m.Value).ToHashSet(StringComparer.Ordinal);
        }

        private static void None(IEnumerable<string> problems, string remedy)
        {
            List<string> list = problems.ToList();
            if (list.Count > 0) throw new AssertionException(list.Count + " problem(s). " + remedy + ":\n" + String.Join("\n", list.Take(40)));
        }
    }
}
