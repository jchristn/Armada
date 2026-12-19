namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Budgets (AG-7.16): none exists until a person sets one; then each scope, measure and period counts what it says, and a
    /// budget that is used up warns once or freezes its scope.
    /// </summary>
    public sealed class BudgetsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Budgets";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("none_by_default", "With no budget set nothing is limited, warned about or listed, whatever is used", TestTags.Negative, NoneAsync),
                Case("scopes", "An employee, a subtree, a root lineage and the tenant each count their own use", TestTags.Positive, ScopesAsync),
                Case("periods", "A day, a week from Monday and a month start again at zero, and a total never does", TestTags.Positive, PeriodsAsync),
                Case("cost", "A reported cost of an API key login is exact; a subscription's and a priced one are estimates, and unpriced use is named", TestTags.Positive, CostAsync),
                Case("allowance", "An allowance budget follows the login's window: all of it for the tenant, the share of an employee as an estimate", TestTags.Positive, AllowanceAsync),
                Case("warn_once", "A budget that warns gives one notice in its period, and again in the next one or after a change", TestTags.Positive, WarnAsync),
                Case("freeze_and_release", "A budget that freezes holds its scope once; a token cannot release it, and a person's release allows as much again", TestTags.Positive, FreezeAsync),
                Case("set_again_changes", "The same scope, measure, period and action is one budget, and another action is a second one", TestTags.Positive, SetAgainAsync),
                Case("refusals", "A request that is incomplete or does not fit is refused in plain words", TestTags.Negative, RefusalsAsync),
                Case("who_may", "Only a signed-in person who may release a freeze of the scope sets or clears a budget, and only those concerned see it", TestTags.Negative, WhoAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Budgets", cases);
        }

        private static async Task NoneAsync(LineageFixture fx)
        {
            BudgetService budgets = Service(fx);
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            await UseAsync(fx, 900000000, fx.Report.Id, root.Id);
            AssertEqual(0L, (await budgets.EnumerateAsync(fx.Admin, new BudgetEnumerateRequest())).TotalRecords, "none is set at install");
            AssertEqual(0, await fx.Lineages.Guard.CheckBudgetsAsync());
            AssertEqual(0, (await ActiveAsync(fx)).Count);
            AssertEqual(0, (await InboxAsync(fx, fx.Admin)).Count);
        }

        private static async Task ScopesAsync(LineageFixture fx)
        {
            BudgetService budgets = Service(fx);
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage caused = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 1, Depth = 1 });
            await UseAsync(fx, 10, fx.Executive.Id, root.Id);
            await UseAsync(fx, 100, fx.Report.Id, caused.Id);
            await UseAsync(fx, 1000, fx.Other.Id, null);
            AssertEqual(10m, await UsedAsync(budgets, fx, BudgetScopeEnum.Employee, fx.Executive.Id));
            AssertEqual(110m, await UsedAsync(budgets, fx, BudgetScopeEnum.Subtree, fx.Executive.Id));
            AssertEqual(110m, await UsedAsync(budgets, fx, BudgetScopeEnum.Lineage, root.Id), "with the lineages it opened");
            AssertEqual(1110m, await UsedAsync(budgets, fx, BudgetScopeEnum.Tenant, null));
            AssertEqual(root.Id, (await budgets.SetAsync(fx.Admin, Tokens(BudgetScopeEnum.Lineage, caused.Id, 5))).ScopeId, "a budget is on the root, whichever lineage is named");
        }

        private static async Task PeriodsAsync(LineageFixture fx)
        {
            // A Wednesday.
            fx.Now = new DateTime(2026, 3, 11, 6, 0, 0, DateTimeKind.Utc);
            BudgetService budgets = Service(fx);
            await UseAsync(fx, 1, fx.Report.Id, null, new DateTime(2026, 3, 11, 0, 0, 0, DateTimeKind.Utc));
            await UseAsync(fx, 10, fx.Report.Id, null, new DateTime(2026, 3, 9, 0, 0, 0, DateTimeKind.Utc));
            await UseAsync(fx, 100, fx.Report.Id, null, new DateTime(2026, 3, 8, 23, 59, 59, DateTimeKind.Utc));
            await UseAsync(fx, 1000, fx.Report.Id, null, new DateTime(2026, 2, 28, 23, 59, 59, DateTimeKind.Utc));
            foreach (KeyValuePair<BudgetPeriodEnum, decimal> expected in new Dictionary<BudgetPeriodEnum, decimal> { { BudgetPeriodEnum.Day, 1 }, { BudgetPeriodEnum.Week, 11 }, { BudgetPeriodEnum.Month, 111 }, { BudgetPeriodEnum.Total, 1111 } })
            {
                BudgetRequest request = Tokens(BudgetScopeEnum.Tenant, null, 5000);
                request.Period = expected.Key;
                Budget budget = await budgets.SetAsync(fx.Admin, request);
                AssertEqual(expected.Value, budget.Status!.Used, expected.Key.ToString());
                AssertEqual(expected.Key == BudgetPeriodEnum.Total, budget.Status.PeriodEndUtc == null, "only a total never starts again");
            }
        }

        private static async Task CostAsync(LineageFixture fx)
        {
            RuntimeLogin key = await LoginAsync(fx, "key", RuntimeLoginModeEnum.ApiKey);
            RuntimeLogin plan = await LoginAsync(fx, "plan", RuntimeLoginModeEnum.ConfigDirectory);
            BudgetService budgets = Service(fx);
            BudgetRequest request = new BudgetRequest { Scope = BudgetScopeEnum.Employee, ScopeId = fx.Report.Id, Measure = BudgetMeasureEnum.Cost, Period = BudgetPeriodEnum.Month, Limit = 10, Action = BudgetActionEnum.Warn };
            await UseAsync(fx, 100, fx.Report.Id, null, null, key.Id, 1.25);
            BudgetStatus status = (await budgets.SetAsync(fx.Admin, request)).Status!;
            AssertEqual(1.25m, status.Used);
            AssertFalse(status.Estimated, "billed by the token");
            AssertNull(status.Note);

            await UseAsync(fx, 100, fx.Report.Id, null, null, plan.Id, 0.5);
            status = (await budgets.SetAsync(fx.Admin, request)).Status!;
            AssertEqual(1.75m, status.Used);
            AssertTrue(status.Estimated, "a subscription does not bill it");

            await UseAsync(fx, 100, fx.Report.Id, null, null, plan.Id);
            status = (await budgets.SetAsync(fx.Admin, request)).Status!;
            AssertContains("1 usage record has no known price and is not counted", status.Note ?? "");
            AssertFalse(status.Reached);
        }

        private static async Task AllowanceAsync(LineageFixture fx)
        {
            RuntimeLogin login = await LoginAsync(fx, "plan", RuntimeLoginModeEnum.ConfigDirectory);
            BudgetService budgets = Service(fx);
            BudgetRequest tenant = new BudgetRequest { Scope = BudgetScopeEnum.Tenant, Measure = BudgetMeasureEnum.Allowance, LoginId = login.Id, Period = BudgetPeriodEnum.Week, Limit = 40, Action = BudgetActionEnum.Freeze };
            BudgetStatus status = (await budgets.SetAsync(fx.Admin, tenant)).Status!;
            AssertNull(status.Used, "no reading yet");
            AssertContains("cannot be measured yet", status.Note ?? "");
            AssertEqual(0, await fx.Lineages.Guard.CheckBudgetsAsync(), "what is not known trips nothing");

            await fx.Db.UsageSnapshots.CreateAsync(new UsageSnapshot
            {
                TenantId = Constants.DefaultTenantId, HostId = "host", Runtime = AgentRuntimeEnum.ClaudeCode, Provider = "anthropic", AccountKey = "account", LoginId = login.Id, CapturedUtc = fx.Now, ReceivedUtc = fx.Now, Status = UsageSnapshotStatusEnum.Ok,
                WindowsJson = UsageWindowsJson.Serialize(new List<UsageWindow> { new UsageWindow { Name = "weekly", UsedPercent = 48, ResetsUtc = fx.Now.AddDays(3) } })
            }, null);
            await UseAsync(fx, 750, fx.Report.Id, null, null, login.Id);
            await UseAsync(fx, 250, fx.Other.Id, null, null, login.Id);
            await UseAsync(fx, 5000, fx.Other.Id, null, fx.Now.AddDays(-6), login.Id);

            BudgetRequest one = new BudgetRequest { Scope = BudgetScopeEnum.Employee, ScopeId = fx.Report.Id, Measure = BudgetMeasureEnum.Allowance, LoginId = login.Id, Period = BudgetPeriodEnum.Week, Limit = 50, Action = BudgetActionEnum.Warn };
            status = (await budgets.SetAsync(fx.Admin, one)).Status!;
            AssertEqual(36m, status.Used, "three quarters of 48 percent");
            AssertTrue(status.Estimated);
            AssertEqual(1, await fx.Lineages.Guard.CheckBudgetsAsync(), "the tenant is past its 40 percent");
            AssertEqual(FreezeScopeEnum.Tenant, (await ActiveAsync(fx)).Single().Scope);
        }

        private static async Task WarnAsync(LineageFixture fx)
        {
            fx.Now = DateTime.UtcNow;
            BudgetService budgets = Service(fx);
            BudgetRequest request = Tokens(BudgetScopeEnum.Subtree, fx.Executive.Id, 100);
            request.Period = BudgetPeriodEnum.Day;
            Budget budget = await budgets.SetAsync(fx.Admin, request);
            await UseAsync(fx, 99, fx.Report.Id, null);
            AssertEqual(0, await fx.Lineages.Guard.CheckBudgetsAsync(), "one below");
            await UseAsync(fx, 1, fx.Report.Id, null);
            AssertEqual(1, await fx.Lineages.Guard.CheckBudgetsAsync());
            AssertEqual(0, await fx.Lineages.Guard.CheckBudgetsAsync(), "once");
            AssertEqual(0, (await ActiveAsync(fx)).Count, "work goes on");

            GuardEvent trip = (await fx.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter())).Objects.Single();
            AssertEqual(GuardEnum.Budget, trip.Guard);
            AssertEqual(GuardActionEnum.Warn, trip.Action);
            AssertEqual(budget.Id, trip.BudgetId);
            AssertEqual(100L, trip.Limit);
            AssertEqual(100L, trip.Used);
            InboxItem item = (await InboxAsync(fx, fx.Admin)).Single();
            AssertEqual(budget.Id, item.EntityId);
            AssertEqual(fx.Executive.Name, item.EntityName);
            AssertContains("limit of 100 tokens", item.Detail ?? "");
            AssertEqual(0, (await InboxAsync(fx, Outsider())).Count, "nobody else is told");

            fx.Now = fx.Now.AddDays(1);
            await UseAsync(fx, 500, fx.Report.Id, null);
            AssertEqual(1, await fx.Lineages.Guard.CheckBudgetsAsync(), "the next day");
            request.Limit = 600;
            await budgets.SetAsync(fx.Admin, request);
            AssertEqual(0, await fx.Lineages.Guard.CheckBudgetsAsync(), "raised");
            AssertEqual(0, (await InboxAsync(fx, fx.Admin)).Count, "a change ends the notice");
            request.Limit = 400;
            await budgets.SetAsync(fx.Admin, request);
            AssertEqual(1, await fx.Lineages.Guard.CheckBudgetsAsync(), "a lower limit warns again");
        }

        private static async Task FreezeAsync(LineageFixture fx)
        {
            BudgetService budgets = Service(fx);
            BudgetRequest request = Tokens(BudgetScopeEnum.Subtree, fx.Executive.Id, 100);
            request.Action = BudgetActionEnum.Freeze;
            Budget budget = await budgets.SetAsync(fx.Admin, request);
            await UseAsync(fx, 120, fx.Report.Id, null);
            AssertEqual(1, await fx.Lineages.Guard.CheckBudgetsAsync());
            AssertEqual(0, await fx.Lineages.Guard.CheckBudgetsAsync(), "frozen once");
            Freeze freeze = (await ActiveAsync(fx)).Single();
            AssertEqual(FreezeScopeEnum.Subtree, freeze.Scope);
            AssertEqual(fx.Executive.Id, freeze.ScopeId);
            AssertEqual(GuardEnum.Budget, freeze.Guard);
            AssertEqual(budget.Id, freeze.BudgetId);
            AssertFalse(freeze.Cancel, "work that runs may finish");
            AssertNotNull(await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, fx.Report.Id, null));
            AssertNull(await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, fx.Other.Id, null));

            await AssertThrowsAsync<PersonOnlyException>(() => fx.Freezes.ReleaseAsync(Token(), freeze.Id, "go on", "test"));
            await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, "go on", "test");
            AssertEqual(200m, (await budgets.ReadAsync(fx.Admin, budget.Id)).Status!.Limit, "as much again");
            AssertEqual(0, await fx.Lineages.Guard.CheckBudgetsAsync(), "120 of 200");
            await UseAsync(fx, 80, fx.Report.Id, null);
            AssertEqual(1, await fx.Lineages.Guard.CheckBudgetsAsync(), "200 of 200");
            Budget cleared = await budgets.ClearAsync(fx.Admin, budget.Id);
            AssertEqual((await ActiveAsync(fx)).Single().Id, cleared.Status!.FreezeId, "clearing names the freeze that stays");
            await AssertThrowsAsync<KeyNotFoundException>(() => budgets.ReadAsync(fx.Admin, budget.Id));
        }

        private static async Task SetAgainAsync(LineageFixture fx)
        {
            BudgetService budgets = Service(fx);
            Budget first = await budgets.SetAsync(fx.Admin, Tokens(BudgetScopeEnum.Tenant, null, 100));
            Budget changed = await budgets.SetAsync(fx.Admin, Tokens(BudgetScopeEnum.Tenant, null, 250));
            AssertEqual(first.Id, changed.Id);
            AssertEqual(250m, (await budgets.ReadAsync(fx.Admin, first.Id)).Limit);
            BudgetRequest hard = Tokens(BudgetScopeEnum.Tenant, null, 300);
            hard.Action = BudgetActionEnum.Freeze;
            await budgets.SetAsync(fx.Admin, hard);
            AssertEqual(2L, (await budgets.EnumerateAsync(fx.Admin, new BudgetEnumerateRequest())).TotalRecords, "warn at 250 and freeze at 300");
            AssertEqual(0L, (await budgets.EnumerateAsync(fx.Admin, new BudgetEnumerateRequest { Measure = BudgetMeasureEnum.Cost })).TotalRecords);
            EnumerationResult<Budget> page = await budgets.EnumerateAsync(fx.Admin, new BudgetEnumerateRequest { MaxResults = 1 });
            AssertEqual(1, page.Objects.Count);
            AssertEqual(2L, page.TotalRecords);
        }

        private static async Task RefusalsAsync(LineageFixture fx)
        {
            BudgetService budgets = Service(fx);
            await RefusedAsync(budgets, fx, r => r.Limit = null, "Armada suggests no figure");
            await RefusedAsync(budgets, fx, r => r.Action = null, "Warn, Freeze");
            await RefusedAsync(budgets, fx, r => r.Period = null, "Period");
            await RefusedAsync(budgets, fx, r => r.Limit = 1.5m, "whole number");
            await RefusedAsync(budgets, fx, r => r.Limit = 0, "whole number");
            await RefusedAsync(budgets, fx, r => r.Period = BudgetPeriodEnum.FiveHours, "Allowance only");
            await RefusedAsync(budgets, fx, r => r.ScopeId = "emp_x", "takes no ScopeId");
            await RefusedAsync(budgets, fx, r => r.Scope = BudgetScopeEnum.Employee, "needs ScopeId");
            await RefusedAsync(budgets, fx, r => r.LoginId = "rlg_x", "Allowance only");
            await RefusedAsync(budgets, fx, r => { r.Measure = BudgetMeasureEnum.Allowance; r.Period = BudgetPeriodEnum.Week; r.Limit = 50; }, "needs LoginId");
            await RefusedAsync(budgets, fx, r => { r.Measure = BudgetMeasureEnum.Allowance; r.Limit = 50; }, "FiveHours or Week");
            await AssertThrowsAsync<KeyNotFoundException>(() => budgets.SetAsync(fx.Admin, Tokens(BudgetScopeEnum.Employee, "emp_missing", 5)));
            await AssertThrowsAsync<KeyNotFoundException>(() => budgets.SetAsync(fx.Admin, Tokens(BudgetScopeEnum.Lineage, "lin_missing", 5)));
            AssertEqual(0, (await fx.Db.Budgets.EnumerateAsync(null)).Count);
        }

        private static async Task WhoAsync(LineageFixture fx)
        {
            BudgetService budgets = Service(fx);
            Budget subtree = await budgets.SetAsync(fx.Admin, Tokens(BudgetScopeEnum.Subtree, fx.Executive.Id, 100));
            Budget tenant = await budgets.SetAsync(fx.Admin, Tokens(BudgetScopeEnum.Tenant, null, 100));
            await AssertThrowsAsync<PersonOnlyException>(() => budgets.SetAsync(Token(), Tokens(BudgetScopeEnum.Tenant, null, 900)));
            await AssertThrowsAsync<PersonOnlyException>(() => budgets.ClearAsync(Token(), tenant.Id));
            AuthContext outsider = Outsider();
            await AssertThrowsAsync<UnauthorizedAccessException>(() => budgets.SetAsync(outsider, Tokens(BudgetScopeEnum.Tenant, null, 900)));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => budgets.ClearAsync(outsider, tenant.Id));
            await AssertThrowsAsync<KeyNotFoundException>(() => budgets.ReadAsync(outsider, subtree.Id), "of an office it does not belong to");
            AssertEqual(tenant.Id, (await budgets.EnumerateAsync(outsider, new BudgetEnumerateRequest())).Objects.Single().Id);

            AuthContext run = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, AuthMethod = "Run", RunTokenId = "rtk_x", EmployeeId = fx.Report.Id };
            AssertEqual(2L, (await budgets.EnumerateAsync(run, new BudgetEnumerateRequest())).TotalRecords, "a run sees what counts it");
            await AssertThrowsAsync<PersonOnlyException>(() => budgets.SetAsync(run, Tokens(BudgetScopeEnum.Subtree, fx.Executive.Id, 900)));
            run.EmployeeId = fx.Other.Id;
            AssertEqual(1L, (await budgets.EnumerateAsync(run, new BudgetEnumerateRequest())).TotalRecords, "and no other team's");

            AuthContext foreign = new AuthContext { IsAuthenticated = true, TenantId = "ten_other", UserId = "usr_other", IsTenantAdmin = true, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session };
            await AssertThrowsAsync<KeyNotFoundException>(() => budgets.ReadAsync(foreign, tenant.Id));
            await AssertThrowsAsync<KeyNotFoundException>(() => budgets.SetAsync(foreign, Tokens(BudgetScopeEnum.Employee, fx.Report.Id, 5)));
        }

        private static async Task RefusedAsync(BudgetService budgets, LineageFixture fx, Action<BudgetRequest> change, string expected)
        {
            BudgetRequest request = Tokens(BudgetScopeEnum.Tenant, null, 100);
            change(request);
            try
            {
                await budgets.SetAsync(fx.Admin, request).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                AssertContains(expected, ex.Message);
                return;
            }

            throw new AssertionException("expected a refusal with: " + expected);
        }

        private static BudgetService Service(LineageFixture fx)
        {
            return new BudgetService(fx.Db, fx.Logging, fx.Lineages.Guard.Meter, fx.Freezes);
        }

        private static BudgetRequest Tokens(BudgetScopeEnum scope, string? scopeId, decimal limit)
        {
            return new BudgetRequest { Scope = scope, ScopeId = scopeId, Measure = BudgetMeasureEnum.Tokens, Period = BudgetPeriodEnum.Month, Limit = limit, Action = BudgetActionEnum.Warn };
        }

        private static async Task<decimal?> UsedAsync(BudgetService budgets, LineageFixture fx, BudgetScopeEnum scope, string? scopeId)
        {
            return (await budgets.SetAsync(fx.Admin, Tokens(scope, scopeId, 5000)).ConfigureAwait(false)).Status!.Used;
        }

        private static Task UseAsync(LineageFixture fx, long tokens, string? employeeId, string? lineageId, DateTime? at = null, string? loginId = null, double? cost = null)
        {
            return fx.Db.TokenUsage.CreateAsync(new TokenUsageRecord
            {
                TenantId = Constants.DefaultTenantId, Runtime = "ClaudeCode", Model = "a-model", Source = "mission", InputTokens = tokens, TotalTokens = tokens, CreatedUtc = at ?? fx.Now,
                EmployeeId = employeeId, LineageId = lineageId, LoginId = loginId, ReportedCost = cost, CostCurrency = cost == null ? null : "USD"
            });
        }

        private static Task<RuntimeLogin> LoginAsync(LineageFixture fx, string name, RuntimeLoginModeEnum mode)
        {
            return fx.Db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = Constants.DefaultTenantId, Name = name, Runtime = AgentRuntimeEnum.ClaudeCode, Mode = mode });
        }

        private static AuthContext Token()
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, AuthMethod = "Bearer" };
        }

        private static AuthContext Outsider()
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = "usr_outsider", AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session };
        }

        private static async Task<List<InboxItem>> InboxAsync(LineageFixture fx, AuthContext caller)
        {
            EnumerationResult<InboxItem> page = await new InboxService(fx.Db, fx.Logging, fx.Settings).EnumerateAsync(caller, new EnumerationQuery { MaxResults = 100 }).ConfigureAwait(false);
            return page.Objects.Where(i => i.Kind == InboxItemKinds.BudgetWarning).ToList();
        }

        private static Task<List<Freeze>> ActiveAsync(LineageFixture fx)
        {
            return fx.Db.Freezes.EnumerateActiveAsync(Constants.DefaultTenantId);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<LineageFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
