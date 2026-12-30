namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The durable guard against get-all APIs (DEPRECATION.md, Bounded, not retired): no live REST route or MCP tool
    /// returns an unpaged collection unless it is allowlisted here with the reason it is not a stored collection; every
    /// paged GET list has a POST .../enumerate form; every retired whole-list route is unregistered and answers 410 Gone
    /// naming its replacement; and the paged routes bound, normalize, and traverse pages consistently with tenant scope
    /// and REST/MCP parity.
    /// </summary>
    public sealed class CollectionSurfaceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.CollectionSurface";

        // Routes whose 200 response is a bare list, with why the list is not a stored collection.
        private static readonly Dictionary<string, string> _UnpagedListRoutes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["GET /api/v1/insights/definitions"] = "Fixed catalog of the Insights values, defined in code (InsightCatalog)",
            ["GET /api/v1/objectives/{id}/versions"] = "The versions a person approved for one objective, each by hand",
            ["GET /api/v1/evaluation-sets"] = "The battery packs a person approved in one tenant; there are few, and a person adds each",
            ["GET /api/v1/conversations/actions"] = "Fixed catalog defined in code",
            ["GET /api/v1/a2a/signing-keys"] = "A tenant's card signing keys that still verify: the active key and the ones rotated out within a2a.previousKeyDays, at most A2ACardSigning.MaxValidKeys (20)",
            ["POST /api/v1/a2a/signing-keys/rotate"] = "A tenant's card signing keys that still verify: the active key and the ones rotated out within a2a.previousKeyDays, at most A2ACardSigning.MaxValidKeys (20)",
            ["GET /api/v1/doctor"] = "One result for each check defined in code",
            ["GET /api/v1/missions/{id}/submissions"] = "One mission's newest 200 stage submissions (StageSubmissionAccessService.MaxSubmissions)",
            ["GET /api/v1/notification-endpoints/events"] = "Fixed catalog of the events an endpoint subscribes to, defined in code (NotificationEventCatalog)",
        };

        // GET routes shaped like a collection (no trailing path parameter) that are not paged, with why they are a
        // single object, a summary, or a bounded read rather than a collection of stored rows.
        private static readonly Dictionary<string, string> _SingleObjectReads = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["GET /api/v1/guards"] = "The guards, a fixed catalog, and the limits a person set for the tenant or a team; there are few, and a person sets each",
            ["GET /api/v1/guards/effective"] = "One row for each guard defined in code",
            ["GET /api/v1/organization/company-structure"] = "At most one step for each built-in employee (CompanyRole), defined in code",
            ["GET /api/v1/evaluation-sets"] = "The battery packs a person approved in one tenant; there are few, and a person adds each",
            ["GET /api/v1/executives/templates"] = "Fixed catalog defined in code",
            ["GET /api/v1/a2a/signing-keys"] = "A tenant's card signing keys that still verify: the active key and the ones rotated out within a2a.previousKeyDays, at most A2ACardSigning.MaxValidKeys (20)",
            ["GET /api/v1/objectives/{id}/versions"] = "The versions a person approved for one objective, each by hand",
            ["GET /api/v1/credentials/{id}/reveal-scope"] = "The reveal scope of one token: at most RevealScopeRequest.MaxSecrets (100) secrets",
            ["GET /api/v1/outbound/allowed-networks"] = "The tenant's outbound allow list: at most OutboundAllowedNetworksRequest.MaxNetworks (100) entries",
            ["GET /api/v1/employees/{id}/locks"] = "The locks of one employee: at most one per definition field",
            ["GET /api/v1/battery/packs/{packId}/files"] = "One text file selected by the required path query; UTF-8 content capped at 1 MiB",
            ["GET /openapi.json"] = "API document",
            ["GET /swagger"] = "API document viewer",
            ["GET /api/v1/conversations/actions"] = "Fixed catalog defined in code",
            ["GET /api/v1/whoami"] = "The caller",
            ["GET /api/v1/organization/manifest"] = "One manifest document of the organization (AG-3.12)",
            ["GET /api/v1/employees/{id}/envelopes"] = "One employee's envelopes (EmployeeEnvelopeView): at most EmployeeEnvelope.MaxPerEmployee configured, and one measured per duty and tier",
            ["GET /api/v1/employees/{id}/tool-grants"] = "One employee's tool servers (EmployeeToolGrants): at most EmployeeToolGrant.MaxPerEmployee",
            ["GET /api/v1/employees/{id}/mcp-tool"] = "The one tool an employee is offered as, or 404",
            ["GET /api/v1/employees/{id}/next-wake"] = "What wakes one employee next",
            ["GET /api/v1/executives/{id}/readiness"] = "Whether one executive can answer the caller now",
            ["GET /api/v1/credentials/{id}/approvals"] = "The approvals lent to one token, replaced as a whole (at most CollectionLimits.MaxConfigItems)",
            ["GET /api/v1/tenants/{id}/entitlements"] = "One tenant's plan limits (2.0.0)",
            ["GET /api/v1/tenants/{id}/usage"] = "One tenant's usage summary (2.0.0)",
            ["GET /api/v1/tenants/{id}/exports/{exportId}/download"] = "One export archive streamed as application/zip (2.0.0)",
            ["GET /api/v1/storage"] = "Storage snapshot with host totals; host reports page through GET /api/v1/storage/hosts",
            ["GET /api/v1/backup"] = "Backup archive download",
            ["GET /api/v1/captains/{id}/tools"] = "One captain's tool sources (at most 256) and counts; its tools are one EnumerationResult page (POST .../tools/enumerate twin)",
            ["GET /api/v1/captains/{id}/first-response"] = "One captain's observed first response (FirstResponseObservation), a single summary of at most FirstResponseObservationWindow attempts",
            ["GET /api/v1/model-endpoints/{id}/first-response"] = "One model endpoint's observed first response (FirstResponseObservation), a single summary",
            ["GET /api/v1/captains/{id}/stage-speed"] = "One captain's observed stage speed (CaptainStageSpeed): one entry per employee, at most 256",
            ["GET /api/v1/voyages/{id}/blockers"] = "One voyage's blockers (VoyageBlockerReport): at most one per stage, capped at 256 with BlockerCount the total",
            ["GET /api/v1/stage-speed"] = "Observed stage speed (StageSpeedReport): one entry per captain with completed stages, at most 1000 (CollectionLimits.MaxSummaryBuckets)",
            ["GET /api/v1/captains/{id}/log"] = "Log read bounded by lines (1-5000) with offset paging",
            ["GET /api/v1/harbors/{id}/metrics"] = "One Harbor's metrics",
            ["GET /api/v1/missions/{id}/attempts"] = "One mission's attempt history (MissionAttemptHistory), bounded by its recovery and tier-up budget",
            ["GET /api/v1/missions/{id}/flow"] = "One mission's journey (MissionFlow), at most 100 stages with Truncated and 50 linked missions with LinkCount",
            ["GET /api/v1/missions/{id}/submissions"] = "One mission's newest 200 stage submissions (StageSubmissionAccessService.MaxSubmissions)",
            ["GET /api/v1/notification-endpoints/events"] = "Fixed catalog of the events an endpoint subscribes to, defined in code (NotificationEventCatalog)",
            ["GET /api/v1/runtime-logins/discover"] = "One host's untracked login candidates, at most 256 (CollectionLimits.MaxConfigItems)",
            ["GET /api/v1/runtime-logins/{id}/sign-in"] = "One login's sign-in commands, one per shell, with fixed notes",
            ["GET /api/v1/runtime-logins/{id}/usage"] = "One login's latest usage snapshots, at most 100 (RuntimeLoginUsage.MaxCaptains)",
            ["GET /api/v1/reliability/summary"] = "Aggregated summary whose rows are paged by maxResults and skip",
            ["GET /api/v1/missions/{id}/assignment"] = "One explanation of the mission's assignment, with at most 25 captains passed over",
            ["GET /api/v1/missions/{id}/captain-selection"] = "One current-attempt/latest-retained decision summary; history is separately paginated",
            ["GET /api/v1/missions/history"] = "Aggregated summary buckets",
            ["GET /api/v1/metrics/concurrency"] = "Aggregated wait buckets (at most 48) and per-gate totals for one window",
            ["GET /api/v1/model-profiles/{id}/scorecard"] = "One profile's aggregated scorecard for one employee",
            ["GET /api/v1/model-alerts/thresholds"] = "The alert thresholds (defaults and per-employee overrides), one settings object",
            ["GET /api/v1/missions/{id}/github/pull-request"] = "One pull request",
            ["GET /api/v1/missions/{id}/landing-preview"] = "One preview",
            ["GET /api/v1/missions/{id}/blackbox"] = "The mission's current black box entry (its record is bounded by construction)",
            ["GET /api/v1/missions/{id}/blackbox/brief"] = "One Markdown brief (at most 40 KB)",
            ["GET /api/v1/voyages/{id}/blackbox"] = "The voyage's current black box entry",
            ["GET /api/v1/voyages/{id}/blackbox/brief"] = "One Markdown brief (at most 40 KB)",
            ["GET /api/v1/blackbox/{id}/brief"] = "One Markdown brief (at most 40 KB)",
            ["GET /api/v1/blackbox/{id}/download"] = "One entry's zip (at most 128 objects of bounded size)",
            ["GET /api/v1/blackbox/retention"] = "Retention status snapshot (counts and the last report)",
            ["GET /api/v1/blackbox/storage"] = "Storage status snapshot (at most one usage row per target)",
            ["GET /api/v1/blackbox/fingerprints/{fingerprint}/trend"] = "One failure mode's counts per Armada version (at most 100 versions)",
            ["GET /api/v1/releases/{id}/audit"] = "One release's record, at most 1000 acts, with Truncated",
            ["GET /api/v1/releases/{id}/workflow"] = "One workflow run",
            ["GET /api/v1/vessels/{id}/remote-protection"] = "One report",
            ["GET /api/v1/vessels/{id}/release-settings"] = "The settings of one vessel",
            ["GET /api/v1/plans/{id}/fit"] = "How one plan fits the employees its slices name; a plan has few slices",
            ["GET /api/v1/releases/{id}/run"] = "The pipeline of one release",
            ["GET /api/v1/missions/{id}/evaluate-autoland"] = "One decision",
            ["GET /api/v1/missions/{id}/diff"] = "One mission's diff",
            ["GET /api/v1/missions/{id}/log"] = "Log read bounded by lines (1-5000) with offset paging",
            ["GET /api/v1/missions/{id}/instructions"] = "One instructions file",
            ["GET /api/v1/request-history/summary"] = "Aggregated summary buckets",
            ["GET /api/v1/status"] = "Admiral status snapshot",
            ["GET /api/v1/status/health"] = "Health probe",
            ["GET /api/v1/doctor"] = "Diagnostics report",
            ["GET /api/v1/upgrade-report"] = "The report of the last upgrade; one for each server",
            ["GET /api/v1/server/rebuild/status"] = "One rebuild status",
            ["GET /api/v1/settings"] = "Settings object",
            ["GET /api/v1/runtimes/installed"] = "One host inventory whose Runtimes list holds one entry per AgentRuntimeEnum value (bounded by the enum)",
            ["GET /api/v1/usage/series"] = "Bounded chart summary: at most 20 independent series with 576 points each; no stored row collection",
            ["GET /api/v1/usage/pricing"] = "Single status object of the Weathertop rate catalog; no collection",
            ["GET /api/v1/token-usage/summary"] = "Aggregated summary buckets",
            ["GET /api/v1/runtime-logins/summary"] = "Aggregated summary: counts bounded by the status, runtime and host enums and Harbors, at most 25 attention rows",
            ["GET /api/v1/vessel-health/summary"] = "Aggregated summary",
            ["GET /api/v1/vessels/import/browse"] = "One page of one directory listing (VesselBrowseResult carries MaxResults, Skip, ContinuationToken, TotalRecords)",
            ["GET /api/v1/vessels/import/categorization/default-prompt"] = "One prompt",
            ["GET /api/v1/vessels/{id}/cleanup"] = "One vessel's cleanup inventory summary (counts); resources page through GET .../cleanup/resources",
            ["GET /api/v1/vessels/{id}/git-status"] = "One working tree status",
            ["GET /api/v1/voyages/{id}/blackbox/cascade"] = "One voyage's cascade graph, fixed at 200 nodes and 1000 edges with MissionCount and Truncated; the missions page through POST /api/v1/missions/enumerate",
            ["GET /api/v1/vessels/{id}/health"] = "One vessel's health with DependencyCount; dependencies page through GET .../health/dependencies",
            ["GET /api/v1/vessels/{id}/history/activity"] = "Aggregated commit activity buckets",
            ["GET /api/v1/vessels/{id}/history/commits"] = "Paged commit history (VesselCommitPage)",
            ["GET /api/v1/vessels/{id}/readiness"] = "One readiness report",
            ["GET /api/v1/vessels/{id}/concurrency"] = "One vessel's concurrency report: counts, the 100 busiest holding voyages and the 100 longest waits",
            ["GET /api/v1/audit/agents/export"] = "A CSV file of at most 50,000 acts; more is refused. The page is POST /api/v1/audit/agents/enumerate",
            ["GET /api/v1/employees/{id}/track-record"] = "One employee's track record: the 256 groups with the most attempts and the 256 measured last",
            ["GET /api/v1/employees/{id}/duties"] = "One employee's duties (EmployeeDuties): one entry per DutyEnum value at most",
            ["GET /api/v1/employees/{id}/agent-card"] = "One employee's Agent Card with its overrides and lint; at most 64 overridden skills and a 32 KiB card",
            ["GET /api/v1/employees/{id}/agent-card/lint"] = "One card's findings: at most one per skill and four more",
            ["GET /api/v1/insights/attention"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/organization"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/people"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/feedback"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/escalations"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/guards"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/wakes"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/a2a"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/publishing"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/capacity"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/cost"] = "One view: a fixed set of tables with at most limit rows each (500), Dropped says how many more there are, and trends of at most 100 points",
            ["GET /api/v1/insights/definitions"] = "Fixed catalog of the Insights values, defined in code (InsightCatalog)",
            ["GET /api/v1/insights/status"] = "State of the three rollup tables",
            ["GET /api/v1/insights/{view}/export"] = "One view as a file, at most 10,000 rows a table",
            ["GET /api/v1/employees/{id}/revisions/{number}/effect"] = "One comparison: seven measures and the trials of one revision",
            ["GET /api/v1/lineages/{id}/summary"] = "One record of counts for one lineage",
            ["GET /api/v1/lineages/{id}/retrospective"] = "One record of counts for one lineage, with the ids of the employees that took part",
            ["GET /api/v1/employees/{id}/skills"] = "One employee's skills, attached (at most 64) and reaching it",
            ["GET /api/v1/employees/{id}/desk"] = "One employee's desk, every list at most 25 entries (Desk.MaxEntries) with Truncated",
            ["GET /api/v1/notification-endpoints/events"] = "Fixed catalog of the events an endpoint subscribes to, defined in code (NotificationEventCatalog)",
            ["GET /api/v1/inbox/preferences"] = "One person's delivery preferences: one entry per tier and at most one per inbox kind",
            ["GET /api/v1/voyages/{id}/tree"] = "One voyage's mission tree, at most 1000 missions with TotalMissions and Truncated; the missions page through POST /api/v1/missions/enumerate",
            ["GET /api/v1/voyages/{id}/flow"] = "One voyage's journey (VoyageFlow), at most 300 stages in whole missions with MissionCount and Truncated",
            ["GET /api/v1/vessels/{id}/landing-preview"] = "One preview",
            ["GET /api/v1/artifacts/{id}/content"] = "The bytes of one artifact",
            ["GET /api/v1/workspace/scratch/{id}/tree"] = "One page of one directory of one scratch workspace (WorkspaceTreeResult)",
            ["GET /api/v1/workspace/scratch/{id}/file"] = "One file",
            ["GET /api/v1/workspace/scratch/{id}/search"] = "Search bounded by maxResults (1-1000, default 200)",
            ["GET /api/v1/workspace/vessels/{vesselId}/tree"] = "One page of one directory of one working tree (WorkspaceTreeResult carries MaxResults, Skip, ContinuationToken, TotalRecords)",
            ["GET /api/v1/workspace/vessels/{vesselId}/diff"] = "One diff",
            ["GET /api/v1/workspace/vessels/{vesselId}/file"] = "One file",
            ["GET /api/v1/workspace/vessels/{vesselId}/search"] = "Search bounded by maxResults (1-1000, default 200)",
            ["GET /api/v1/workspace/vessels/{vesselId}/changes"] = "One page of one working tree's changes (WorkspaceChangesResult carries MaxResults, Skip, ContinuationToken, TotalRecords)",
            ["GET /api/v1/workspace/vessels/{vesselId}/status"] = "One working tree status with ActiveMissionCount; missions page through GET .../active-missions",
        };

        // MCP tools named like a list that do not take paging arguments, with why.
        private static readonly Dictionary<string, string> _UnpagedListTools = new Dictionary<string, string>(StringComparer.Ordinal)
        {
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("no_rest_route_returns_an_unpaged_list", "No live REST route answers 200 with a bare list unless it is allowlisted with a reason", async () =>
            {
                List<ApiRestRoute> routes = await LiveRestAsync().ConfigureAwait(false);
                StringBuilder problems = new StringBuilder();
                foreach (ApiRestRoute route in routes)
                {
                    string key = route.Method.ToUpperInvariant() + " " + route.Route;
                    string response = route.Responses.TryGetValue("200", out string? ok) ? ok ?? "" : "";
                    bool list = response.StartsWith("List<", StringComparison.Ordinal) || response.StartsWith("IEnumerable<", StringComparison.Ordinal) || response.EndsWith("[]", StringComparison.Ordinal);
                    if (list && !_UnpagedListRoutes.ContainsKey(key)) problems.Append(key).Append(" returns ").Append(response).Append('\n');
                }

                AssertTrue(problems.Length == 0, "unpaged list routes (page them, or allowlist with a reason in CollectionSurfaceSuite):\n" + problems);
            }));

            cases.Add(Case("collection_shaped_get_routes_are_paged", "Every GET route without a trailing path parameter returns an EnumerationResult page or is an allowlisted single-object read", async () =>
            {
                List<ApiRestRoute> routes = await LiveRestAsync().ConfigureAwait(false);
                StringBuilder problems = new StringBuilder();
                foreach (ApiRestRoute route in routes.Where(r => String.Equals(r.Method, "GET", StringComparison.OrdinalIgnoreCase)))
                {
                    string last = route.Route.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? "";
                    if (last.StartsWith("{", StringComparison.Ordinal)) continue;
                    string key = "GET " + route.Route;
                    string response = route.Responses.TryGetValue("200", out string? ok) ? ok ?? "" : "";
                    if (IsPageResponse(response)) continue;
                    if (route.Route == "/api/v1/jobs") continue;
                    if (!_SingleObjectReads.ContainsKey(key)) problems.Append(key).Append(" -> ").Append(response.Length == 0 ? "(undeclared)" : response).Append('\n');
                }

                AssertTrue(problems.Length == 0, "collection-shaped GET routes that are not paged (return EnumerationResult<T>, or allowlist with a reason):\n" + problems);
            }));

            cases.Add(Case("paged_get_lists_have_post_enumerate", "Every paged GET list has a POST .../enumerate form", async () =>
            {
                List<ApiRestRoute> routes = await LiveRestAsync().ConfigureAwait(false);
                HashSet<string> keys = new HashSet<string>(routes.Select(r => r.Method.ToUpperInvariant() + " " + r.Route), StringComparer.OrdinalIgnoreCase);
                StringBuilder problems = new StringBuilder();
                foreach (ApiRestRoute route in routes.Where(r => String.Equals(r.Method, "GET", StringComparison.OrdinalIgnoreCase)))
                {
                    string response = route.Responses.TryGetValue("200", out string? ok) ? ok ?? "" : "";
                    bool paged = IsPageResponse(response) || route.Route == "/api/v1/jobs";
                    if (!paged) continue;

                    // A page of whole trees. The flat list of the same employees is POST /api/v1/employees/enumerate.
                    if (route.Route == "/api/v1/organization/tree") continue;
                    // A search across employees whose filters are all query values; the flat list is POST /api/v1/employees/enumerate.
                    if (route.Route == "/api/v1/directory") continue;
                    if (!keys.Contains("POST " + route.Route + "/enumerate")) problems.Append("GET ").Append(route.Route).Append(" has no POST ").Append(route.Route).Append("/enumerate\n");
                }

                AssertTrue(problems.Length == 0, "paged GET lists without a POST enumerate form:\n" + problems);
            }));

            cases.Add(Case("mcp_list_tools_page_and_retired_tools_are_gone", "Every list_ or search_ MCP tool takes paging arguments unless allowlisted, and no retired tool is registered", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                List<ApiMcpTool> tools = ApiSurfaceBuilder.Build(fx.Server).Mcp;
                StringBuilder problems = new StringBuilder();
                foreach (ApiMcpTool tool in tools.Where(t => t.Name.StartsWith("list_", StringComparison.Ordinal) || t.Name.StartsWith("search_", StringComparison.Ordinal) || t.Name == "enumerate"))
                {
                    if (_UnpagedListTools.ContainsKey(tool.Name)) continue;
                    if (!tool.Arguments.Any(a => a.Name == "maxResults")) problems.Append(tool.Name).Append(" has no maxResults argument\n");
                }

                foreach (string retired in RetiredSurface.Tools())
                {
                    if (tools.Any(t => t.Name == retired)) problems.Append(retired).Append(" is retired but still registered\n");
                }

                AssertTrue(problems.Length == 0, "MCP collection tools:\n" + problems);
            }));

            cases.Add(Case("users_enumerate_bounds_and_traverses_pages", "POST /users/enumerate pages a tenant's users without gaps or duplicates, normalizes invalid paging, rejects a malformed body, matches GET, and stays in the caller's tenant", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser tenantA = await E2ETenantUser.CreateAsync(fx.AuthClient, "pagea", true).ConfigureAwait(false);
                for (int i = 0; i < 4; i++) await E2ETenantUser.CreateAsync(fx.AuthClient, "pagea" + i, false, tenantA.TenantId).ConfigureAwait(false);
                E2ETenantUser tenantB = await E2ETenantUser.CreateAsync(fx.AuthClient, "pageb", true).ConfigureAwait(false);
                await E2ETenantUser.CreateAsync(fx.AuthClient, "pageb0", false, tenantB.TenantId).ConfigureAwait(false);

                using HttpClient a = tenantA.CreateClient(fx.BaseUrl);
                EnumerationResult<UserMaster> first = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate", new { MaxResults = 2 }).ConfigureAwait(false);
                long total = first.TotalRecords;
                AssertTrue(total >= 5, "tenant A has the five created users (plus any seeded admin): " + total);
                int pages = (int)Math.Ceiling(total / 2.0);
                AssertEqual(pages, PageCount.Of(first), "pages of two");
                List<string> seen = new List<string>();
                for (int page = 1; page <= pages; page++)
                {
                    EnumerationResult<UserMaster> result = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate", new { Skip = (page - 1) * 2, MaxResults = 2 }).ConfigureAwait(false);
                    AssertEqual(total, result.TotalRecords, "stable total on page " + page);
                    AssertEqual(page < pages ? 2 : (int)(total - 2 * (pages - 1)), result.Objects.Count, "rows on page " + page);
                    AssertTrue(result.Objects.All(u => u.TenantId == tenantA.TenantId), "only tenant A users");
                    seen.AddRange(result.Objects.Select(u => u.Id));
                }

                AssertEqual((int)total, seen.Distinct().Count(), "every user once across the pages: " + String.Join(",", seen));
                AssertEqual((int)total, seen.Count, "no duplicates across the pages");
                AssertTrue(seen.Contains(tenantA.UserId), "the caller is on one of the pages");

                EnumerationResult<UserMaster> past = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate", new { Skip = 16, MaxResults = 2 }).ConfigureAwait(false);
                AssertEqual(0, past.Objects.Count, "a page past the end is empty");
                AssertEqual(total, past.TotalRecords, "and keeps the total");

                EnumerationResult<UserMaster> defaults = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate", null).ConfigureAwait(false);
                AssertEqual(0, defaults.Skip, "empty body is page 1");
                AssertEqual(10, defaults.MaxResults, "empty body uses the bounded default page size");

                EnumerationResult<UserMaster> clamped = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate", new { Skip = -4, MaxResults = 0 }).ConfigureAwait(false);
                AssertEqual(0, clamped.Skip, "negative page number becomes 1");
                AssertEqual(1, clamped.MaxResults, "page size 0 becomes 1, never 'all'");
                AssertEqual(1, clamped.Objects.Count, "one row for a page of one");
                EnumerationResult<UserMaster> capped = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate", new { MaxResults = 1000000 }).ConfigureAwait(false);
                AssertEqual(1000, capped.MaxResults, "page size is capped at 1000");
                EnumerationResult<UserMaster> sentinel = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate?maxResults=-1", new { MaxResults = 5 }).ConfigureAwait(false);
                AssertEqual(1, sentinel.MaxResults, "a -1 querystring sentinel is clamped, not unlimited");

                using (HttpResponseMessage malformed = await a.PostAsync("/api/v1/users/enumerate", new StringContent("{\"MaxResults\":", Encoding.UTF8, "application/json")).ConfigureAwait(false))
                    AssertTrue((int)malformed.StatusCode >= 400 && (int)malformed.StatusCode < 500, "malformed body is a client error, got " + (int)malformed.StatusCode);

                using (HttpResponseMessage getPage = await a.GetAsync("/api/v1/users?maxResults=2&skip=2").ConfigureAwait(false))
                {
                    EnumerationResult<UserMaster> viaGet = await JsonHelper.DeserializeAsync<EnumerationResult<UserMaster>>(getPage).ConfigureAwait(false);
                    EnumerationResult<UserMaster> viaPost = await PostPageAsync<UserMaster>(a, "/api/v1/users/enumerate", new { Skip = 2, MaxResults = 2 }).ConfigureAwait(false);
                    AssertEqual(String.Join(",", viaPost.Objects.Select(u => u.Id)), String.Join(",", viaGet.Objects.Select(u => u.Id)), "GET and POST return the same page");
                }

                using HttpClient b = tenantB.CreateClient(fx.BaseUrl);
                using (HttpResponseMessage named = await b.PostAsync("/api/v1/users/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 100, TenantId = tenantA.TenantId })).ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.BadRequest, named.StatusCode, "the user list takes no tenantId");
                    AssertContains("UnknownFilter", await named.Content.ReadAsStringAsync().ConfigureAwait(false), "refused as an unknown filter");
                }

                EnumerationResult<UserMaster> other = await PostPageAsync<UserMaster>(b, "/api/v1/users/enumerate", new { MaxResults = 100 }).ConfigureAwait(false);
                AssertTrue(other.TotalRecords >= 2 && other.TotalRecords == other.Objects.Count, "tenant B sees its own users: " + other.TotalRecords);
                AssertTrue(other.Objects.All(u => u.TenantId == tenantB.TenantId), "no tenant A user leaks to tenant B");
                AssertFalse(other.Objects.Any(u => seen.Contains(u.Id)), "no tenant A id on tenant B's page");
            }));

            cases.Add(Case("credentials_and_jobs_enumerate_are_caller_scoped", "A regular user's credential and job pages hold only their own rows, and GET /jobs without parameters is one bounded page", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "credadm", true).ConfigureAwait(false);
                E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "credusr", false, admin.TenantId).ConfigureAwait(false);
                using HttpClient m = member.CreateClient(fx.BaseUrl);
                EnumerationResult<Credential> mine = await PostPageAsync<Credential>(m, "/api/v1/credentials/enumerate", new { MaxResults = 50 }).ConfigureAwait(false);
                AssertTrue(mine.TotalRecords >= 1, "the member has a credential");
                AssertTrue(mine.Objects.All(c => c.UserId == member.UserId), "only the member's credentials");
                AssertTrue(mine.Objects.All(c => !String.Equals(c.BearerToken, member.BearerToken, StringComparison.Ordinal)), "bearer tokens stay redacted");
                using HttpClient t = admin.CreateClient(fx.BaseUrl);
                EnumerationResult<Credential> tenant = await PostPageAsync<Credential>(t, "/api/v1/credentials/enumerate", new { MaxResults = 50 }).ConfigureAwait(false);
                AssertTrue(tenant.TotalRecords >= 2, "the tenant admin sees both credentials");
                AssertTrue(tenant.Objects.All(c => c.TenantId == admin.TenantId), "only the tenant's credentials");

                EnumerationResult<Job> jobs = await PostPageAsync<Job>(m, "/api/v1/jobs/enumerate", new { MaxResults = 7 }).ConfigureAwait(false);
                AssertEqual(7, jobs.MaxResults, "jobs enumerate echoes the page size");
                AssertTrue(jobs.Objects.All(j => j.UserId == member.UserId), "only the member's jobs");
                using HttpResponseMessage plain = await fx.AuthClient.GetAsync("/api/v1/jobs").ConfigureAwait(false);
                EnumerationResult<Job> firstPage = await JsonHelper.DeserializeAsync<EnumerationResult<Job>>(plain).ConfigureAwait(false);
                AssertEqual(0, firstPage.Skip, "GET /jobs without parameters is page 1");
                AssertEqual(100, firstPage.MaxResults, "of the bounded default size");
            }));

            cases.Add(Case("cli_permission_requests_enumerate_rest_and_mcp", "CLI permission requests page on REST and MCP with the same bounds and reject an invalid status", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                EnumerationResult<CliPermissionRequest> rest = await PostPageAsync<CliPermissionRequest>(fx.AuthClient, "/api/v1/cli-permissions/requests/enumerate", new { MaxResults = 3, Status = "Pending" }).ConfigureAwait(false);
                AssertEqual(3, rest.MaxResults, "REST echoes the page size");
                using (HttpResponseMessage bad = await fx.AuthClient.PostAsync("/api/v1/cli-permissions/requests/enumerate", JsonHelper.ToJsonContent(new { Status = "NotAStatus" })).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.BadRequest, bad.StatusCode, "an invalid status is a 400");

                using HttpClient mcp = new HttpClient();
                mcp.BaseAddress = fx.McpClient.BaseAddress;
                mcp.DefaultRequestHeaders.Add("Authorization", "Bearer " + fx.AdminToken);
                EnumerationResult<CliPermissionRequest> viaMcp = JsonHelper.Deserialize<EnumerationResult<CliPermissionRequest>>(ToolText(await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "cli_permission_requests", maxResults = 3, status = "Pending" }).ConfigureAwait(false)));
                AssertEqual(3, viaMcp.MaxResults, "MCP echoes the page size");
                AssertEqual(rest.TotalRecords, viaMcp.TotalRecords, "MCP total matches REST");
                string invalid = ToolText(await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "cli_permission_requests", status = "NotAStatus" }).ConfigureAwait(false));
                AssertContains("status must be one of", invalid, "MCP rejects an invalid status");
            }));

            return new TestSuiteDescriptor(SuiteId, "No get-all collection APIs", cases);
        }

        #endregion

        #region Private-Methods

        private async Task<List<ApiRestRoute>> LiveRestAsync()
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            return ApiSurfaceBuilder.Build(fx.Server).Rest;
        }

        // A declared 200 type is a page when it is EnumerationResult<T> or an Armada model derived from it (for example
        // MuxEndpointPage, a page that also says which Harbor's mux answered).
        private static bool IsPageResponse(string response)
        {
            if (response.StartsWith("EnumerationResult<", StringComparison.Ordinal)) return true;
            if (String.IsNullOrEmpty(response) || response.Contains('<')) return false;
            Type? type = typeof(EnumerationQuery).Assembly.GetType("Armada.Core.Models." + response, false);
            for (Type? t = type?.BaseType; t != null; t = t.BaseType)
            {
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(EnumerationResult<>)) return true;
            }

            return false;
        }

        private static async Task<EnumerationResult<T>> PostPageAsync<T>(HttpClient client, string route, object? body)
        {
            HttpContent content = body == null ? new StringContent("", Encoding.UTF8, "application/json") : JsonHelper.ToJsonContent(body);
            using HttpResponseMessage response = await client.PostAsync(route, content).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, response.StatusCode, route + ": " + text);
            return JsonHelper.Deserialize<EnumerationResult<T>>(text);
        }

        private static string ToolText(string rpcBody)
        {
            McpRpcEnvelope envelope = JsonHelper.Deserialize<McpRpcEnvelope>(rpcBody);
            if (envelope.Error != null) throw new AssertionException("MCP error: " + envelope.Error.Message);
            string? text = envelope.Result?.Content.FirstOrDefault()?.Text;
            AssertTrue(!String.IsNullOrEmpty(text), "MCP returned text content: " + rpcBody);
            return text!;
        }

        private TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, (CancellationToken ct) => body());
        }

        #endregion
    }
}
