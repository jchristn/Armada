namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Reflection;
    using System.Text.RegularExpressions;
    using Armada.Client;
    using Armada.Tui.Routing;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Parity enforcement (TUI_APP_PLAN.md): every dashboard route, hub tab, API client function, WebSocket event, and
    /// Server settings field has a manifest entry; implemented entries point at something that exists; every client.ts
    /// export has an ArmadaClient method; every dashboard route resolves in the TUI router. Release gate (W8.1): no entry
    /// is "planned", every "not-applicable" or "extension" entry says why in its notes, no entry names a surface the
    /// dashboard no longer has, and the generator (<c>scripts/tui/generate-parity-manifest.py</c>, also run with
    /// <c>--check</c> in CI) parses client.ts the same way as this suite.
    /// </summary>
    public sealed class TuiParitySuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Parity";

        /// <summary>
        /// Exports that speak a protocol rather than the REST API, with what a .NET caller uses in their place.
        /// </summary>
        private static readonly Dictionary<string, string> _ProtocolExports = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["streamA2AMessage"] = "A2A's HTTP binding: a .NET caller uses Voltaic.A2A's A2AClient, as armada a2a send does"
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "routes_have_entries", "Every App.tsx route is mapped, or explicitly documented as not applicable to the TUI", () =>
            {
                ParityManifest manifest = Load();
                List<string> routes = DashboardSource.Routes();
                AssertTrue(routes.Count >= 55, "parsed routes: " + routes.Count);
                Missing(manifest, "route", routes);
                foreach (string route in routes)
                {
                    ParityEntry? entry = manifest.Entries.FirstOrDefault(e => e.Kind == "route" && e.Key == route);
                    if (entry?.Status == "not-applicable")
                    {
                        AssertFalse(String.IsNullOrWhiteSpace(entry.Notes), "not-applicable route explains why: " + route);
                        continue;
                    }
                    string sample = String.Join("/", route.Split('/').Select(s => s.StartsWith(":") ? "x_1" : s));
                    RouteMatch m = Router.Resolve(sample.Length == 0 ? "/" : sample);
                    AssertFalse(ReferenceEquals(RouteTable.NotFound, m.Route), "router resolves " + route);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "tabs_have_entries", "Every hub tab has a manifest entry and a TUI tab", () =>
            {
                ParityManifest manifest = Load();
                List<string> tabs = DashboardSource.Tabs();
                AssertTrue(tabs.Count >= 37, "parsed tabs: " + tabs.Count);
                Missing(manifest, "tab", tabs);
                foreach (string tab in tabs)
                {
                    ParityEntry? entry = manifest.Entries.FirstOrDefault(e => e.Kind == "tab" && e.Key == tab);
                    if (entry?.Status == "not-applicable")
                    {
                        AssertFalse(String.IsNullOrWhiteSpace(entry.Notes), "not-applicable tab explains why: " + tab);
                        continue;
                    }
                    string page = tab.Split(':')[0];
                    string key = tab.Split(':')[1];
                    RouteMatch m = Router.Resolve(DashboardSource.HubPages[page] + key);
                    string? actual = m.Tab?.Key;
                    // CLI Tool Permissions is a Settings tab whose Requests and Rules are nested sections; its old
                    // /cli-permissions?tab= links redirect there with the old tab carried as the section.
                    // Since 2.0 it is a section (part=cli-permissions) of the Security tab.
                    if (m.Tab?.Key == "security" && m.Query.TryGetValue("part", out string? part) && part == "cli-permissions" && m.Query.TryGetValue("section", out string? section))
                        actual = RouteTable.CliPermissionSections.Find(section)?.Key;
                    // The Credentials tab is Access in 2.0; its old address opens it.
                    if (m.Tab?.ScreenName == "AccessScreen" && key == "credentials") actual = key;
                    AssertEqual(key, actual, "TUI hub tab for " + tab);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "api_exports_have_client_methods", "Every client.ts server-calling export has a manifest entry and an ArmadaClient sub-client method that names it", () =>
            {
                ParityManifest manifest = Load();
                List<string> exports = DashboardSource.ApiExports();
                AssertTrue(exports.Count >= 500, "parsed exports: " + exports.Count);
                Missing(manifest, "api", exports);
                HashSet<string> mirrored = new HashSet<string>(ClientRouteMap.ApiMethods().Select(m => m.DashboardExport).Where(n => n != null).Select(n => n!), StringComparer.Ordinal);
                List<string> missing = exports.Where(e => !mirrored.Contains(e) && !_ProtocolExports.ContainsKey(e)).ToList();
                if (missing.Count > 0) throw new AssertionException("client.ts exports without an ArmadaClient method: " + String.Join(", ", missing));
            }));

            cases.Add(TuiCase.Sync(Suite, "events_have_entries", "Every WebSocket event the dashboard handles has a manifest entry and a typed payload", () =>
            {
                ParityManifest manifest = Load();
                List<string> events = DashboardSource.Events();
                AssertTrue(events.Count >= 19, "parsed events: " + events.Count);
                Missing(manifest, "event", events);
                foreach (string ev in events) AssertNotNull(Armada.Client.Socket.ArmadaEventTypes.PayloadTypeFor(ev), "payload type for " + ev);
            }));

            cases.Add(TuiCase.Sync(Suite, "settings_have_entries", "Every Server page settings field has a manifest entry", () =>
            {
                ParityManifest manifest = Load();
                List<string> fields = DashboardSource.SettingsFields();
                AssertTrue(fields.Count >= 30, "parsed settings fields: " + fields.Count);
                Missing(manifest, "setting", fields);
            }));

            cases.Add(TuiCase.Sync(Suite, "implemented_entries_exist", "Implemented and extension entries point at code that exists", () =>
            {
                ParityManifest manifest = Load();
                HashSet<string> statuses = new HashSet<string>(manifest.Statuses);
                Assembly tui = typeof(Armada.Tui.ArmadaTuiApp).Assembly;
                foreach (ParityEntry e in manifest.Entries)
                {
                    AssertTrue(statuses.Contains(e.Status), "status " + e.Status + " for " + e.Key);
                    if (e.Status != "implemented" && e.Status != "extension") continue;
                    if (e.Tui.StartsWith("ArmadaClient.", StringComparison.Ordinal))
                    {
                        string method = e.Tui.Substring("ArmadaClient.".Length);
                        bool onClient = typeof(ArmadaClient).GetMethods(BindingFlags.Public | BindingFlags.Instance).Any(m => m.Name == method);
                        bool onArea = ClientRouteMap.ApiMethods().Any(m => m.Name == method);
                        AssertTrue(onClient || onArea, e.Tui);
                    }
                    else if (e.Tui == "Router")
                    {
                        AssertTrue(Router.Resolve(e.Key).Route.RedirectTo == null, "redirect resolved: " + e.Key);
                    }
                    else if (e.Kind == "route" && e.Status == "extension")
                    {
                        AssertNotNull(RouteTable.Find(e.Key), "extension route " + e.Key);
                    }
                    else if (e.Tui.Length > 0)
                    {
                        AssertTrue(tui.GetTypes().Any(t => t.Name == e.Tui), "TUI type " + e.Tui + " for " + e.Key);
                    }
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "no_planned_entries", "Release gate: no entry is planned; not-applicable and extension entries carry notes", () =>
            {
                ParityManifest manifest = Load();
                List<string> problems = ReleaseProblems(manifest);
                if (problems.Count > 0) throw new AssertionException("parity.json is not releasable (implement the surface or mark it not-applicable with a note): " + String.Join("; ", problems));
            }));

            cases.Add(TuiCase.Sync(Suite, "release_gate_rejects", "The release gate reports a planned entry and an exception without notes", () =>
            {
                ParityManifest manifest = new ParityManifest();
                manifest.Entries.Add(new ParityEntry { Kind = "route", Key = "/a", Status = "implemented", Tui = "Router" });
                manifest.Entries.Add(new ParityEntry { Kind = "route", Key = "/b", Status = "planned" });
                manifest.Entries.Add(new ParityEntry { Kind = "tab", Key = "X:c", Status = "not-applicable", Notes = " " });
                manifest.Entries.Add(new ParityEntry { Kind = "api", Key = "d", Status = "not-applicable", Notes = "Browser-only download" });
                manifest.Entries.Add(new ParityEntry { Kind = "route", Key = "/e", Status = "extension", Notes = "" });
                List<string> problems = ReleaseProblems(manifest);
                AssertEqual("planned: route /b|not-applicable without notes: tab X:c|extension without notes: route /e", String.Join("|", problems), "problems");
            }));

            cases.Add(TuiCase.Sync(Suite, "no_stale_entries", "Every non-extension entry names a surface the dashboard still has", () =>
            {
                ParityManifest manifest = Load();
                Dictionary<string, HashSet<string>> surfaces = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
                {
                    ["route"] = new HashSet<string>(DashboardSource.Routes(), StringComparer.Ordinal),
                    ["tab"] = new HashSet<string>(DashboardSource.Tabs(), StringComparer.Ordinal),
                    ["api"] = new HashSet<string>(DashboardSource.ApiExports(), StringComparer.Ordinal),
                    ["event"] = new HashSet<string>(DashboardSource.Events(), StringComparer.Ordinal),
                    ["setting"] = new HashSet<string>(DashboardSource.SettingsFields(), StringComparer.Ordinal),
                };
                List<string> stale = manifest.Entries
                    .Where(e => e.Status != "extension" && (!surfaces.ContainsKey(e.Kind) || !surfaces[e.Kind].Contains(e.Key)))
                    .Select(e => e.Kind + " " + e.Key).ToList();
                if (stale.Count > 0) throw new AssertionException("parity.json entries for surfaces the dashboard no longer has (run scripts/tui/generate-parity-manifest.py): " + String.Join(", ", stale));
            }));

            cases.Add(TuiCase.Sync(Suite, "generator_in_sync", "The manifest generator skips the same non-server client.ts exports as this suite", () =>
            {
                string script = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "scripts", "tui", "client_exports.py"));
                Match block = Regex.Match(script, @"NON_SERVER_EXPORTS = \{([^}]*)\}");
                AssertTrue(block.Success, "NON_SERVER_EXPORTS in client_exports.py");
                List<string> python = Regex.Matches(block.Groups[1].Value, "\"([A-Za-z_]+)\"").Select(m => m.Groups[1].Value).OrderBy(n => n, StringComparer.Ordinal).ToList();
                List<string> csharp = DashboardSource.NonServerExports.OrderBy(n => n, StringComparer.Ordinal).ToList();
                AssertEqual(String.Join(",", csharp), String.Join(",", python), "non-server exports (DashboardSource.NonServerExports vs scripts/tui/client_exports.py)");
            }));

            cases.Add(TuiCase.Sync(Suite, "manifest_embedded", "The manifest is embedded in Armada.Tui", () =>
            {
                using (Stream? s = typeof(Armada.Tui.ArmadaTuiApp).Assembly.GetManifestResourceStream("Armada.Tui.parity.json"))
                {
                    AssertNotNull(s, "embedded resource");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI parity manifest", cases: cases);
        }

        private static ParityManifest Load()
        {
            string path = Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Tui", "parity.json");
            ParityManifest? manifest = ArmadaJson.Deserialize<ParityManifest>(File.ReadAllText(path));
            AssertNotNull(manifest, "manifest");
            return manifest!;
        }

        /// <summary>
        /// Release-gate problems: planned entries, and not-applicable or extension entries without notes.
        /// </summary>
        /// <param name="manifest">Manifest.</param>
        /// <returns>Problems, empty when releasable.</returns>
        private static List<string> ReleaseProblems(ParityManifest manifest)
        {
            List<string> problems = new List<string>();
            foreach (ParityEntry e in manifest.Entries)
            {
                if (e.Status == "planned") problems.Add("planned: " + e.Kind + " " + e.Key);
                else if ((e.Status == "not-applicable" || e.Status == "extension") && String.IsNullOrWhiteSpace(e.Notes)) problems.Add(e.Status + " without notes: " + e.Kind + " " + e.Key);
            }

            return problems;
        }

        private static void Missing(ParityManifest manifest, string kind, IEnumerable<string> keys)
        {
            HashSet<string> present = new HashSet<string>(manifest.Entries.Where(e => e.Kind == kind).Select(e => e.Key), StringComparer.Ordinal);
            List<string> missing = keys.Where(k => !present.Contains(k)).Distinct().ToList();
            if (missing.Count > 0)
                throw new AssertionException("Dashboard " + kind + " surfaces with no parity.json entry (run scripts/tui/generate-parity-manifest.py): " + String.Join(", ", missing));
        }
    }
}
