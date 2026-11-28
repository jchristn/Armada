namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The runtime login summary (UX2-21): <see cref="RuntimeLoginOverviewBuilder"/> counts by status, harness and host,
    /// lists the logins that need attention most urgent first (capped, with the full count), finds the active login
    /// closest to each limit, skips drained logins and logins without usage, and masks account emails per the identity
    /// display setting.
    /// </summary>
    public sealed class RuntimeLoginOverviewSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RuntimeLoginOverview";
        private static readonly DateTime _Now = new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("counts_by_status_runtime_and_host", "Total, active and signed-in counts; per status in status order, per harness most first, per host Admiral first with Harbor names", () =>
            {
                List<RuntimeLogin> logins = new List<RuntimeLogin>
                {
                    Login("personal", RuntimeLoginStatusEnum.SignedIn),
                    Login("foundation", RuntimeLoginStatusEnum.SignedIn, harborId: "hbr_studio"),
                    Login("work", RuntimeLoginStatusEnum.SignedOut, harborId: "hbr_studio"),
                    Login("codex-a", RuntimeLoginStatusEnum.Unverified, runtime: AgentRuntimeEnum.Codex, active: false)
                };
                Dictionary<string, string> hosts = new Dictionary<string, string> { ["hbr_studio"] = "studio-mac" };
                RuntimeLoginOverview overview = new RuntimeLoginOverviewBuilder().Build(logins, hosts, _Now);

                AssertEqual(4, overview.Total, "total");
                AssertEqual(3, overview.Active, "active");
                AssertEqual(2, overview.SignedIn, "signed in");
                AssertEqual("Unverified:1,SignedIn:2,SignedOut:1", String.Join(",", overview.ByStatus.Select(s => s.Status + ":" + s.Count)), "by status in status order, empty statuses left out");
                AssertEqual("ClaudeCode:3:2,Codex:1:0", String.Join(",", overview.ByRuntime.Select(r => r.Runtime + ":" + r.Count + ":" + r.SignedIn)), "by runtime");
                AssertEqual("Admiral::2:1,studio-mac:hbr_studio:2:1", String.Join(",", overview.ByHost.Select(h => h.HostName + ":" + h.HarborId + ":" + h.Count + ":" + h.SignedIn)), "by host");
                AssertEqual(7, overview.ExpiryWarningDays, "warning window echoed");
                AssertEqual(_Now, overview.ComputedUtc, "computed time");
                return Task.CompletedTask;
            }));

            cases.Add(Case("attention_most_urgent_first_capped", "Attention lists signed out, expired, unreachable, error, renewal failing and expiring in that order, then by name, at most 25 with the full count", () =>
            {
                List<RuntimeLogin> logins = new List<RuntimeLogin>
                {
                    Login("soon", RuntimeLoginStatusEnum.SignedIn, expires: _Now.AddDays(2)),
                    Login("later", RuntimeLoginStatusEnum.SignedIn, expires: _Now.AddDays(30)),
                    Login("renewal", RuntimeLoginStatusEnum.SignedIn, renewalFailures: 2),
                    Login("broken", RuntimeLoginStatusEnum.Error),
                    Login("far", RuntimeLoginStatusEnum.Unreachable),
                    Login("old", RuntimeLoginStatusEnum.Expired),
                    Login("b-out", RuntimeLoginStatusEnum.SignedOut),
                    Login("a-out", RuntimeLoginStatusEnum.SignedOut)
                };
                RuntimeLoginOverview overview = new RuntimeLoginOverviewBuilder().Build(logins, null, _Now);
                AssertEqual(7, overview.AttentionCount, "every login but the one expiring in 30 days");
                AssertEqual("a-out:SignedOut,b-out:SignedOut,old:Expired,far:Unreachable,broken:Error,renewal:RenewalFailing,soon:Expiring",
                    String.Join(",", overview.Attention.Select(a => a.Login.Name + ":" + a.Reason)), "most urgent first, then by name");
                AssertEqual(_Now.AddDays(2), overview.Attention.Last().LoginExpiresUtc, "expiry carried");

                List<RuntimeLogin> many = Enumerable.Range(0, 40).Select(i => Login("out-" + i.ToString("D2"), RuntimeLoginStatusEnum.SignedOut)).ToList();
                RuntimeLoginOverview capped = new RuntimeLoginOverviewBuilder().Build(many, null, _Now);
                AssertEqual(40, capped.AttentionCount, "full count");
                AssertEqual(RuntimeLoginOverview.MaxAttention, capped.Attention.Count, "named rows capped");

                RuntimeLoginOverview narrow = new RuntimeLoginOverviewBuilder { ExpiryWarningDays = 1 }.Build(logins, null, _Now);
                AssertFalse(narrow.Attention.Any(a => a.Login.Name == "soon"), "outside a one-day warning window");
                return Task.CompletedTask;
            }));

            cases.Add(Case("closest_to_each_limit", "The active login with the least weekly and five-hour allowance left; drained logins and logins without usage are never the closest", () =>
            {
                List<RuntimeLogin> logins = new List<RuntimeLogin>
                {
                    Login("light", RuntimeLoginStatusEnum.SignedIn, usage: Usage(10, 40)),
                    Login("heavy", RuntimeLoginStatusEnum.SignedIn, usage: Usage(90, 20)),
                    Login("drained", RuntimeLoginStatusEnum.SignedIn, active: false, usage: Usage(99, 99)),
                    Login("nothing", RuntimeLoginStatusEnum.SignedIn, usage: new RuntimeLoginUsageSummary()),
                    Login("none", RuntimeLoginStatusEnum.SignedIn)
                };
                RuntimeLoginOverview overview = new RuntimeLoginOverviewBuilder().Build(logins, null, _Now);
                AssertEqual("light", overview.ClosestWeekly?.Login.Name, "weekly");
                AssertEqual(60.0, overview.ClosestWeekly?.LeftPercent, "weekly left");
                AssertEqual(_Now.AddDays(4), overview.ClosestWeekly?.ResetsUtc, "weekly reset");
                AssertEqual("heavy", overview.ClosestFiveHour?.Login.Name, "five-hour");
                AssertEqual(10.0, overview.ClosestFiveHour?.LeftPercent, "five-hour left");

                RuntimeLoginOverview empty = new RuntimeLoginOverviewBuilder().Build(new[] { Login("none", RuntimeLoginStatusEnum.SignedIn) }, null, _Now);
                AssertNull(empty.ClosestWeekly, "no usage, no closest");
                AssertNull(empty.ClosestFiveHour, "no usage, no closest");
                return Task.CompletedTask;
            }));

            cases.Add(Case("masks_identity_and_never_carries_credentials", "Account emails follow the identity display setting; the summary rows carry no API key", () =>
            {
                RuntimeLogin login = Login("personal", RuntimeLoginStatusEnum.SignedOut);
                login.AccountEmail = "personal@example.com";
                login.ApiKeyPreview = "7Q9z";
                RuntimeLoginOverview overview = new RuntimeLoginOverviewBuilder { IdentityDisplay = RuntimeLoginIdentityDisplayEnum.Masked }.Build(new[] { login }, null, _Now);
                string? shown = overview.Attention.Single().Login.AccountEmail;
                AssertNotNull(shown, "masked email present");
                AssertFalse(shown!.Contains("personal@", StringComparison.Ordinal), "masked: " + shown);
                AssertEqual("personal@example.com", login.AccountEmail, "the stored login is not changed");
                string json = System.Text.Json.JsonSerializer.Serialize(overview);
                AssertFalse(json.Contains("7Q9z", StringComparison.Ordinal), "no key preview in the summary");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Runtime login summary", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RuntimeLogin Login(string name, RuntimeLoginStatusEnum status, AgentRuntimeEnum runtime = AgentRuntimeEnum.ClaudeCode, string? harborId = null, bool active = true, DateTime? expires = null, int renewalFailures = 0, RuntimeLoginUsageSummary? usage = null)
        {
            return new RuntimeLogin
            {
                Name = name,
                Runtime = runtime,
                HarborId = harborId,
                Status = status,
                Active = active,
                LoginExpiresUtc = expires,
                RenewalFailureStreak = renewalFailures,
                Usage = usage
            };
        }

        private static RuntimeLoginUsageSummary Usage(double fiveHour, double weekly)
        {
            return new RuntimeLoginUsageSummary
            {
                FiveHourUsedPercent = fiveHour,
                FiveHourResetsUtc = _Now.AddHours(3),
                WeeklyUsedPercent = weekly,
                WeeklyResetsUtc = _Now.AddDays(4),
                Status = UsageSnapshotStatusEnum.Ok,
                SnapshotCount = 1
            };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: token => body(), tags: new List<string> { TestTags.Positive });

        #endregion
    }
}
