namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Tui.Routing;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Router: dashboard redirects, parameters, deep-link queries, hub tabs, not found, and back/forward history.
    /// </summary>
    public sealed class TuiRouterSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Router";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "redirects", "Dashboard redirects resolve like App.tsx", () =>
            {
                AssertEqual("/missions?tab=voyages", Router.Resolve("/voyages").FullPath, "voyages");
                AssertEqual("/activity?source=events", Router.Resolve("/signals").FullPath, "signals");
                AssertEqual("/activity?source=events", Router.Resolve("/signals/sig_1").FullPath, "one signal");
                AssertEqual("/activity?source=events", Router.Resolve("/activity?source=signals").FullPath, "the Signals tab");
                AssertEqual("/server?tab=diagnostics", Router.Resolve("/doctor").FullPath, "doctor");
                AssertEqual("/", Router.Resolve("/dashboard").FullPath, "dashboard");
                AssertEqual("/inbox", Router.Resolve("/notifications").FullPath, "notifications");
                AssertEqual("/server", Router.Resolve("/settings").FullPath, "settings");
            }));

            cases.Add(TuiCase.Sync(Suite, "organization_redirects", "The old employee and persona addresses open Organization or the employee", () =>
            {
                foreach (string old in new[] { "/employees", "/personas", "/configuration?tab=personas" })
                    AssertEqual("/organization?tab=employees", Router.Resolve(old).FullPath, old);
                AssertEqual("/employees/Web%20Judge", Router.Resolve("/personas/Web%20Judge").FullPath, "a persona by name");
                AssertEqual("Web Judge", Router.Resolve("/personas/Web%20Judge").Param("id"), "the name is kept");
                AssertEqual("OrgTreeScreen", Router.Resolve("/organization").Tab?.ScreenName, "the chart is the first tab");
                AssertEqual("/organization", NavCatalog.ItemForPath("/employees/emp_1")?.To, "an employee belongs to Organization");
            }));

            cases.Add(TuiCase.Sync(Suite, "params_and_specificity", "Parameters bind and literal segments win", () =>
            {
                RouteMatch m = Router.Resolve("/missions/msn_abc");
                AssertEqual("/missions/:id", m.Route.Pattern, "pattern");
                AssertEqual("msn_abc", m.Param("id"), "id");
                AssertEqual("/voyages/create", Router.Resolve("/voyages/create").Route.Pattern, "create beats :id");
                AssertEqual("/vessels/import", Router.Resolve("/vessels/import").Route.Pattern, "import beats :id");
                AssertEqual("/executives", Router.Resolve("/ask").Route.Pattern, "the old address opens the executives");
                AssertEqual("ath_1", Router.Resolve("/conversations/ath_1").Param("conversationId"), "a conversation");
                AssertEqual("/workspace/:vesselId/:panel", Router.Resolve("/workspace/vsl_1/terminal").Route.Pattern, "two params");
            }));

            cases.Add(TuiCase.Sync(Suite, "deep_link_query", "Deep links keep their query and pick hub tabs", () =>
            {
                RouteMatch m = Router.Resolve("/vessels/health?overall=Fail");
                AssertEqual("health", m.Tab?.Key, "health tab");
                AssertEqual("Fail", m.Query["overall"], "filter kept");
                AssertEqual("merge-queue", Router.Resolve("/missions?tab=merge-queue").Tab?.Key, "tab query");
                AssertEqual("missions", Router.Resolve("/missions?tab=bogus").Tab?.Key, "unknown tab falls back");
            }));

            cases.Add(TuiCase.Sync(Suite, "not_found", "Unknown paths resolve to the not-found route", () =>
            {
                AssertTrue(ReferenceEquals(RouteTable.NotFound, Router.Resolve("/nope/at/all").Route), "not found");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "back_forward", "Back and forward walk history; navigating clears forward", () =>
            {
                Router router = new Router();
                router.Navigate("/");
                router.Navigate("/missions");
                router.Navigate("/vessels");
                AssertTrue(router.Back(), "back");
                AssertEqual("/missions", router.Current!.Path, "after back");
                AssertTrue(router.Back(), "back 2");
                AssertEqual("/", router.Current!.Path, "home");
                AssertFalse(router.Back(), "no more back");
                AssertTrue(router.Forward(), "forward");
                AssertEqual("/missions", router.Current!.Path, "after forward");
                router.Navigate("/inbox");
                AssertFalse(router.CanGoForward, "forward cleared");
                router.SelectTab("voyages");
                AssertEqual("/inbox", router.Current!.Path, "select tab ignored on non-hub");
            }));

            cases.Add(TuiCase.Sync(Suite, "tab_select_replaces", "Selecting a hub tab replaces the history entry", () =>
            {
                Router router = new Router();
                router.Navigate("/");
                router.Navigate("/missions");
                router.SelectTab("voyages");
                router.SelectTab("merge-queue");
                AssertEqual("/missions?tab=merge-queue", router.Current!.FullPath, "tab");
                router.Back();
                AssertEqual("/", router.Current!.Path, "tab flips did not flood history");
                router.Navigate("/vessels/health");
                router.SelectTab("fleets");
                AssertEqual("/vessels?tab=fleets", router.Current!.FullPath, "fixed-tab route switches to the hub");
            }));

            cases.Add(TuiCase.Sync(Suite, "consolidated_nav_redirects", "Pages that became hub tabs redirect there: /jobs, /storage, /cli-permissions (tab becomes section); /planning opens the executives and /planning/:id its conversation", () =>
            {
                RouteMatch jobs = Router.Resolve("/jobs");
                AssertEqual("/activity", jobs.Path, "jobs path");
                AssertEqual("jobs", jobs.Tab?.Key, "jobs tab");
                AssertEqual("JobsScreen", jobs.Tab?.ScreenName, "jobs screen");

                RouteMatch storage = Router.Resolve("/storage");
                AssertEqual("/server", storage.Path, "storage path");
                AssertEqual("diagnostics", storage.Tab?.Key, "storage tab");
                AssertEqual("storage", storage.Query["part"], "storage section");

                RouteMatch cli = Router.Resolve("/cli-permissions");
                AssertEqual("/server", cli.Path, "cli path");
                AssertEqual("security", cli.Tab?.Key, "cli tab");
                AssertEqual("cli-permissions", cli.Query["part"], "cli section of Security");
                AssertFalse(cli.Query.ContainsKey("section"), "no section by default");

                RouteMatch rules = Router.Resolve("/cli-permissions?tab=rules&request=cpr_1");
                AssertEqual("/server?part=cli-permissions&request=cpr_1&section=rules&tab=security", rules.FullPath, "old tab carried as section, request kept");
                AssertEqual("security", rules.Tab?.Key, "rules lands on the Security tab");

                RouteMatch request = Router.Resolve("/cli-permissions?request=cpr_9");
                AssertEqual("/server?part=cli-permissions&request=cpr_9&tab=security", request.FullPath, "request deep link");

                // 2.0.0 (AG-3.17): planning happens in a conversation. /planning opens the executives; a session's address
                // opens the conversation it became, with the same id.
                RouteMatch planning = Router.Resolve("/planning");
                AssertEqual("/executives", planning.Path, "planning");

                RouteMatch session = Router.Resolve("/planning/psn_1?from=workspace");
                AssertEqual("/conversations/psn_1", session.Path, "session path");
                AssertEqual("workspace", session.Query["from"], "query kept");

                RouteMatch tab = Router.Resolve("/dispatch?tab=planning&session=ors_2");
                AssertEqual("/conversations/ors_2", tab.Path, "old planning tab with a session");
                AssertEqual("/executives", Router.Resolve("/dispatch?tab=planning").Path, "old planning tab");
            }));

            cases.Add(TuiCase.Sync(Suite, "nav_catalog_matches_dashboard", "The sidebar sections, items, labels, and tooltips match the dashboard's lib/navModel.ts", () =>
            {
                string src = System.IO.File.ReadAllText(System.IO.Path.Combine(DashboardSource.Src(), "lib", "navModel.ts"));
                int start = src.IndexOf("export const navModelSections", StringComparison.Ordinal);
                int end = src.IndexOf("];", start, StringComparison.Ordinal);
                AssertTrue(start >= 0 && end > start, "navModelSections in navModel.ts");
                string block = src.Substring(start, end - start);
                List<string> dashboard = new List<string>();
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(block, @"label: '([A-Z]+)',|\{ to: '([^']+)', label: '([^']+)', tooltip: '([^']+)'"))
                {
                    if (m.Groups[1].Success) dashboard.Add("section " + m.Groups[1].Value);
                    else dashboard.Add(m.Groups[2].Value + " | " + m.Groups[3].Value + " | " + m.Groups[4].Value);
                }

                List<string> tui = new List<string>();
                foreach (NavSection section in NavCatalog.Sections)
                {
                    tui.Add("section " + section.Label);
                    foreach (NavItem item in section.Items) tui.Add(item.To + " | " + item.Label + " | " + item.Tooltip);
                }

                AssertEqual(String.Join("\n", dashboard), String.Join("\n", tui), "sidebar");
                AssertEqual("AGENTS,WORK,INSIGHTS,SETUP", String.Join(",", NavCatalog.Sections.Select(sec => sec.Label)), "sections in order");
                AssertEqual("/,/executives,/inbox", String.Join(",", NavCatalog.AllItems().Take(3).Select(i => i.To)), "Dashboard, Executives and Needs You lead, outside every section");
                AssertFalse(NavCatalog.Sections.Any(sec => sec.Items.Any(i => i.To == "/inbox")), "Needs You is no section item");
                AssertEqual("/inbox", NavCatalog.ItemForPath("/inbox")?.To, "Needs You owns its page");
                AssertTrue(NavCatalog.Sections.First(sec => sec.Label == "WORK").Items.Any(i => i.To == "/delivery"), "Delivery in WORK");
                AssertTrue(NavCatalog.Sections.First(sec => sec.Label == "INSIGHTS").Items.Any(i => i.To == "/activity"), "Activity in INSIGHTS");
                foreach (string gone in new[] { "/jobs", "/planning", "/storage", "/cli-permissions", "/blackbox" })
                    AssertFalse(NavCatalog.AllItems().Any(i => i.To == gone), gone + " is no sidebar item");
                AssertEqual("/activity", NavCatalog.ItemForPath("/events/evt_1")?.To, "activity owns its detail pages");
                AssertEqual("/delivery", NavCatalog.ItemForPath("/deployments/dpl_1")?.To, "delivery owns its detail pages");
                AssertEqual("/server", NavCatalog.ItemForPath("/storage")?.To, "settings owns storage");
                AssertEqual("/missions", NavCatalog.ItemForPath("/blackbox/bbx_1")?.To, "missions owns black box entries");
            }));

            cases.Add(TuiCase.Sync(Suite, "nav_shortcuts_keep_go_keys", "Black Box, Storage and CLI Tool Permissions keep Go commands; the removed Jobs and Planning shortcuts stay absent", () =>
            {
                Dictionary<string, string> expected = new Dictionary<string, string>
                {
                    ["go.storage"] = "/server?part=storage&tab=diagnostics", ["go.clipermissions"] = "/server?part=cli-permissions&tab=security",
                    ["go.blackbox"] = "/missions?tab=blackbox",
                };
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/inbox"))
                {
                    foreach (KeyValuePair<string, string> kvp in expected)
                    {
                        Armada.Tui.Input.ArmadaCommand? go = host.Tui.Context.Commands.All().FirstOrDefault(c => c.Id == kvp.Key);
                        AssertNotNull(go, kvp.Key);
                        go!.Handler();
                        AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.FullPath == kvp.Value), kvp.Key + " opens " + kvp.Value + " (now " + host.Tui.Context.Router.Current!.FullPath + ")");
                    }

                    AssertFalse(host.Tui.Context.Commands.All().Any(c => c.Id == "go.jobs"), "removed Jobs shortcut must not remain in the palette");
                    AssertFalse(host.Tui.Context.Commands.All().Any(c => c.Id == "go.planning"), "removed Planning shortcut must not remain in the palette");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "consolidated_tab_links", "TabLinks builds the new tab URLs and they open the right tab", () =>
            {
                AssertEqual("/server?part=cli-permissions&tab=security", TabLinks.CliPermissions(), "cli");
                AssertEqual("/server?part=cli-permissions&request=cpr_1&section=rules&tab=security", TabLinks.CliPermissions("cpr_1", "rules"), "cli section and request");
                AssertEqual("jobs", Router.Resolve(TabLinks.JobsPath).Tab?.Key, "jobs link");
                AssertEqual("diagnostics", Router.Resolve(TabLinks.StoragePath).Tab?.Key, "storage link");
                AssertEqual("storage", Router.Resolve(TabLinks.StoragePath).Query["part"], "storage section");
                AssertEqual("blackbox", Router.Resolve(TabLinks.BlackBoxPath).Tab?.Key, "black box link");
                AssertEqual("/missions?fingerprint=fp%201&tab=blackbox", TabLinks.BlackBox("fp 1"), "black box fingerprint link");
                AssertEqual("/missions?bbtab=fingerprints&tab=blackbox&vesselId=vsl_1", Router.Resolve("/blackbox?tab=fingerprints&vesselId=vsl_1").FullPath, "/blackbox keeps its filters; its old tab becomes bbtab");
                AssertEqual("/conversations/psn_1", Router.Resolve("/dispatch?tab=planning&session=psn_1").FullPath, "a planning session link opens the conversation it became");
                AssertEqual("/executives", Router.Resolve("/dispatch?tab=planning").Path, "the planning tab opens the executives");
                AssertEqual("/conversations/psn_2", Router.Resolve("/planning/psn_2").FullPath, "/planning/{id} opens the conversation");
                AssertEqual("/executives", Router.Resolve("/planning").Path, "/planning opens the executives");
                AssertEqual("security", Router.Resolve(TabLinks.CliPermissions("cpr_1")).Tab?.Key, "cli link");
                AssertEqual("/conversations/", Armada.Tui.Modals.CommandPaletteModal.EntityRoutes["psn_"], "palette psn_ jump");
                AssertEqual("/conversations/", Armada.Tui.Modals.CommandPaletteModal.EntityRoutes["ors_"], "palette ors_ jump");
            }));

            cases.Add(TuiCase.Sync(Suite, "settings_old_tabs_open_their_section", "Every tab Settings had before 2.0 opens its section of the five tabs, with its other values kept", () =>
            {
                Dictionary<string, string> moved = new Dictionary<string, string>
                {
                    ["/server?tab=users"] = "/server?part=users&tab=access",
                    ["/server?tab=tenants"] = "/server?part=tenants&tab=access",
                    ["/server?tab=credentials"] = "/server?tab=access",
                    ["/server?tab=vault&secret=sec_1"] = "/server?part=vault&secret=sec_1&tab=security",
                    ["/server?tab=cli-permissions&request=cpr_1"] = "/server?part=cli-permissions&request=cpr_1&tab=security",
                    ["/server?tab=auto-approve"] = "/server?part=auto-approve&tab=security",
                    ["/server?tab=guards&view=limits"] = "/server?part=guards&tab=security&view=limits",
                    ["/server?tab=chat"] = "/server?part=chat&tab=integrations",
                    ["/server?tab=notifications"] = "/server?part=notifications&tab=integrations",
                    ["/server?tab=a2a"] = "/server?part=a2a&tab=integrations",
                    ["/server?tab=storage"] = "/server?part=storage&tab=diagnostics",
                    ["/server?tab=diagnostics"] = "/server?tab=diagnostics",
                };
                foreach (KeyValuePair<string, string> kvp in moved) AssertEqual(kvp.Value, Router.Resolve(kvp.Key).FullPath, kvp.Key);
                AssertEqual("/server?part=users&tab=access", Router.Resolve("/admin/users").FullPath, "/admin/users");
            }));

            cases.Add(TuiCase.Sync(Suite, "every_route_resolves", "Every route pattern in the table resolves to itself or its redirect", () =>
            {
                foreach (RouteDefinition route in RouteTable.All)
                {
                    string path = String.Join("/", route.Segments.Select(s => s.StartsWith(":") ? "x_1" : s));
                    RouteMatch m = Router.Resolve("/" + path);
                    AssertFalse(ReferenceEquals(RouteTable.NotFound, m.Route), route.Pattern);
                    AssertTrue(m.Route.RedirectTo == null, route.Pattern + " fully redirected");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "shell_back_forward_keys", "Alt+Left/Alt+Right and Backspace navigate history in the shell", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/approvals"))
                {
                    AssertEqual("/inbox?tier=decision", host.Tui.Context.Router.Current!.FullPath, "the old address opens the decisions");
                    host.Tui.Context.Navigate("/captains");
                    host.Press("alt+left");
                    AssertEqual("/inbox", host.Tui.Context.Router.Current!.Path, "alt+left");
                    host.Press("alt+right");
                    AssertEqual("/captains", host.Tui.Context.Router.Current!.Path, "alt+right");
                    host.Press("backspace");
                    AssertEqual("/inbox", host.Tui.Context.Router.Current!.Path, "backspace");
                    AssertEqual("/inbox?tier=decision", host.Tui.Context.Prefs.Current.LastRoute, "last route persisted");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI router", cases: cases);
        }
    }
}
