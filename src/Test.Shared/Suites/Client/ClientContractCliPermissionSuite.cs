namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for CLI tool permissions: request list, get, and decide (no prompt
    /// is pending on a fresh server, so get and decide of an unknown id must fail), rule create, get, list, update, and
    /// delete, and the captain and conversation policy overrides.
    /// </summary>
    public sealed class ClientContractCliPermissionSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Contract.CliPermissions";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("requests", "CLI permission requests: list by status; get and decide an unknown id fail", async (c, fx) =>
            {
                EnumerationResult<CliPermissionRequest> page = (await c.CliPermissions.ListRequestsAsync(new CliPermissionRequestEnumerateRequest { Status = "Pending", MaxResults = 5 }))!;
                AssertNotNull(page, "list");
                AssertTrue(page.Success, "page success");
                AssertEqual(5, page.MaxResults, "page size echoed");
                AssertTrue(page.Objects.Count <= 5, "bounded page");
                List<CliPermissionRequest> pending = page.Objects;
                AssertTrue(pending.All(r => r.Status == CliPermissionRequestStatusEnum.Pending), "status filter");
                await ClientContract.ExpectErrorAsync(() => c.CliPermissions.GetRequestAsync("cpr_missing"), "get unknown", 404, 404);
                CliPermissionDecisionRequest decision = new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.AllowOnce };
                await ClientContract.ExpectErrorAsync(() => c.CliPermissions.DecideRequestAsync("cpr_missing", decision), "decide unknown", 404, 404);
            }));

            cases.Add(Case("rules", "CLI permission rules: create, get, list, update, delete", async (c, fx) =>
            {
                string s = ClientContract.Suffix();
                CliPermissionRule rule = new CliPermissionRule();
                rule.Pattern = "Bash(git status " + s + ":*)";
                rule.Action = CliPermissionRuleActionEnum.Allow;
                rule.Scope = CliPermissionRuleScopeEnum.Global;
                rule.Description = "contract";
                CliPermissionRule created = (await c.CliPermissions.CreateRuleAsync(rule))!;
                AssertEqual(rule.Pattern, created.Pattern, "created pattern");
                AssertEqual(rule.Pattern, (await c.CliPermissions.GetRuleAsync(created.Id))?.Pattern, "get");
                List<CliPermissionRule> global = (await c.CliPermissions.ListRulesAsync(new CliPermissionRuleQuery { Scope = CliPermissionRuleScopeEnum.Global }))!;
                EnumerationResult<CliPermissionRule>? rulePage = await c.CliPermissions.EnumerateRulesAsync(new CliPermissionRuleQuery { Scope = CliPermissionRuleScopeEnum.Global, MaxResults = 1 });
                AssertEqual((long)global.Count, rulePage!.TotalRecords, "page total matches every rule");
                AssertTrue(rulePage.Objects.Count <= 1, "rule page bounded");
                AssertTrue(global.Any(r => r.Id == created.Id), "listed");
                created.Description = "updated";
                created.Action = CliPermissionRuleActionEnum.Deny;
                CliPermissionRule updated = (await c.CliPermissions.UpdateRuleAsync(created.Id, created))!;
                AssertEqual("updated", updated.Description, "description updated");
                AssertEqual(CliPermissionRuleActionEnum.Deny, updated.Action, "action updated");
                await c.CliPermissions.DeleteRuleAsync(created.Id);
                await ClientContract.ExpectErrorAsync(() => c.CliPermissions.GetRuleAsync(created.Id), "deleted", 404, 404);
            }));

            cases.Add(Case("policies", "Captain and conversation CLI permission policy set and clear", async (c, fx) =>
            {
                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "contract-cli-" + ClientContract.Suffix());
                Captain? refused = await c.CliPermissions.SetCaptainPolicyAsync(captain.Id, CliPermissionPolicyEnum.Refuse);
                AssertEqual(CliPermissionPolicyEnum.Refuse, refused?.CliPermissionPolicy, "captain policy set");
                Captain? cleared = await c.CliPermissions.SetCaptainPolicyAsync(captain.Id, null);
                AssertNull(cleared?.CliPermissionPolicy, "captain policy cleared");

                Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Contract CLI " + ClientContract.Suffix(), Duties = new List<DutyEnum> { DutyEnum.Build } }))!;
                AssertEqual(CliPermissionPolicyEnum.Refuse, (await c.CliPermissions.SetEmployeePolicyAsync(employee.Id, CliPermissionPolicyEnum.Refuse))?.CliPermissionPolicy, "employee policy set");
                AssertNull((await c.CliPermissions.SetEmployeePolicyAsync(employee.Id, null))?.CliPermissionPolicy, "employee policy cleared");

                Conversation thread = (await c.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Contract CLI policy", CaptainId = captain.Id }))!;
                Conversation? overridden = await c.Conversations.SetCommandPolicyAsync(thread.Id, CliPermissionPolicyEnum.Refuse);
                AssertEqual(CliPermissionPolicyEnum.Refuse, overridden?.CliPermissionPolicy, "thread override set");
                AssertEqual(CliPermissionPolicySourceEnum.Conversation, overridden?.CliPermission?.Source, "resolution names the conversation");
                Conversation? inherited = await c.Conversations.SetCommandPolicyAsync(thread.Id, null);
                AssertNull(inherited?.CliPermissionPolicy, "thread override cleared");
                await c.Conversations.DeleteAsync(thread.Id);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: CLI tool permissions", cases: cases);
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body);
        }

        #endregion
    }
}
