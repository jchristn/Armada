namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Pricing;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Weathertop pricing (ArmadaSettings.Weathertop, Armada.Core.Services.Pricing): settings validation, model matching,
    /// provider resolution, the token-to-dimension mapping in decimal, date-effective rates, the refresh lifecycle (a
    /// failed refresh keeps the last catalog; disabled makes no request; settings apply live), and cost on the summary
    /// aggregates. Every request goes to <see cref="StubWeathertopHandler"/>, never the internet.
    /// </summary>
    public sealed class UsagePricingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.UsagePricing";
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

            cases.Add(Case("settings_defaults_and_validation", "Weathertop settings: on by default against the public instance, BaseUrl validated and trimmed, numbers clamped, persisted under Weathertop", TestTags.Positive, () =>
            {
                ArmadaSettings armada = new ArmadaSettings();
                AssertTrue(armada.Weathertop.Enabled, "enabled by default against the public instance");
                AssertEqual("https://weathertop.info", armada.Weathertop.BaseUrl, "default base URL");
                AssertEqual(60, armada.Weathertop.RefreshIntervalMinutes, "default interval");
                AssertEqual(15, armada.Weathertop.RequestTimeoutSeconds, "default timeout");

                WeathertopSettings settings = new WeathertopSettings();
                settings.BaseUrl = " http://weathertop:8000/ ";
                AssertEqual("http://weathertop:8000", settings.BaseUrl, "trimmed and trailing slash removed");
                settings.BaseUrl = "";
                AssertEqual(WeathertopSettings.DefaultBaseUrl, settings.BaseUrl, "blank restores the default");
                foreach (string bad in new[] { "weathertop.info", "ftp://weathertop.info", "https://weathertop.info/?x=1", "file:///etc/passwd" })
                {
                    try
                    {
                        settings.BaseUrl = bad;
                        throw new AssertionException("accepted " + bad);
                    }
                    catch (ArgumentException ex)
                    {
                        AssertEqual("BaseUrl", ex.ParamName, "param name for " + bad);
                    }
                }

                settings.RefreshIntervalMinutes = 1;
                AssertEqual(5, settings.RefreshIntervalMinutes, "interval floor");
                settings.RefreshIntervalMinutes = 1000000;
                AssertEqual(10080, settings.RefreshIntervalMinutes, "interval ceiling");
                settings.RequestTimeoutSeconds = 0;
                AssertEqual(1, settings.RequestTimeoutSeconds, "timeout floor");
                settings.RequestTimeoutSeconds = 999;
                AssertEqual(120, settings.RequestTimeoutSeconds, "timeout ceiling");

                ArmadaSettings parsed = ArmadaSettings.Parse("{\"Weathertop\":{\"Enabled\":true,\"BaseUrl\":\"http://weathertop:8000/\",\"RefreshIntervalMinutes\":30}}");
                AssertTrue(parsed.Weathertop.Enabled, "parsed enabled");
                AssertEqual("http://weathertop:8000", parsed.Weathertop.BaseUrl, "parsed base URL");
                AssertEqual(30, parsed.Weathertop.RefreshIntervalMinutes, "parsed interval");
                AssertEqual(15, parsed.Weathertop.RequestTimeoutSeconds, "omitted member keeps its default");
            }));

            cases.Add(Case("model_matching_rules", "Model ids match exactly, then normalized, then by Claude alias, then by safe prefix; anything else is unpriced", TestTags.Positive, () =>
            {
                PricingCatalog catalog = Catalog();
                AssertMatch(catalog, "anthropic", "claude-sonnet-4-5", "claude-sonnet-4-5", PricingModelMatchRuleEnum.Exact);
                AssertMatch(catalog, "anthropic", "Claude-Sonnet-4-5", "claude-sonnet-4-5", PricingModelMatchRuleEnum.Exact);
                AssertMatch(catalog, "anthropic", "claude-sonnet-4-5-20250929", "claude-sonnet-4-5", PricingModelMatchRuleEnum.Normalized);
                AssertMatch(catalog, "anthropic", "claude-opus-5-5[1m]", "claude-opus-5-5", PricingModelMatchRuleEnum.Normalized);
                AssertMatch(catalog, "anthropic", "anthropic/claude-sonnet-4-5", "claude-sonnet-4-5", PricingModelMatchRuleEnum.Normalized);
                AssertMatch(catalog, "anthropic", "claude-sonnet-4.5", "claude-sonnet-4-5", PricingModelMatchRuleEnum.Normalized);
                AssertMatch(catalog, "anthropic", "claude-sonnet-4-5@20250929", "claude-sonnet-4-5", PricingModelMatchRuleEnum.Normalized);
                AssertMatch(catalog, "anthropic", "opus", "claude-opus-5-5", PricingModelMatchRuleEnum.Alias);
                AssertMatch(catalog, "openai", "gpt-5-codex", "gpt-5", PricingModelMatchRuleEnum.Prefix);
                AssertMatch(catalog, "openai", "gpt-5.5-codex", "gpt-5.5", PricingModelMatchRuleEnum.Prefix);
                AssertNull(catalog.Find("openai", "gpt-5-codex-mini", out PricingModelMatch? _), "a price-tier suffix is never priced as the base model");
                AssertMatch(catalog, "anthropic", "sonnet", "claude-sonnet-4-5", PricingModelMatchRuleEnum.Alias);
                AssertNull(catalog.Find("anthropic", "haiku", out PricingModelMatch? _), "an alias with no current family model is unpriced");
                AssertNull(catalog.Find("anthropic", "mystery-model", out PricingModelMatch? _), "unknown model");
                AssertNull(catalog.Find("anthropic", "", out PricingModelMatch? _), "blank model");
                AssertNull(catalog.Find("xai", "grok-4", out PricingModelMatch? _), "provider not in the catalog");
                AssertEqual("claude-sonnet-4-5", PricingModelMatcher.Normalize(" Anthropic/Claude-Sonnet-4-5-2025-09-29 "), "normalize");
            }));

            cases.Add(Case("provider_resolution", "Recorded provider wins; otherwise model family, then vendor runtime; local models stay unpriced", TestTags.Positive, () =>
            {
                HashSet<string> known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "anthropic", "openai", "google" };
                AssertEqual("anthropic", PricingProviderResolver.Resolve("Anthropic", null, "gpt-5", known), "recorded provider wins");
                AssertEqual("openai", PricingProviderResolver.Resolve("codex", null, null, known), "provider alias");
                AssertNull(PricingProviderResolver.Resolve("ollama", "Mux", "gpt-oss-20b", known), "a recorded provider Weathertop does not list is not re-inferred");
                AssertEqual("anthropic", PricingProviderResolver.Resolve(null, null, "opus", known), "family alias");
                AssertEqual("openai", PricingProviderResolver.Resolve(null, null, "o3", known), "o-series");
                AssertEqual("google", PricingProviderResolver.Resolve(null, null, "gemini-2.5-pro", known), "gemini");
                AssertEqual("anthropic", PricingProviderResolver.Resolve(null, "ClaudeCode", "claudecode", known), "runtime fallback");
                AssertEqual("openai", PricingProviderResolver.Resolve(null, "Codex", null, known), "runtime fallback");
                AssertNull(PricingProviderResolver.Resolve(null, "Mux", "qwen3:32b", known), "ollama tag");
                AssertNull(PricingProviderResolver.Resolve(null, "Mux", "gpt-oss:120b", known), "ollama tag with a cloud family name");
                AssertNull(PricingProviderResolver.Resolve(null, null, "mistral-large", known), "unknown family");
            }));

            cases.Add(Case("dimension_mapping_in_decimal", "Uncached input, cache reads and output are priced at input_tokens, cache_read_tokens and output_tokens in decimal", TestTags.Positive, () =>
            {
                PricingRateVersion sonnet = Catalog().Find("anthropic", "claude-sonnet-4-5", out PricingModelMatch? _)!.Current;
                decimal? cost = TokenCostCalculator.Calculate(1000000, 100000, 400000, sonnet, out string? reason);
                AssertNull(reason, "priced");
                // 600k uncached x $3/M + 400k cache reads x $0.30/M + 100k output x $15/M.
                AssertEqual(1.8m + 0.12m + 1.5m, cost, "exact decimal cost");
                AssertEqual(3.42m, cost, "3.42");

                decimal? tiny = TokenCostCalculator.Calculate(7, 3, 0, sonnet, out string? _);
                AssertEqual(0.000066m, tiny, "small counts stay exact (7 x 3/1e6 + 3 x 15/1e6)");

                decimal? capped = TokenCostCalculator.Calculate(100, 0, 500, sonnet, out string? _);
                AssertEqual(100m * 0.30m / 1000000m, capped, "cached is capped at input");

                PricingRateVersion gpt5 = Catalog().Find("openai", "gpt-5", out PricingModelMatch? _)!.Current;
                AssertEqual(1000000m * 1.25m / 1000000m, TokenCostCalculator.Calculate(1000000, 0, 1000000, gpt5, out string? _), "no cache-read price bills cached input at the input rate");

                PricingRateVersion noOutput = Catalog().Find("openai", "gpt-5.5", out PricingModelMatch? _)!.Current;
                AssertNull(TokenCostCalculator.Calculate(10, 5, 0, noOutput, out string? missing), "missing output price leaves the record unpriced");
                AssertEqual("MissingOutputPrice", missing, "reason");
                AssertEqual(0.00005m, TokenCostCalculator.Calculate(10, 0, 0, noOutput, out string? _), "no output counted, so the missing output price does not matter");

                AssertNull(PricingRateVersion.FromWeathertop(new WeathertopRateVersion { Prices = new List<WeathertopPriceComponent> { new WeathertopPriceComponent { Dimension = "input_tokens", Per = 1000000, Price = "1e3" } } }).Prices.GetValueOrDefault("input_tokens"), "an exponent string is not a decimal price");
                AssertNull(PricingRateVersion.FromWeathertop(new WeathertopRateVersion { Prices = new List<WeathertopPriceComponent> { new WeathertopPriceComponent { Dimension = "input_tokens", Per = 0, Price = "1" } } }).Prices.GetValueOrDefault("input_tokens"), "no unit count");
            }));

            cases.Add(CaseAsync("date_effective_rates_and_reported_cost", "A record is priced at the rate on its day (history fetched on demand); reported USD wins; unpriced reasons are typed", TestTags.Positive, async () =>
            {
                StubWeathertopHandler stub = new StubWeathertopHandler();
                using UsagePricingService service = Service(stub, true);
                await service.RefreshNowAsync().ConfigureAwait(false);
                AssertEqual("Ready", service.Status().State, "ready");

                TokenUsageRecord current = Record("claude-sonnet-4-5-20250929", 1000000, 0, 0, new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc));
                AssertEqual(3m, service.Estimate(current).EstimatedCost, "current rate");

                TokenUsageRecord old = Record("claude-sonnet-4-5", 1000000, 0, 0, new DateTime(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc));
                RecordCostEstimate before = service.Estimate(old);
                AssertNull(before.EstimatedCost, "no history yet: unpriced, never priced at today's rate");
                AssertEqual("NoRateForDate", before.UnpricedReason, "reason");

                await service.PrepareAsync(new List<TokenUsageRecord> { old, current }).ConfigureAwait(false);
                AssertEqual(6m, service.Estimate(old).EstimatedCost, "October is priced at the superseded rate");
                AssertEqual(3m, service.Estimate(current).EstimatedCost, "November keeps the current rate");
                AssertEqual(1, service.Status().HistoryModelCount, "one history fetched");
                int requests = stub.RequestCount;
                await service.PrepareAsync(new List<TokenUsageRecord> { old }).ConfigureAwait(false);
                AssertEqual(requests, stub.RequestCount, "history is cached");

                TokenUsageRecord boundary = Record("claude-sonnet-4-5", 1000000, 0, 0, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
                AssertEqual(3m, service.Estimate(boundary).EstimatedCost, "effective_from is inclusive and effective_to exclusive");

                TokenUsageRecord reported = Record("claude-sonnet-4-5", 1000000, 0, 0, current.CreatedUtc);
                reported.ReportedCost = 1.25;
                reported.CostCurrency = "usd";
                RecordCostEstimate both = service.Estimate(reported);
                AssertEqual(3m, both.EstimatedCost, "the estimate is still made");
                AssertEqual(1.25m, both.ReportedUsd, "reported USD kept");
                AssertEqual(1.25m, both.DisplayedCost, "reported USD wins for display");
                reported.CostCurrency = "EUR";
                AssertEqual(3m, service.Estimate(reported).DisplayedCost, "a cost in another currency is not used as USD");

                AssertEqual("UnknownModel", service.Estimate(Record("mystery-model", 10, 0, 0, current.CreatedUtc)).UnpricedReason, "unknown model");
                TokenUsageRecord local = Record("qwen3:32b", 10, 0, 0, current.CreatedUtc);
                local.Provider = null;
                local.Runtime = "Mux";
                AssertEqual("UnknownProvider", service.Estimate(local).UnpricedReason, "local model");
                foreach (string request in stub.Requests) AssertStartsWith("GET " + StubUrl + "/v1/", request, "GET requests to the rate API only");
            }));

            cases.Add(CaseAsync("failed_refresh_keeps_last_catalog", "A failed refresh keeps the last good rates (Stale) and records the error; a later success clears it", TestTags.Negative, async () =>
            {
                StubWeathertopHandler stub = new StubWeathertopHandler();
                using UsagePricingService service = Service(stub, true);
                stub.Fail = true;
                UsagePricingStatus failed = await service.RefreshNowAsync().ConfigureAwait(false);
                AssertEqual("Error", failed.State, "no rates yet");
                AssertNotNull(failed.LastError, "error recorded");
                AssertEqual("CatalogUnavailable", service.Estimate(Record("claude-opus-5-5", 10, 0, 0, DateTime.UtcNow)).UnpricedReason, "nothing priced without rates");

                stub.Fail = false;
                UsagePricingStatus ready = await service.RefreshNowAsync().ConfigureAwait(false);
                AssertEqual("Ready", ready.State, "ready");
                AssertEqual(6, ready.ModelCount, "models");
                AssertEqual(2, ready.ProviderCount, "providers");
                DateTime? success = ready.LastSuccessUtc;

                stub.Fail = true;
                UsagePricingStatus stale = await service.RefreshNowAsync().ConfigureAwait(false);
                AssertEqual("Stale", stale.State, "stale");
                AssertContains("503", stale.LastError ?? "", "error names the status");
                AssertEqual(6, stale.ModelCount, "catalog kept");
                AssertEqual(success, stale.LastSuccessUtc, "last success unchanged");
                AssertEqual(4m, service.Estimate(Record("claude-opus-5-5", 1000000, 0, 0, DateTime.UtcNow)).EstimatedCost, "the kept rates still price usage");
                AssertEqual("Stale", service.Attribution().State, "attribution says stale");
            }));

            cases.Add(CaseAsync("disabled_makes_no_request_and_settings_apply_live", "Disabled sends nothing; enabling fetches, a BaseUrl change refetches, disabling clears the cache", TestTags.Positive, async () =>
            {
                StubWeathertopHandler stub = new StubWeathertopHandler();
                using UsagePricingService service = Service(stub, false);
                service.Start();
                await service.RefreshNowAsync().ConfigureAwait(false);
                await service.PrepareAsync(new List<TokenUsageRecord> { Record("claude-sonnet-4-5", 1, 1, 0, new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc)) }).ConfigureAwait(false);
                AssertEqual("CatalogUnavailable", service.Estimate(Record("claude-opus-5-5", 1, 1, 0, DateTime.UtcNow)).UnpricedReason, "disabled prices nothing");
                await Task.Delay(300).ConfigureAwait(false);
                AssertEqual(0, stub.RequestCount, "disabled makes no outbound request");
                UsagePricingStatus off = service.Status();
                AssertEqual("Disabled", off.State, "disabled state");
                AssertFalse(off.Enabled, "not enabled");
                AssertNull(TokenUsageSummaryBuilder.Build(new List<TokenUsageRecord> { Record("claude-opus-5-5", 1, 1, 0, DateTime.UtcNow) }, new TokenUsageQuery(), service).Cost, "no cost fields while disabled");

                service.Settings.Enabled = true;
                service.Reconfigure();
                await WaitForAsync(() => service.Status().State == "Ready", "enabling fetches the rate cards").ConfigureAwait(false);
                AssertTrue(stub.Requests.All(r => r.StartsWith("GET " + StubUrl + "/v1/rates", StringComparison.Ordinal)), "fetched from the configured URL");

                service.Settings.BaseUrl = "http://weathertop-local.test:8000";
                service.Reconfigure();
                AssertEqual(0, service.Status().ModelCount, "a BaseUrl change drops the old catalog at once");
                await WaitForAsync(() => service.Status().State == "Ready", "a BaseUrl change refetches").ConfigureAwait(false);
                AssertTrue(stub.Requests.Any(r => r.StartsWith("GET http://weathertop-local.test:8000/v1/rates", StringComparison.Ordinal)), "refetched from the new URL");

                service.Settings.Enabled = false;
                service.Reconfigure();
                UsagePricingStatus cleared = service.Status();
                AssertEqual("Disabled", cleared.State, "disabled again");
                AssertEqual(0, cleared.ModelCount, "cache cleared");
                int count = stub.RequestCount;
                await Task.Delay(300).ConfigureAwait(false);
                AssertEqual(count, stub.RequestCount, "no request after disabling");
            }));

            cases.Add(Case("summary_carries_cost_per_model_before_folding", "Summary: each model, bucket, the (other) aggregate and each provider carry cost summed record by record; partial is flagged; off means null", TestTags.Positive, () =>
            {
                using UsagePricingService service = Service(new StubWeathertopHandler(), true);
                service.SetCatalog(Catalog());
                DateTime now = new DateTime(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);
                List<TokenUsageRecord> records = new List<TokenUsageRecord>
                {
                    Record("claude-sonnet-4-5", 3000000, 0, 0, now),
                    Record("claude-opus-5-5", 1000000, 0, 0, now),
                    Record("gpt-5", 1000000, 100000, 0, now),
                    Record("mystery-model", 500000, 0, 0, now)
                };
                records[2].Provider = "openai";
                records[2].Runtime = "Codex";
                records[3].Runtime = "Mux";
                TokenUsageRecord reported = Record("claude-opus-5-5", 1000000, 0, 0, now);
                reported.ReportedCost = 0.5;
                reported.CostCurrency = "USD";
                records.Add(reported);
                TokenUsageQuery query = new TokenUsageQuery { FromUtc = now.AddHours(-1), ToUtc = now.AddHours(1), BucketMinutes = 60, ModelLimit = 1 };

                TokenUsageSummaryResult result = TokenUsageSummaryBuilder.Build(records, query, service);
                AssertNotNull(result.Cost, "cost present");
                AssertNotNull(result.Pricing, "attribution present");
                AssertEqual("Weathertop", result.Pricing!.Source, "source");
                // sonnet 9.00 + opus 4.00 + gpt-5 (1.25 + 1.00) + reported 0.50; mystery-model unpriced.
                AssertEqual(15.75m, result.Cost!.Amount, "displayed total");
                AssertEqual(19.25m, result.EstimatedCost, "API-equivalent total includes the estimate of the reported record");
                AssertEqual("Mixed", result.Cost.Basis, "mixed basis");
                AssertTrue(result.Cost.Partial, "partial");
                AssertEqual(1, result.Cost.UnpricedRecordCount, "one unpriced record");
                AssertEqual("mystery-model", result.Cost.UnpricedModels!.Single(), "unpriced model listed");

                AssertEqual("claude-sonnet-4-5", result.ByModel.Single().Model, "top model");
                AssertEqual(9m, result.ByModel.Single().Cost!.Amount, "top model cost");
                AssertNotNull(result.OtherModels, "other bucket");
                AssertEqual(6.75m, result.OtherModels!.Cost!.Amount, "(other) is the sum of each model at its own rate");
                AssertTrue(result.OtherModels.Cost.Partial, "(other) holds the unpriced model");

                TokenUsageBucket bucket = result.Buckets.Single(b => b.TotalTokens > 0);
                AssertEqual(15.75m, bucket.Cost!.Amount, "bucket cost");
                AssertEqual(9m, bucket.Models.Single().Cost!.Amount, "bucket model cost");
                AssertEqual(6.75m, bucket.OtherModels!.Cost!.Amount, "bucket other cost");
                AssertNotNull(result.Buckets.First(b => b.TotalTokens == 0).Cost, "empty buckets still carry a cost object");

                AssertEqual("anthropic", result.CostByProvider!.First().Provider, "most cost first");
                AssertEqual(13.5m, result.CostByProvider.Single(p => p.Provider == "anthropic").Cost.Amount, "anthropic");
                AssertEqual(2.25m, result.CostByProvider.Single(p => p.Provider == "openai").Cost.Amount, "openai");
                AssertEqual(500000L, result.CostByProvider.Single(p => p.Provider == "unknown").TotalTokens, "unresolved provider row");

                TokenUsageSummaryResult off = TokenUsageSummaryBuilder.Build(records, query);
                AssertNull(off.Cost, "no pricing: no cost");
                AssertNull(off.EstimatedCost, "no pricing: no estimate");
                AssertNull(off.CostByProvider, "no pricing: no provider costs");
                AssertNull(off.Pricing, "no pricing: no attribution");
                AssertNull(off.ByModel.Single().Cost, "no pricing: no model cost");
                AssertEqual(result.TotalTokens, off.TotalTokens, "token totals unchanged");
                string json = JsonSerializer.Serialize(result);
                AssertContains("\"EstimatedCost\":19.25", json, "decimal serialized as a JSON number");
            }));

            return new TestSuiteDescriptor(SuiteId, "Weathertop usage pricing", cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        private static PricingCatalog Catalog()
        {
            WeathertopRateCardList rates = JsonSerializer.Deserialize<WeathertopRateCardList>(StubWeathertopHandler.RatesJson)!;
            return PricingCatalog.FromRates(rates, DateTime.UtcNow);
        }

        private static UsagePricingService Service(StubWeathertopHandler stub, bool enabled)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            WeathertopSettings settings = new WeathertopSettings { Enabled = enabled, BaseUrl = StubUrl };
            return new UsagePricingService(settings, logging, stub);
        }

        private static TokenUsageRecord Record(string model, long input, long output, long cached, DateTime created)
        {
            return new TokenUsageRecord
            {
                Model = model,
                Runtime = "ClaudeCode",
                Source = "mission",
                InputTokens = input,
                OutputTokens = output,
                CachedTokens = cached,
                TotalTokens = input + output,
                CreatedUtc = created
            };
        }

        private static void AssertMatch(PricingCatalog catalog, string provider, string model, string expected, PricingModelMatchRuleEnum rule)
        {
            PricingModelEntry? entry = catalog.Find(provider, model, out PricingModelMatch? match);
            AssertNotNull(entry, model + " matched");
            AssertEqual(expected, entry!.Model, model + " matched model");
            AssertEqual(rule, match!.Rule, model + " rule");
        }

        private static async Task WaitForAsync(Func<bool> condition, string label)
        {
            Stopwatch timer = Stopwatch.StartNew();
            while (timer.Elapsed < TimeSpan.FromSeconds(10))
            {
                if (condition()) return;
                await Task.Delay(25).ConfigureAwait(false);
            }

            throw new AssertionException("timed out: " + label);
        }

        #endregion
    }
}
