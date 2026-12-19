namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Seeds what a person looks at to keep control: what employees did, a budget, a trial of a new definition, the backlog, and
    /// which repositories use the package of another.
    /// </summary>
    public sealed class OversightSeeder
    {
        private readonly DemoStory _Story;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="story">The organization and its time.</param>
        /// <exception cref="ArgumentNullException">Thrown when story is null.</exception>
        public OversightSeeder(DemoStory story)
        {
            _Story = story ?? throw new ArgumentNullException(nameof(story));
        }

        /// <summary>
        /// Seed.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task SeedAsync()
        {
            await ActsAsync().ConfigureAwait(false);
            await DependenciesAsync().ConfigureAwait(false);
            await BacklogAsync().ConfigureAwait(false);
            await _Story.Rows.AddAsync("budgets", new Row
            {
                ["id"] = _Story.Id("bdg_"), ["scope_kind"] = BudgetScopeEnum.Subtree, ["scope_id"] = _Story.IdOf(DemoStory.Executive), ["measure"] = BudgetMeasureEnum.Cost, ["period"] = BudgetPeriodEnum.Week, ["limit_micros"] = 60_000_000L, ["action"] = BudgetActionEnum.Warn,
                ["reason"] = "Say so when a week gets expensive.", ["set_by_user_id"] = _Story.People.OwnerId, ["created_utc"] = _Story.Ago(30)
            }).ConfigureAwait(false);
            await _Story.Rows.ExecuteAsync("INSERT INTO employee_tool_grants (employee_id, tool_server_id, tenant_id, granted_by_user_id, created_utc) SELECT @employee, id, tenant_id, @user, @at FROM tool_servers WHERE name = 'order-search'",
                new Row { ["employee"] = _Story.IdOf("QA Engineer"), ["user"] = _Story.People.OwnerId, ["at"] = _Story.Ago(30) }).ConfigureAwait(false);

            // The Local Engineer got less time two weeks ago. A trial showed that it helps.
            await _Story.Rows.ExecuteAsync("INSERT INTO retune_trials (id, tenant_id, employee_id, kind, state, outcome, revision_id, revision_number, baseline_revision_id, origin, share_percent, window_missions, candidate_runs, candidate_passed, baseline_runs, baseline_passed, summary, started_by_user_id, reason, created_utc, finished_utc, last_update_utc)"
                + " SELECT @id, n.tenant_id, n.employee_id, 'Trial', 'Finished', 'Better', n.id, n.revision_number, o.id, 'PersonDirected', 50, 20, 11, 9, 12, 5, @summary, @user, @reason, @begun, @ended, @ended FROM employee_revisions n JOIN employee_revisions o ON o.employee_id = n.employee_id AND o.revision_number = 1 WHERE n.employee_id = @employee AND n.revision_number = 2",
                new Row
                {
                    ["id"] = _Story.Id("rtr_"), ["summary"] = "9 of 11 passed with the new definition, 5 of 12 with the old one.", ["user"] = _Story.People.OwnerId, ["reason"] = "Tasks that take longer come back from the Judge.", ["begun"] = _Story.Ago(14), ["ended"] = _Story.Ago(6), ["employee"] = _Story.IdOf("Local Engineer")
                }).ConfigureAwait(false);
        }

        private async Task ActsAsync()
        {
            async Task Act(string who, DutyEnum duty, string tool, string summary, double days, AgentActDecisionEnum decision = AgentActDecisionEnum.Allowed, AgentActResultEnum result = AgentActResultEnum.Succeeded)
            {
                await _Story.Rows.AddAsync("agent_audit", new Row
                {
                    ["id"] = _Story.Id("act_"), ["tool"] = tool, ["read_only"] = false, ["decision"] = decision, ["result"] = result, ["error_code"] = decision == AgentActDecisionEnum.Refused ? "AuthorityMissing" : null, ["summary"] = summary, ["duration_ms"] = 40 + (summary.Length * 3), ["created_utc"] = _Story.Ago(days)
                }, _Story.By(who, duty, null)).ConfigureAwait(false);
            }

            await Act(DemoStory.Executive, DutyEnum.Manage, "dispatch", "title=Partial refunds, vessel=checkout-api", 3.1).ConfigureAwait(false);
            await Act(DemoStory.Executive, DutyEnum.Manage, "assign_work", "employee=Engineering Director, title=See that partial refunds do not disturb the audit", 3.05).ConfigureAwait(false);
            await Act("Engineering Director", DutyEnum.Manage, "assign_work", "employee=Senior Engineer, title=Refund a part of an order", 2.9).ConfigureAwait(false);
            await Act("Software Architect", DutyEnum.Plan, "armada_submit_plan", "3 pieces of work", 2.7).ConfigureAwait(false);
            await Act("Senior Engineer", DutyEnum.Build, "get_secret", "secret=payments-sandbox", 2.4).ConfigureAwait(false);
            await Act("Senior Engineer", DutyEnum.Build, "raise_escalation", "question=Should a refund be possible after 90 days?", 0.4).ConfigureAwait(false);
            await Act("Quality Judge", DutyEnum.Judge, "file_finding", "statement=The ledger export does not say why money was given back", 1.8).ConfigureAwait(false);
            await Act("Engineer", DutyEnum.Build, "answer_finding", "answer=Rejected, the columns must not change before the audit", 1.6).ConfigureAwait(false);
            await Act("QA Lead", DutyEnum.Manage, "file_report", "title=The same two doubts come back", 1.2).ConfigureAwait(false);
            await Act("Technical Writer", DutyEnum.Build, "publish_package", "package=Larkspur.DesignKit, version=2.3.1", 4.2, AgentActDecisionEnum.Refused, AgentActResultEnum.NotPerformed).ConfigureAwait(false);
            await Act(DemoStory.Executive, DutyEnum.Manage, "create_employee", "name=Translator, duty=Converse", 19.2, AgentActDecisionEnum.NeedsApproval, AgentActResultEnum.NotPerformed).ConfigureAwait(false);
            await Act("Release Engineer", DutyEnum.Release, "publish_package", "package=Larkspur.DesignKit, version=2.3.0", 4.95).ConfigureAwait(false);
        }

        // Both sites take their styles from the design kit, so a release of it updates them.
        private async Task DependenciesAsync()
        {
            foreach (string name in DemoRepositories.All.Keys)
                await _Story.Rows.AddAsync("fleet_manifest_scans", new Row { ["vessel_id"] = _Story.Vessels[name].Id, ["scanned_utc"] = _Story.Now }).ConfigureAwait(false);
            await _Story.Rows.AddAsync("fleet_packages", new Row
            {
                ["vessel_id"] = _Story.Vessels["design-kit"].Id, ["ecosystem"] = PackageEcosystemEnum.NuGet, ["package_name"] = "Larkspur.DesignKit", ["package_key"] = "larkspur.designkit", ["package_version"] = "2.3.0", ["manifest_path"] = "Larkspur.DesignKit.csproj", ["scanned_utc"] = _Story.Now
            }).ConfigureAwait(false);
            foreach (string user in new[] { "storefront", "help-center" })
                await _Story.Rows.AddAsync("fleet_dependencies", new Row
                {
                    ["vessel_id"] = _Story.Vessels[user].Id, ["ecosystem"] = PackageEcosystemEnum.NuGet, ["package_name"] = "Larkspur.DesignKit", ["package_key"] = "larkspur.designkit", ["version_spec"] = "2.3.0", ["manifest_path"] = DemoRepositories.StylesManifest, ["scanned_utc"] = _Story.Now
                }).ConfigureAwait(false);
        }

        private async Task BacklogAsync()
        {
            async Task Item(string title, string text, string kind, string priority, string state, string vessel, double days, string[] criteria)
            {
                await _Story.Rows.AddAsync("objectives", new Row
                {
                    ["id"] = _Story.Id("obj_"), ["user_id"] = _Story.People.OwnerId, ["title"] = title, ["description"] = text, ["status"] = "Draft", ["kind"] = kind, ["priority"] = priority, ["rank"] = (int)days, ["backlog_state"] = state, ["effort"] = "S",
                    ["acceptance_criteria_json"] = JsonSerializer.Serialize(criteria), ["vessel_ids_json"] = JsonSerializer.Serialize(new[] { _Story.Vessels[vessel].Id }), ["created_utc"] = _Story.Ago(days)
                }).ConfigureAwait(false);
            }

            await Item("Wish lists", "Customers want to keep things for later and show them to somebody.", "Feature", "P1", "Refining", "storefront", 9, new[] { "A list survives signing out", "A list can be shared with a link" }).ConfigureAwait(false);
            await Item("Pay in two parts", "Asked for by eleven customers this month. Finance wants to see the cost first.", "Research", "P2", "Triaged", "checkout-api", 12, new[] { "The cost of a late second part is known" }).ConfigureAwait(false);
            await Item("The search forgets the filter on the second page", "Filter by size, open the second page: all sizes are back.", "Bug", "P1", "ReadyForDispatch", "storefront", 3, new[] { "The filter holds on every page" }).ConfigureAwait(false);
            await Item("Say what a parcel weighs", "Some customers pay for a carrier by weight.", "Feature", "P3", "Inbox", "help-center", 1, Array.Empty<string>()).ConfigureAwait(false);
        }
    }
}
