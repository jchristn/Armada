namespace Test.Shared.Suites.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Services.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;
    using Armada.Core.Metrics.Charts;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Harbor app speaks the language of its setting: every text in its sources and markup is in the shared catalog in
    /// every shipped language (read with the TUI's <see cref="TuiTextScanner"/> and <see cref="TuiTextRules"/>, what may
    /// stay English in <see cref="HarborTextAllowlist"/>), a sentence with values goes through <c>HarborText.T</c>, and the
    /// setting chooses a language as VS Code's <c>armada.language</c> does.
    /// </summary>
    public sealed class HarborTextCatalogSuite : IArmadaTestSuite
    {
        private const string Suite = "Harbor.TextCatalog";
        private static readonly TimeSpan _Limit = TimeSpan.FromSeconds(2);
        private static readonly Regex _MarkupText = new Regex(@"\s(Text|Content|ToolTip\.Tip|Title|Header|PlaceholderText|Watermark|AutomationProperties\.Name)=""([^""]*)""", RegexOptions.CultureInvariant, _Limit);
        private static readonly Regex _Letters = new Regex("[A-Za-z]{2,}", RegexOptions.CultureInvariant, _Limit);

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "text_is_in_the_catalog", "Every text in the Harbor sources is in the catalog of every locale or on the allowlist with a reason", () =>
            {
                List<TuiTextLiteral> literals = Sources();
                AssertTrue(literals.Count > 1000, "read " + literals.Count + " literals");
                None(new TuiTextRules(Catalog(), TextAllowlist.Harbor).NotInCatalog(literals), "Add the text to every locale of src/Armada.Core/Resources/i18n (docs/LOCALIZATION.md), or to HarborTextAllowlist with a reason if it is not prose");
            }));

            cases.Add(TuiCase.Sync(Suite, "text_is_translated_where_drawn", "No text is joined to other text or has values written into it without HarborText.T", () =>
            {
                None(new TuiTextRules(Catalog(), TextAllowlist.Harbor).DrawnRaw(Sources()), "Write one sentence with {{name}} placeholders and pass it to HarborText.T(...)");
            }));

            cases.Add(TuiCase.Sync(Suite, "markup_text_is_in_the_catalog", "Every text in the Harbor windows' markup is in the catalog of every locale", () =>
            {
                TuiTextRules rules = new TuiTextRules(Catalog(), TextAllowlist.Harbor);
                List<string> problems = new List<string>();
                int read = 0;
                foreach (string path in Directory.EnumerateFiles(Folder(), "*.axaml"))
                {
                    foreach (Match match in _MarkupText.Matches(File.ReadAllText(path)))
                    {
                        string text = match.Groups[2].Value.Trim();
                        if (text.StartsWith('{') || text.StartsWith("http", StringComparison.Ordinal) || !_Letters.IsMatch(text) || HarborTextAllowlist.Texts.ContainsKey(text)) continue;
                        read++;
                        List<string> missing = rules.Missing(text);
                        if (missing.Count > 0) problems.Add(Path.GetFileName(path) + " \"" + text + "\" is missing from " + String.Join(", ", missing));
                    }
                }

                AssertTrue(read > 20, "read " + read + " texts");
                None(problems, "Add the text to every locale of armada.json");
            }));

            cases.Add(TuiCase.Sync(Suite, "allowlist_is_used", "Every allowlist entry has a reason and still matches something", () =>
            {
                List<TuiTextLiteral> literals = Sources();
                TuiTextRules rules = new TuiTextRules(Catalog(), TextAllowlist.Harbor);
                rules.NotInCatalog(literals);
                rules.DrawnRaw(literals);
                None(rules.UnusedAllowances().Where(k => k != "Armada Harbor"), "Remove the entry from HarborTextAllowlist");
                foreach (IReadOnlyDictionary<string, string> part in TextAllowlist.Harbor.Parts)
                    foreach (KeyValuePair<string, string> entry in part) AssertTrue(entry.Value.Length > 3, "reason for " + entry.Key);
            }));

            cases.Add(TuiCase.Sync(Suite, "new_text_is_caught", "The rules report a new label, a joined sentence and an interpolated one, and leave keys and allowed text alone", () =>
            {
                const string source = "class V { void Build() { HarborUi.Button(\"Frobnicate the gizmo\", Go, \"Gizmo help\"); _Message.Text = \"Gizmo saved to \" + path; Report($\"{n} gizmos left over\");"
                    + " Label.Text = HarborText.T(\"Saved {{count}} gizmos\", \"count\", n); if (kind == \"Some Gizmo\") throw new InvalidOperationException(\"Gizmo is not set.\"); Title = \"Armada Harbor\"; } }";
                List<TuiTextLiteral> literals = TuiTextScanner.Source("V.cs", source);
                TuiTextRules rules = new TuiTextRules(Catalog(), TextAllowlist.Harbor);
                string missing = String.Join("\n", rules.NotInCatalog(literals));
                AssertTrue(missing.Contains("Frobnicate the gizmo", StringComparison.Ordinal), "label: " + missing);
                AssertTrue(missing.Contains("Gizmo help", StringComparison.Ordinal), "tooltip: " + missing);
                AssertTrue(missing.Contains("Saved {{count}} gizmos", StringComparison.Ordinal), "sentence in T: " + missing);
                AssertEqual(4, missing.Split('\n').Length, "nothing else: " + missing);
                string raw = String.Join("\n", rules.DrawnRaw(literals));
                AssertTrue(raw.Contains("Gizmo saved to ", StringComparison.Ordinal) && raw.Contains("gizmos left over", StringComparison.Ordinal), "joined text: " + raw);
                AssertEqual(2, raw.Split('\n').Length, "nothing else joined: " + raw);
            }));

            cases.Add(TuiCase.Sync(Suite, "language_follows_the_setting", "Auto follows the system's language, a chosen language wins, and an unknown one falls back to English", () =>
            {
                LocalizationService loc = new LocalizationService();
                loc.SetCatalog(Catalog());
                AssertEqual("de", LocaleChoice.Resolve(LocaleChoice.Auto, "de-DE", loc), "auto, German system");
                AssertEqual("de", LocaleChoice.Resolve(null, "de-AT", loc), "no setting, Austrian German system");
                AssertEqual("zh-Hant", LocaleChoice.Resolve("AUTO", "zh-TW", loc), "auto, Taiwan system");
                AssertEqual("yue-Hant", LocaleChoice.Resolve("auto", "zh-HK", loc), "auto, Hong Kong system");
                AssertEqual("en", LocaleChoice.Resolve("auto", "", loc), "auto, invariant system");
                AssertEqual("en", LocaleChoice.Resolve("auto", "pl-PL", loc), "auto, a language Armada does not ship");
                AssertEqual("ja", LocaleChoice.Resolve("ja", "de-DE", loc), "chosen Japanese on a German system");
                AssertEqual("fr", LocaleChoice.Resolve(" fr ", "en-US", loc), "chosen French, with blanks");
                AssertEqual("en", LocaleChoice.Resolve("xx", "de-DE", loc), "an unknown choice");
            }));

            cases.Add(TuiCase.Sync(Suite, "language_setting_is_checked", "Only auto or the code of a shipped language may be saved", () =>
            {
                IReadOnlyList<I18nLocaleMeta> locales = Catalog().SupportedLocales;
                AssertEqual(LocaleRegistry.Locales.Count, locales.Count, "shipped languages");
                AssertTrue(LocaleChoice.IsValid("auto", locales) && LocaleChoice.IsValid("", locales) && LocaleChoice.IsValid(null, locales), "auto");
                foreach (I18nLocaleMeta meta in locales) AssertTrue(LocaleChoice.IsValid(meta.Code, locales), meta.Code);
                AssertFalse(LocaleChoice.IsValid("de-DE", locales), "an alias is resolved, not saved");
                AssertFalse(LocaleChoice.IsValid("klingon", locales), "unknown");
            }));

            cases.Add(TuiCase.Sync(Suite, "numbers_and_dates_follow_the_language", "Numbers and dates are written for the chosen language", () =>
            {
                LocalizationService loc = new LocalizationService();
                loc.SetCatalog(Catalog());
                loc.SetLocale("de");
                AssertEqual("1.234.567", loc.FormatNumber(1234567), "German number");
                loc.SetLocale("fr");
                AssertEqual("1\u202f234\u202f567", loc.FormatNumber(1234567), "French number");
                loc.SetLocale("ja");
                string date = loc.FormatDateTime(new DateTime(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc));
                AssertTrue(date.StartsWith("2026/12/", StringComparison.Ordinal), "Japanese date: " + date);
                AssertEqual("Einstellungen", Translate(loc, "de", "Settings"), "a label in German");
            }));

            cases.Add(TuiCase.Sync(Suite, "core_text_is_in_the_catalog", "The phrases Core gives the Harbor app to show (feature names, log groups, link states, chart titles, series and table columns) are in the catalog of every locale", () =>
            {
                TuiTextRules rules = new TuiTextRules(Catalog(), TextAllowlist.Harbor);
                List<string> phrases = new List<string>();
                foreach (string flag in HarborCapabilityFlags.All) phrases.Add(HarborCapabilityCatalog.Describe(flag));
                foreach (LogSource source in LogSourceCatalog.Discover(new HarborLogPaths(Path.GetTempPath()), null)) phrases.Add(source.Label);
                foreach (LogCategoryEnum category in Enum.GetValues<LogCategoryEnum>()) phrases.Add(LogSourceCatalog.CategoryLabel(category));
                foreach (HarborLinkSegmentStateEnum state in StatusStripModel.LegendStates) phrases.Add(StatusStripModel.StateLabel(state));
                HarborMetrics empty = new HarborMetrics();
                foreach (BucketChartModel chart in new[] { HarborChartMapper.Jobs(empty), HarborChartMapper.Slots(empty), HarborChartMapper.RoundTrip(empty), HarborChartMapper.Tokens(empty), HarborEmployeeCharts.Seats(empty), HarborEmployeeCharts.Tokens(empty) })
                {
                    phrases.Add(chart.Title);
                    phrases.Add(chart.RangeName);
                    phrases.AddRange(chart.Series.Select(series => series.Name));
                }

                phrases.Add(new StatusStripModel().Title);
                phrases.Add(HarborChartMapper.SlotTrend(empty).Name);
                phrases.AddRange(HarborEmployeeCharts.Columns);
                phrases.Add("No employee");
                List<string> problems = new List<string>();
                foreach (string phrase in phrases)
                {
                    List<string> missing = rules.Missing(phrase);
                    if (missing.Count > 0) problems.Add("\"" + phrase + "\" is missing from " + String.Join(", ", missing));
                }

                AssertTrue(phrases.Count > 30, "read " + phrases.Count + " phrases");
                None(problems, "Add the phrase to every locale of armada.json; the Harbor app shows it through HarborText.T");
            }));

            cases.Add(TuiCase.Sync(Suite, "open_action_is_the_verb", "A button that opens something says Open|verb, so German reads \"Öffnen\" and not the state \"Offen\"", () =>
            {
                List<string> problems = new List<string>();
                foreach (TuiTextLiteral literal in Sources())
                {
                    bool label = literal.Target == "Content" || (literal.Calls.Count > 0 && literal.Calls[0] == "Button" && literal.Argument == 0);
                    if (label && literal.Text.Trim() == "Open") problems.Add(literal.Location + " labels a button \"Open\"");
                }

                None(problems, "Label the button \"Open|verb\"; plain \"Open\" is the state of an open item");
                LocalizationService loc = new LocalizationService();
                loc.SetCatalog(Catalog());
                AssertEqual("Öffnen", Translate(loc, "de", "Open|verb"), "the action in German");
                AssertEqual("Offen", Translate(loc, "de", "Open"), "the state in German");
                AssertEqual("Open", Translate(loc, "en", "Open|verb"), "English shows the word alone");
            }));

            cases.Add(TuiCase.Sync(Suite, "core_english_is_not_shown", "The Harbor app words chart hover text, probe steps, metrics notices and runtime details itself instead of showing the English that Core and the client build", () =>
            {
                List<string> problems = new List<string>();
                foreach (string path in Directory.EnumerateFiles(Folder(), "*.cs"))
                {
                    string file = Path.GetFileName(path);
                    if (HarborTextAllowlist.Files.ContainsKey(file)) continue;
                    string[] lines = File.ReadAllLines(path);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i].TrimStart();
                        if (line.StartsWith("//", StringComparison.Ordinal)) continue;
                        foreach (KeyValuePair<string, string> rule in _CoreEnglish)
                            if (Regex.IsMatch(line, rule.Key, RegexOptions.CultureInvariant, _Limit)) problems.Add(file + ":" + (i + 1) + " " + rule.Value);
                    }
                }

                None(problems, "Word it with HarborChartText, HarborText.Say or HarborText.T");
            }));

            cases.Add(TuiCase.Sync(Suite, "core_text_harbor_shows_has_words", "The Core and client files that build sentences the Harbor app shows (URL probe, metrics notices, local Admiral, runtime detection) use catalog templates, not joined English", () =>
            {
                List<TuiTextLiteral> literals = new List<TuiTextLiteral>();
                foreach (string file in _CoreSources) literals.AddRange(TuiTextScanner.Source(file, File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "src", file))));
                AssertTrue(literals.Count > 50, "read " + literals.Count + " literals");
                TuiTextRules rules = new TuiTextRules(Catalog(), _CoreAllow);
                List<string> problems = rules.DrawnRaw(literals);
                problems.AddRange(rules.NotInCatalog(literals));
                None(problems, "Declare the sentence as a template (UrlProbeMessages, HarborMessages) and build a ServerMessage, so the Harbor app words it with HarborText.Say");
                None(rules.UnusedAllowances(), "Remove the entry from the allowlist of this case");
            }));

            cases.Add(TuiCase.Sync(Suite, "app_ships_the_catalog", "The Harbor app embeds the shared catalog and passes its language to the Admiral", () =>
            {
                string project = File.ReadAllText(Path.Combine(Folder(), "Armada.Harbor.csproj"));
                AssertTrue(project.Contains("Resources\\i18n\\*.json\" WithCulture=\"false\" LogicalName=\"Armada.Harbor.i18n.%(Filename)%(Extension)\"", StringComparison.Ordinal), "embedded catalog");
                string text = File.ReadAllText(Path.Combine(Folder(), "HarborText.cs"));
                AssertTrue(text.Contains("\"Armada.Harbor.i18n.\"", StringComparison.Ordinal), "HarborText reads it");
                string session = File.ReadAllText(Path.Combine(Folder(), "HarborSession.cs"));
                AssertTrue(session.Contains("options.AcceptLanguage = HarborText.Locale", StringComparison.Ordinal) && session.Contains("Person.AcceptLanguage = locale", StringComparison.Ordinal), "Accept-Language");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Harbor app: text in the catalog and the language setting", cases: cases);
        }

        // Calls in the Harbor sources that would put Core's or the client's English on screen.
        private static readonly IReadOnlyDictionary<string, string> _CoreEnglish = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { @"\.Summary\(\)", "shows a chart model's English summary" },
            { @"\.Tooltip\(", "shows a chart model's English hover text" },
            { @"ChartFormat\.(Value|Duration|Tokens|Span|BucketSpan)\(", "shows an English number, duration or date" },
            { @"HarborEmployeeCharts\.(Cells|NameOf)\(", "shows the employee table's English cells" },
            { @"Reference\.Label", "shows a reference line's English label" },
            { @"^(?!.*(DetailMessage|SummaryMessage)).*\b(result|step)\.(Summary|Detail)\b", "shows the URL probe's English text without its message" },
            { @"[Aa]dmiral\.Reason\b", "shows the local Admiral's English reason" },
            { @"\bresult\.Message\b", "shows the metrics feed's English notice" },
            { @"^(?!.*DetailMessage\().*\bruntime\.Detail\b", "shows the runtime detector's English detail without its message" },
            { @"=\s*metrics\.EmployeesWithheld\s*(\?\?|;)", "shows the Admiral's reason without asking the catalog" },
            { @"InvariantCulture\)\s*\+\s*""\s*(%|ms)""", "writes a number in the invariant culture with a unit" }
        };

        private static readonly string[] _CoreSources = new[]
        {
            "Armada.Core/Connectivity/UrlProbe.cs",
            "Armada.Client/Metrics/HarborMetricsFeed.cs",
            "Armada.Core/Hosting/LocalAdmiralInfo.cs",
            "Armada.Core/Harbor/HarborRuntimeDetector.cs"
        };

        private static readonly TextAllowlist _CoreAllow = new TextAllowlist(
            new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Armada.Core/Connectivity/UrlProbe.cs#BuildRequest", "the HTTP request the probe sends" }
            },
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Sec-WebSocket-Accept", "name of an HTTP header" }
            },
            new Dictionary<string, string>(StringComparer.Ordinal));

        private static string Folder()
        {
            return Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Harbor");
        }

        private static List<TuiTextLiteral> Sources()
        {
            return TuiTextScanner.Folder(Folder());
        }

        private static string Translate(LocalizationService loc, string locale, string text)
        {
            loc.SetLocale(locale);
            return loc.T(text);
        }

        private static I18nCatalog Catalog()
        {
            string json = Test.Shared.Infrastructure.CatalogFiles.Text();
            I18nCatalog? catalog = JsonSerializer.Deserialize<I18nCatalog>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            AssertTrue(catalog != null && catalog.Locales.Count >= 8, "catalog locales");
            return catalog!;
        }

        private static void None(IEnumerable<string> problems, string remedy)
        {
            List<string> list = problems.ToList();
            if (list.Count > 0) throw new AssertionException(list.Count + " problem(s). " + remedy + ":\n" + String.Join("\n", list));
        }
    }
}
