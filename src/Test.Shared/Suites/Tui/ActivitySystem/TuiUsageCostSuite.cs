namespace Test.Shared.Suites.Tui.ActivitySystem
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client.Models;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Headless flows for Weathertop usage cost in the TUI against a stubbed server: the Token Usage cost card and
    /// panel (by provider and by model, partial note, attribution, waiting and disabled states) and the Server settings
    /// Usage Cost (Weathertop) section (load, validation, save, status, Test connection).
    /// </summary>
    public sealed class TuiUsageCostSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Activity.UsageCost";

        private const string _Pricing = "\"Pricing\":{\"Source\":\"Weathertop\",\"SourceUrl\":\"https://weathertop.example.com\",\"State\":\"Ready\",\"RetrievedUtc\":\"2026-10-04T09:00:00Z\",\"AsOf\":\"2026-10-01\"}";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "token_usage_cost_panel", "Pricing on: the cost card, cost by provider and by model, the partial note and the Weathertop attribution", () =>
            {
                StubHttpHandler stub = TokenStub(PricedSummary("Ready", true));
                using (TuiTestHost host = TuiCase.SignedIn(160, 60, "/activity?source=tokens", stub))
                {
                    AssertTrue(host.WaitForText("Cost by provider"), "cost panel renders");
                    TokenUsageScreen screen = Current<TokenUsageScreen>(host);
                    host.PumpUntil(() => !screen.Loading);
                    string frame = host.Screen();
                    TuiScreenDump.Write("token-usage-cost", frame);
                    TuiCase.Contains(frame, "API-equivalent cost", "label");
                    TuiCase.Contains(frame, "$1.25", "window total");
                    TuiCase.Contains(frame, "Partial", "partial flag");
                    string panel = screen.CostPanel.Text;
                    TuiCase.Contains(panel, "Prices from Weathertop (https://weathertop.example.com) refreshed", "attribution");
                    TuiCase.Contains(panel, "Partial: 80% of tokens could be priced.", "coverage note");
                    TuiCase.Contains(panel, "Not priced: local-model", "unpriced models");
                    TuiCase.Contains(panel, "anthropic", "provider row");
                    TuiCase.Contains(panel, "Unknown provider", "unknown provider label");
                    TuiCase.Contains(panel, "Cost by model", "model table");
                    TuiCase.Contains(panel, "$0.012", "amount under a dollar keeps three digits");
                    TuiCase.Contains(panel, "Not priced", "unpriced row is not zero");
                    AssertFalse(panel.Contains("$0.00", StringComparison.Ordinal), "unpriced never shown as zero: " + panel);
                    AssertEqual(5, screen.Totals.Cards.Count, "cost card added");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "token_usage_cost_states", "Waiting and Stale states; pricing off shows only the administrator note", () =>
            {
                StubHttpHandler waiting = TokenStub(PricedSummary("Pending", false));
                using (TuiTestHost host = TuiCase.SignedIn(160, 50, "/activity?source=tokens", waiting))
                {
                    AssertTrue(host.WaitForText("Waiting for Weathertop rates"), "waiting note");
                    TokenUsageScreen screen = Current<TokenUsageScreen>(host);
                    AssertFalse(screen.CostPanel.Text.Contains("Cost by provider", StringComparison.Ordinal), "no tables while waiting");
                }

                StubHttpHandler stale = TokenStub(PricedSummary("Stale", true));
                using (TuiTestHost host = TuiCase.SignedIn(160, 60, "/activity?source=tokens", stale))
                {
                    AssertTrue(host.WaitForText("Cost by provider"), "stale renders tables");
                    TuiCase.Contains(Current<TokenUsageScreen>(host).CostPanel.Text, "[Stale]", "stale flag");
                }

                StubHttpHandler off = TuiTokenUsageSuite.Stub();
                using (TuiTestHost host = TuiCase.SignedIn(160, 50, "/activity?source=tokens", off))
                {
                    AssertTrue(host.WaitForText("claude-opus"), "renders");
                    TokenUsageScreen screen = Current<TokenUsageScreen>(host);
                    host.PumpUntil(() => !screen.Loading);
                    TuiCase.Contains(screen.CostPanel.Text, "An administrator can turn on Weathertop pricing in Server settings", "admin hint");
                    AssertEqual(4, screen.Totals.Cards.Count, "no cost card");
                    AssertFalse(screen.CostPanel.Text.Contains("Prices from", StringComparison.Ordinal), "no attribution while off");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "settings_section_loads_and_saves", "The Weathertop section loads the group, validates, saves it whole, and shows the status", () =>
            {
                StubHttpHandler stub = SettingsStub();
                using (TuiTestHost host = OpenSettings(stub, out ServerSettingsScreen screen))
                {
                    List<string> sections = screen.Form.Rows.Where(r => r.IsSection).Select(r => r.Label).ToList();
                    AssertTrue(sections.Contains("Usage Cost (Weathertop)"), "section");
                    AssertFalse(screen.WeathertopEnabled.Value, "enabled loaded");
                    AssertEqual("https://weathertop.example.com", screen.WeathertopBaseUrl.Value, "url loaded");
                    AssertEqual("60", screen.WeathertopRefreshMinutes.Value, "refresh loaded");
                    AssertEqual("15", screen.WeathertopTimeoutSeconds.Value, "timeout loaded");
                    AssertTrue(host.PumpUntil(() => screen.WeathertopStatus != null), "status loaded");
                    AssertFalse(screen.Groups["weathertop"].IsDirty, "clean after load");
                    host.Screen();
                    AssertFalse(screen.WeathertopTestButton.Enabled, "test needs pricing on");

                    screen.WeathertopRefreshMinutes.Value = "2";
                    AssertTrue(screen.WeathertopRefreshMinutes.FieldError != null, "refresh below range rejected");
                    screen.WeathertopRefreshMinutes.Value = "120";
                    screen.WeathertopBaseUrl.Value = "ftp://weathertop.example.com";
                    AssertTrue(screen.WeathertopBaseUrl.FieldError != null, "non-http url rejected");
                    screen.WeathertopBaseUrl.Value = "https://weathertop.example.com?x=1";
                    AssertTrue(screen.WeathertopBaseUrl.FieldError != null, "query rejected");
                    screen.WeathertopBaseUrl.Value = "http://weathertop:8000";
                    AssertTrue(screen.WeathertopBaseUrl.FieldError == null, "local container url accepted");
                    screen.WeathertopTimeoutSeconds.Value = "121";
                    AssertTrue(screen.WeathertopTimeoutSeconds.FieldError != null, "timeout above range rejected");
                    screen.WeathertopTimeoutSeconds.Value = "30";
                    screen.WeathertopEnabled.SetValue(true);
                    AssertTrue(screen.Groups["weathertop"].IsDirty, "dirty after edits");
                    AssertTrue(screen.Groups["weathertop"].Editable, "editable for an administrator");
                    AssertTrue(screen.Groups["weathertop"].CanSave(), "valid and dirty: " + String.Join("; ", screen.Groups["weathertop"].Fields.Select(x => x.FieldError ?? "ok")));
                    screen.Form.Scope.Focus(screen.WeathertopTimeoutSeconds);
                    AssertTrue(ReferenceEquals(screen.WeathertopTimeoutSeconds, screen.Form.Scope.Focused), "timeout focused");
                    host.Screen();
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/settings") == 1), "PUT sent");
                    StubRequest put = stub.Last("PUT", "/api/v1/settings");
                    SettingsData body = put.BodyAs<SettingsData>();
                    AssertNotNull(body.Weathertop, "group sent: " + put.Body);
                    AssertTrue(body.Weathertop!.Enabled, "enabled sent");
                    AssertEqual("http://weathertop:8000", body.Weathertop.BaseUrl, "url sent");
                    AssertEqual(120, body.Weathertop.RefreshIntervalMinutes, "refresh sent");
                    AssertEqual(30, body.Weathertop.RequestTimeoutSeconds, "timeout sent");
                    AssertFalse(JsonShape.HasPropertyAnywhere(put.Body, "Retention"), "only the group: " + put.Body);
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Weathertop settings saved and applied."), "success toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "settings_test_connection", "Test connection refreshes the rate cards and reports the priced model count or the error", () =>
            {
                StubHttpHandler stub = SettingsStub(true);
                stub.Json("POST", "/api/v1/usage/pricing/refresh", StatusJson(true, "Ready", null));
                using (TuiTestHost host = OpenSettings(stub, out ServerSettingsScreen screen))
                {
                    AssertTrue(host.PumpUntil(() => screen.WeathertopStatus != null), "status loaded");
                    host.Screen();
                    AssertTrue(screen.WeathertopTestButton.Enabled, "test enabled with pricing on");
                    TuiScreenDump.Write("server-settings-weathertop", host.Screen());
                    screen.WeathertopTestButton.Press();
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/usage/pricing/refresh") == 1), "refresh sent");
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Connected to Weathertop: 42 priced models."), "connected toast");
                    host.Pump();
                    string readout = String.Join("\n", screen.Form.Rows.Where(r => r.Label == "Weathertop status").Select(r => ((TextBlock)r.Field!).Text));
                    TuiCase.Contains(readout, "Rates loaded.", "state text");
                    TuiCase.Contains(readout, "Priced models: 42", "model count");

                    stub.Json("POST", "/api/v1/usage/pricing/refresh", StatusJson(true, "Error", "connection refused"));
                    screen.WeathertopTestButton.Press();
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/usage/pricing/refresh") == 2), "second refresh sent");
                    AssertTrue(host.WaitForText("Weathertop could not be reached: connection refused"), "error toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "settings_older_server", "A server without the Weathertop group leaves the section read-only", () =>
            {
                StubHttpHandler stub = TuiServerSettingsSuite.Stub();
                using (TuiTestHost host = OpenSettings(stub, out ServerSettingsScreen screen))
                {
                    AssertFalse(screen.Groups["weathertop"].Editable, "not editable");
                    host.Screen();
                    AssertFalse(screen.WeathertopTestButton.Enabled, "no test");
                    AssertEqual(0, stub.CountFor("PUT", "/api/v1/settings"), "nothing saved");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI Usage Cost (Weathertop)", cases: cases);
        }

        private static string PricedSummary(string state, bool retrieved)
        {
            string pricing = _Pricing.Replace("\"State\":\"Ready\"", "\"State\":\"" + state + "\"");
            if (!retrieved) pricing = pricing.Replace("\"RetrievedUtc\":\"2026-10-04T09:00:00Z\"", "\"RetrievedUtc\":null");
            string partialCost = "{\"Amount\":1.25,\"Currency\":\"USD\",\"Basis\":\"Estimated\",\"RecordCount\":10,\"PricedRecordCount\":8,\"UnpricedRecordCount\":2,\"PricedTokens\":1200,\"UnpricedTokens\":300,\"Coverage\":0.8,\"Partial\":true,\"UnpricedModels\":[\"local-model\"]}";
            string opusCost = "{\"Amount\":1.2377,\"Currency\":\"USD\",\"Basis\":\"Estimated\",\"RecordCount\":8,\"PricedRecordCount\":8,\"PricedTokens\":1200,\"Coverage\":1,\"Partial\":false}";
            string sonnetCost = "{\"Amount\":0.0123,\"Currency\":\"USD\",\"Basis\":\"Estimated\",\"RecordCount\":1,\"PricedRecordCount\":1,\"PricedTokens\":100,\"Coverage\":1,\"Partial\":false}";
            string noneCost = "{\"Amount\":null,\"Currency\":\"USD\",\"Basis\":null,\"RecordCount\":1,\"UnpricedRecordCount\":1,\"UnpricedTokens\":200,\"Coverage\":0,\"Partial\":true}";
            return "{\"RecordCount\":10,\"EstimatedCount\":0,\"InputTokens\":1000,\"OutputTokens\":400,\"CachedTokens\":100,\"TotalTokens\":1500,"
                + "\"EstimatedCost\":1.25,\"Cost\":" + partialCost + "," + pricing + ","
                + "\"CostByProvider\":[{\"Provider\":\"anthropic\",\"TotalTokens\":1300,\"EstimatedCost\":1.25,\"Cost\":" + opusCost + "},"
                + "{\"Provider\":\"unknown\",\"TotalTokens\":200,\"Cost\":" + noneCost + "}],"
                + "\"Buckets\":[{\"BucketStartUtc\":\"2026-10-04T10:00:00Z\",\"BucketEndUtc\":\"2026-10-04T10:15:00Z\",\"InputTokens\":1000,\"OutputTokens\":400,\"CachedTokens\":100,\"TotalTokens\":1500,"
                + "\"Models\":[{\"Model\":\"claude-opus\",\"TotalTokens\":1200}]}],"
                + "\"ByModel\":[{\"Model\":\"claude-opus\",\"InputTokens\":900,\"OutputTokens\":300,\"TotalTokens\":1200,\"Cost\":" + opusCost + "},"
                + "{\"Model\":\"claude-sonnet\",\"TotalTokens\":100,\"Cost\":" + sonnetCost + "},"
                + "{\"Model\":\"local-model\",\"TotalTokens\":200,\"Cost\":" + noneCost + "}]}";
        }

        private static StubHttpHandler TokenStub(string summaryJson)
        {
            StubHttpHandler stub = TuiFixtures.SignedInServer();
            stub.Json("GET", "/api/v1/token-usage/summary", summaryJson);
            return stub;
        }

        private static string StatusJson(bool enabled, string state, string? error)
        {
            return "{\"Enabled\":" + (enabled ? "true" : "false") + ",\"BaseUrl\":\"https://weathertop.example.com\",\"State\":\"" + state + "\",\"RefreshIntervalMinutes\":60,"
                + "\"LastAttemptUtc\":\"2026-10-04T09:00:00Z\",\"LastSuccessUtc\":" + (state == "Ready" ? "\"2026-10-04T09:00:00Z\"" : "null") + ","
                + "\"LastError\":" + (error != null ? "\"" + error + "\"" : "null") + ",\"AsOf\":\"2026-10-01\",\"ProviderCount\":3,\"ModelCount\":" + (state == "Ready" ? "42" : "0") + ",\"HistoryModelCount\":0}";
        }

        private static StubHttpHandler SettingsStub(bool enabled = false)
        {
            StubHttpHandler stub = TuiServerSettingsSuite.Stub();
            string settings = TuiServerSettingsSuite.SettingsJson(null, false);
            string weathertop = "\"Weathertop\":{\"Enabled\":" + (enabled ? "true" : "false") + ",\"BaseUrl\":\"https://weathertop.example.com\",\"RefreshIntervalMinutes\":60,\"RequestTimeoutSeconds\":15}";
            string withWeathertop = settings.Substring(0, settings.Length - 1) + "," + weathertop + "}";
            stub.Json("GET", "/api/v1/settings", withWeathertop);
            stub.On("PUT", "/api/v1/settings", body => StubHttpHandler.Response(HttpStatusCode.OK, withWeathertop));
            stub.Json("GET", "/api/v1/usage/pricing", StatusJson(enabled, enabled ? "Ready" : "Disabled", null));
            return stub;
        }

        private static TuiTestHost OpenSettings(StubHttpHandler stub, out ServerSettingsScreen screen)
        {
            TuiTestHost host = TuiCase.SignedIn(160, 50, "/server?tab=server", stub);
            ServerSettingsScreen? found = null;
            host.PumpUntil(() =>
            {
                ScreenBase? s = host.Tui.Shell.Screen;
                if (s is HubScreen hub) s = hub.Content;
                found = s as ServerSettingsScreen;
                return found != null && found.Settings != null && found.Health != null;
            }, 5000);
            if (found == null) throw new AssertionException("ServerSettingsScreen did not open");
            host.Pump();
            screen = found;
            return host;
        }

        private static T Current<T>(TuiTestHost host) where T : ScreenBase
        {
            ScreenBase? screen = host.Tui.Shell.Screen;
            if (screen is HubScreen hub) screen = hub.Content;
            if (screen is T typed) return typed;
            throw new AssertionException("current screen is " + (screen?.GetType().Name ?? "null") + ", expected " + typeof(T).Name);
        }
    }
}
