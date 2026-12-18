namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Weathertop pricing through a real Admiral: with the setting off (the default) the summary, series and missions reads
    /// carry no cost and nothing is requested; turning it on through PUT /api/v1/settings applies live and the same reads
    /// carry cost; GET /api/v1/usage/pricing, POST /api/v1/usage/pricing/refresh and the get_usage_pricing_status MCP tool
    /// report the catalog; an invalid BaseUrl is a 400; turning it off clears it again. Rate cards come from
    /// <see cref="StubWeathertopHandler"/>, never the internet.
    /// </summary>
    public sealed class UsagePricingApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.UsagePricing";
        private const string StubUrl = "http://weathertop.test";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(new TestCaseDescriptor(SuiteId, "cost_follows_the_setting_live", "Off: no cost and no request; on: summary, series, missions, status route and MCP tool carry pricing; off again clears it", async ct =>
            {
                using SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
                await server.StartAsync().ConfigureAwait(false);
                DateTime now = DateTime.UtcNow;
                await SeedAsync(server, now).ConfigureAwait(false);
                using HttpClient rest = server.CreateRestClient(true);
                using HttpClient mcp = server.CreateMcpClient(true);

                // Off (the default).
                TokenUsageSummaryResult offSummary = await SummaryAsync(rest, now).ConfigureAwait(false);
                AssertEqual(3000L + 1000L + 400L, offSummary.TotalTokens, "seeded tokens visible");
                AssertNull(offSummary.Cost, "summary has no cost while off");
                AssertNull(offSummary.Pricing, "summary has no attribution while off");
                AssertNull(offSummary.CostByProvider, "summary has no provider costs while off");
                AssertTrue(offSummary.ByModel.All(m => m.Cost == null && m.EstimatedCost == null), "models have no cost while off");
                UsageSeriesResult offSeries = await SeriesAsync(rest, now).ConfigureAwait(false);
                AssertNull(offSeries.Pricing, "series has no attribution while off");
                AssertTrue(offSeries.Series.SelectMany(s => s.Points).All(p => p.Cost == null && p.EstimatedCost == null), "series points have no cost while off");
                UsageMissionResult offMissions = await MissionsAsync(rest, now).ConfigureAwait(false);
                AssertTrue(offMissions.Objects.Count > 0, "mission rows");
                AssertTrue(offMissions.Objects.All(r => r.Cost == null && r.EstimatedCost == null), "mission rows have no cost while off");
                UsagePricingStatus offStatus = await StatusAsync(rest).ConfigureAwait(false);
                AssertEqual("Disabled", offStatus.State, "status disabled");
                AssertFalse(offStatus.Enabled, "not enabled");
                UsagePricingStatus offRefresh = JsonHelper.Deserialize<UsagePricingStatus>(await PostAsync(rest, "/api/v1/usage/pricing/refresh", "{}").ConfigureAwait(false));
                AssertEqual("Disabled", offRefresh.State, "refresh while off does nothing");
                AssertEqual(0, server.PricingHttpHandler.RequestCount, "no outbound request while off");

                // Invalid BaseUrl is refused before anything changes.
                using (HttpResponseMessage bad = await rest.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Weathertop = new { Enabled = true, BaseUrl = "not a url" } })).ConfigureAwait(false))
                {
                    string body = await bad.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertEqual(400, (int)bad.StatusCode, "invalid BaseUrl: " + body);
                    AssertContains("Weathertop BaseUrl must be an absolute http or https URL", body, "names the setting");
                }
                AssertEqual("Disabled", (await StatusAsync(rest).ConfigureAwait(false)).State, "still disabled after the refused update");

                // On, live.
                string saved = await PutSettingsAsync(rest, new { Weathertop = new { Enabled = true, BaseUrl = StubUrl + "/", RefreshIntervalMinutes = 60, RequestTimeoutSeconds = 5 } }).ConfigureAwait(false);
                AssertContains(StubUrl, saved, "settings echo the base URL");
                UsagePricingStatus ready = JsonHelper.Deserialize<UsagePricingStatus>(await PostAsync(rest, "/api/v1/usage/pricing/refresh", "{}").ConfigureAwait(false));
                AssertEqual("Ready", ready.State, "ready after refresh: " + ready.LastError);
                AssertEqual(StubUrl, ready.BaseUrl, "trailing slash trimmed");
                AssertEqual(6, ready.ModelCount, "stub models");
                AssertTrue(server.PricingHttpHandler.Requests.All(r => r.StartsWith("GET " + StubUrl + "/v1/", StringComparison.Ordinal)), "GET requests to the configured URL only");

                TokenUsageSummaryResult onSummary = await SummaryAsync(rest, now).ConfigureAwait(false);
                AssertNotNull(onSummary.Cost, "summary cost");
                AssertNotNull(onSummary.Pricing, "summary attribution");
                AssertEqual("Ready", onSummary.Pricing!.State, "attribution state");
                // sonnet 3000 input at $3/M = 0.009; opus 1000 input at $4/M = 0.004; mystery-model unpriced.
                AssertEqual(0.013m, onSummary.Cost!.Amount, "summary amount");
                AssertTrue(onSummary.Cost.Partial, "summary partial");
                AssertEqual("mystery-model", onSummary.Cost.UnpricedModels!.Single(), "unpriced model");
                AssertEqual(0.009m, onSummary.ByModel.Single(m => m.Model == "claude-sonnet-4-5-20250929").Cost!.Amount, "model cost");
                AssertEqual(0.013m, onSummary.CostByProvider!.Single(p => p.Provider == "anthropic").Cost.Amount, "provider cost");
                AssertEqual(offSummary.TotalTokens, onSummary.TotalTokens, "token totals unchanged by pricing");

                UsageSeriesResult onSeries = await SeriesAsync(rest, now).ConfigureAwait(false);
                AssertNotNull(onSeries.Pricing, "series attribution");
                UsageSeries anthropic = onSeries.Series.Single(s => s.Provider == "anthropic");
                AssertEqual(0.013m, anthropic.Cost!.Amount, "series cost");
                AssertEqual(0.013m, anthropic.Points.Sum(p => p.Cost?.Amount ?? 0m), "points add up to the series");

                UsageMissionResult onMissions = await MissionsAsync(rest, now).ConfigureAwait(false);
                AssertNotNull(onMissions.Pricing, "missions attribution");
                UsageMissionRow row = onMissions.Objects.Single(r => r.MissionId == "msn_pricing_e2e");
                AssertEqual(0.009m, row.Cost!.Amount, "mission row cost");
                AssertEqual(0.009m, row.EstimatedCost, "mission row estimate");
                AssertNull(row.ReportedCost, "reported cost untouched");

                string tool = await McpTestCalls.CallToolAsync(mcp, "get_usage_pricing_status", new { }).ConfigureAwait(false);
                AssertContains("Ready", tool, "MCP status: " + tool);
                AssertContains("ModelCount", tool, "MCP status fields");
                string summaryTool = await McpTestCalls.CallToolAsync(mcp, "token_usage_summary", new { sinceHours = 2 }).ConfigureAwait(false);
                AssertContains("CostByProvider", summaryTool, "MCP summary carries cost");
                AssertContains("Weathertop", summaryTool, "MCP summary carries attribution");

                // Off again, live.
                await PutSettingsAsync(rest, new { Weathertop = new { Enabled = false, BaseUrl = StubUrl } }).ConfigureAwait(false);
                UsagePricingStatus disabled = await StatusAsync(rest).ConfigureAwait(false);
                AssertEqual("Disabled", disabled.State, "disabled again");
                AssertEqual(0, disabled.ModelCount, "cache cleared");
                AssertNull((await SummaryAsync(rest, now).ConfigureAwait(false)).Cost, "no cost after turning it off");
                string offTool = await McpTestCalls.CallToolAsync(mcp, "get_usage_pricing_status", new { }).ConfigureAwait(false);
                AssertContains("Disabled", offTool, "MCP status off");
            }));

            return new TestSuiteDescriptor(SuiteId, "Weathertop usage pricing over REST and MCP", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task SeedAsync(SecurityTestServer server, DateTime now)
        {
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            using (DatabaseDriver db = DatabaseDriverFactory.Create(server.Settings.Database, quiet))
            {
                await db.InitializeAsync().ConfigureAwait(false);
                // The local API key authenticates as the system tenant; the usage reads scope to the caller tenant.
                string tenant = Constants.DefaultTenantId;
                await db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = tenant, UserId = Constants.DefaultUserId, Model = "claude-sonnet-4-5-20250929", Runtime = "ClaudeCode", Provider = "anthropic", Source = "mission", SourceId = "msn_pricing_e2e", InputTokens = 3000, TotalTokens = 3000, CreatedUtc = now.AddMinutes(-20) }).ConfigureAwait(false);
                await db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = tenant, UserId = Constants.DefaultUserId, Model = "opus", Runtime = "ClaudeCode", Provider = "anthropic", Source = "chat", InputTokens = 1000, TotalTokens = 1000, CreatedUtc = now.AddMinutes(-15) }).ConfigureAwait(false);
                await db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = tenant, UserId = Constants.DefaultUserId, Model = "mystery-model", Runtime = "ClaudeCode", Provider = "anthropic", Source = "chat", InputTokens = 400, TotalTokens = 400, CreatedUtc = now.AddMinutes(-10) }).ConfigureAwait(false);
            }
        }

        private static string Iso(DateTime value) => Uri.EscapeDataString(value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture));

        private static async Task<TokenUsageSummaryResult> SummaryAsync(HttpClient rest, DateTime now)
        {
            string body = await GetAsync(rest, "/api/v1/token-usage/summary?fromUtc=" + Iso(now.AddHours(-1)) + "&toUtc=" + Iso(now.AddMinutes(1)) + "&bucketMinutes=60").ConfigureAwait(false);
            return JsonHelper.Deserialize<TokenUsageSummaryResult>(body);
        }

        private static async Task<UsageSeriesResult> SeriesAsync(HttpClient rest, DateTime now)
        {
            string body = await GetAsync(rest, "/api/v1/usage/series?metric=tokens&groupBy=provider&bucketMinutes=60&from=" + Iso(now.AddHours(-2)) + "&to=" + Iso(now.AddMinutes(1))).ConfigureAwait(false);
            return JsonHelper.Deserialize<UsageSeriesResult>(body);
        }

        private static async Task<UsageMissionResult> MissionsAsync(HttpClient rest, DateTime now)
        {
            string body = await GetAsync(rest, "/api/v1/usage/missions?provider=anthropic&from=" + Iso(now.AddHours(-2)) + "&to=" + Iso(now.AddMinutes(1))).ConfigureAwait(false);
            return JsonHelper.Deserialize<UsageMissionResult>(body);
        }

        private static async Task<UsagePricingStatus> StatusAsync(HttpClient rest)
        {
            return JsonHelper.Deserialize<UsagePricingStatus>(await GetAsync(rest, "/api/v1/usage/pricing").ConfigureAwait(false));
        }

        private static async Task<string> GetAsync(HttpClient rest, string path)
        {
            using HttpResponseMessage response = await rest.GetAsync(path).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, response.StatusCode, "GET " + path + ": " + body);
            return body;
        }

        private static async Task<string> PostAsync(HttpClient rest, string path, string json)
        {
            using StringContent content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await rest.PostAsync(path, content).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, response.StatusCode, "POST " + path + ": " + body);
            return body;
        }

        private static async Task<string> PutSettingsAsync(HttpClient rest, object settings)
        {
            using HttpResponseMessage response = await rest.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(settings)).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, response.StatusCode, "PUT settings: " + body);
            return body;
        }

        #endregion
    }
}
