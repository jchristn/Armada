namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>Pure matching, policy validation, and provider-neutral persistence regression descriptors.</summary>
    public sealed class EmployeeCaptainPrioritySuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Services.EmployeeCaptainPriority";

        /// <summary>Build all priority descriptors for every Touchstone runner.</summary>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(Case("inactive_priority_reactivation", () =>
            {
                Employee employee = Hierarchy();
                Captain captain = new Captain("disabled", AgentRuntimeEnum.Codex) { Active = false };
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { captain }));
                AssertNull(CaptainTierSelector.Select(new[] { captain }, null));
                captain.Active = true;
                AssertEqual(captain.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { captain })?.Id);
                AssertEqual(captain.Id, CaptainTierSelector.Select(new[] { captain }, null)?.Id);
            }));
            cases.Add(Case("ordered_runtime_classes", () =>
            {
                Employee employee = Hierarchy();
                Captain codex = new Captain("codex", AgentRuntimeEnum.Codex);
                Captain claude = new Captain("claude", AgentRuntimeEnum.ClaudeCode);
                AssertEqual(codex.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { claude, codex })?.Id);
                employee.CaptainPriorities.Reverse();
                AssertEqual(claude.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { codex, claude })?.Id);
            }));
            cases.Add(Case("fallthrough_and_wait", () =>
            {
                Employee employee = Hierarchy();
                Captain claude = new Captain("claude", AgentRuntimeEnum.ClaudeCode);
                AssertEqual(claude.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { claude })?.Id);
                employee.PriorityAvailability = EmployeePriorityAvailabilityEnum.WaitForFirstPriority;
                employee.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { claude }));
                AssertFalse(EmployeeCaptainPrioritySelector.AllowsGeneralFallback(employee));
            }));
            cases.Add(Case("exhaustion_is_explicit", () =>
            {
                Employee employee = Hierarchy();
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, Array.Empty<Captain>()));
                AssertFalse(EmployeeCaptainPrioritySelector.AllowsGeneralFallback(employee));
                employee.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                AssertTrue(EmployeeCaptainPrioritySelector.AllowsGeneralFallback(employee));
                employee.CaptainPriorities.Clear();
                AssertTrue(EmployeeCaptainPrioritySelector.AllowsGeneralFallback(employee));
            }));
            cases.Add(Case("combined_mux_fields", () =>
            {
                EmployeeCaptainPriority priority = new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Model = "gpt-oss:120b", Endpoint = "local", MinimumTier = CaptainTierEnum.Economy };
                Captain captain = new Captain("mux", AgentRuntimeEnum.Mux) { Model = "GPT-OSS:120B", RuntimeOptionsJson = "{\"endpoint\":\"LOCAL\"}" };
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(priority, captain));
                captain.RuntimeOptionsJson = "{\"endpoint\":\"other\"}";
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, captain));
                captain.RuntimeOptionsJson = "invalid json";
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, captain));
                captain.RuntimeOptionsJson = null;
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, captain));
                captain.RuntimeOptionsJson = "{\"endpoint\":\"local\"}";
                captain.Model = "other";
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, captain));
                captain.Model = "gpt-oss:120b";
                priority.MinimumTier = CaptainTierEnum.Premium;
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, captain));
                captain.Tier = CaptainTierEnum.Premium;
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(priority, captain));
                captain.Runtime = AgentRuntimeEnum.Codex;
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, captain));
            }));
            cases.Add(Case("api_endpoint_exact_identity_and_policies", () =>
            {
                EmployeeCaptainPriority priority = new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ApiEndpoint, Endpoint = "mep_Selected" };
                Captain selected = new Captain("selected", AgentRuntimeEnum.ApiEndpoint) { ModelEndpointId = "mep_Selected", Model = "same-model" };
                Captain other = new Captain("other", AgentRuntimeEnum.ApiEndpoint) { ModelEndpointId = "mep_other", Model = "same-model" };
                Employee employee = new Employee("EndpointRole", "employee.worker") { CaptainPriorities = new List<EmployeeCaptainPriority> { priority, new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex } } };
                AssertNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(priority, selected));
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, other));
                AssertEqual(selected.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { other, selected })?.Id);
                selected.ModelEndpointId = "mep_selected";
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, selected));
                selected.ModelEndpointId = "mep_Selected";
                selected.Runtime = AgentRuntimeEnum.Mux;
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(priority, selected));
                Captain fallback = new Captain("fallback", AgentRuntimeEnum.Codex);
                AssertEqual(fallback.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { other, fallback })?.Id);
                employee.PriorityAvailability = EmployeePriorityAvailabilityEnum.WaitForFirstPriority;
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { other, fallback }));
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ApiEndpoint }, other));
            }));
            cases.Add(Case("model_and_tier_only_classes", () =>
            {
                Captain captain = new Captain("captain", AgentRuntimeEnum.Gemini) { Model = "example", Tier = CaptainTierEnum.Premium };
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { Model = "EXAMPLE" }, captain));
                AssertTrue(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { MinimumTier = CaptainTierEnum.Standard }, captain));
                Employee bounded = new Employee();
                bounded.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Model = new string('m', 1024), Endpoint = new string('e', 1024) });
                AssertNull(EmployeeCaptainPrioritySelector.Validate(bounded));
                bounded.CaptainPriorities[0].Model += "m";
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(bounded));
                bounded.CaptainPriorities[0].Model = "model";
                bounded.CaptainPriorities[0].Endpoint += "e";
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(bounded));
                AssertFalse(EmployeeCaptainPrioritySelector.Matches(new EmployeeCaptainPriority { Model = "different" }, captain));
            }));
            cases.Add(Case("stable_ties", () =>
            {
                Employee employee = Hierarchy();
                Captain first = new Captain("a", AgentRuntimeEnum.Codex) { Id = "cpt_a" };
                Captain second = new Captain("b", AgentRuntimeEnum.Codex) { Id = "cpt_b" };
                AssertEqual(first.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { second, first })?.Id);
                AssertEqual(first.Id, EmployeeCaptainPrioritySelector.Select(employee, new[] { first, second })?.Id);
            }));
            cases.Add(Case("typed_json_roundtrip", () =>
            {
                Employee employee = Hierarchy();
                employee.PriorityAvailability = EmployeePriorityAvailabilityEnum.WaitForFirstPriority;
                Employee copy = JsonSerializer.Deserialize<Employee>(JsonSerializer.Serialize(employee))!;
                AssertEqual(2, copy.CaptainPriorities.Count);
                AssertEqual(AgentRuntimeEnum.Codex, copy.CaptainPriorities[0].Runtime);
                AssertEqual(employee.PriorityAvailability, copy.PriorityAvailability);
                AssertEqual(0, JsonSerializer.Deserialize<Employee>("{\"CaptainPriorities\":null}")!.CaptainPriorities.Count);
            }));
            cases.Add(Case("reject_empty", () =>
            {
                Employee employee = new Employee();
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority());
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { new Captain() }));
            }));
            cases.Add(Case("reject_null", () =>
            {
                Employee employee = new Employee();
                employee.CaptainPriorities.Add(null!);
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { new Captain() }));
            }));
            cases.Add(Case("reject_runtime", () =>
            {
                Employee employee = new Employee();
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = (AgentRuntimeEnum)999 });
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { new Captain() }));
            }));
            cases.Add(Case("reject_tier", () =>
            {
                Employee employee = new Employee();
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { MinimumTier = (CaptainTierEnum)999 });
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { new Captain() }));
            }));
            cases.Add(Case("reject_blank_model", () =>
            {
                Employee employee = new Employee();
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Model = " " });
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { new Captain() }));
            }));
            cases.Add(Case("reject_blank_endpoint", () =>
            {
                Employee employee = new Employee();
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = " " });
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { new Captain() }));
            }));
            cases.Add(Case("reject_endpoint_runtime", () =>
            {
                Employee employee = new Employee();
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Endpoint = "local", Runtime = AgentRuntimeEnum.Codex });
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                AssertNull(EmployeeCaptainPrioritySelector.Select(employee, new[] { new Captain() }));
            }));
            cases.Add(Case("reject_policy_enums", () =>
            {
                Employee employee = Hierarchy();
                employee.PriorityAvailability = (EmployeePriorityAvailabilityEnum)999;
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
                employee.PriorityAvailability = EmployeePriorityAvailabilityEnum.FallThrough;
                employee.PriorityExhaustion = (EmployeePriorityExhaustionEnum)999;
                AssertNotNull(EmployeeCaptainPrioritySelector.Validate(employee));
            }));
            cases.Add(new TestCaseDescriptor(_SuiteId, "database_roundtrip_replace_clear_delete", "All employee reads preserve relational priorities", async token =>
            {
                using (TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false))
                {
                    Employee employee = Hierarchy();
                    employee.PriorityAvailability = EmployeePriorityAvailabilityEnum.WaitForFirstPriority;
                    employee.PriorityExhaustion = EmployeePriorityExhaustionEnum.UseEligibleCaptain;
                    employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = "local", Model = "gpt-oss:120b", MinimumTier = CaptainTierEnum.Economy });
                    employee.CaptainPriorities.Insert(0, new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ApiEndpoint, Endpoint = "mep_selected" });
                    await db.Driver.Employees.CreateAsync(employee, token).ConfigureAwait(false);
                    Employee read = (await db.Driver.Employees.ReadAsync(employee.Id, token).ConfigureAwait(false))!;
                    AssertEqual(4, read.CaptainPriorities.Count);
                    AssertEqual("mep_selected", read.CaptainPriorities[0].Endpoint);
                    AssertEqual(AgentRuntimeEnum.Codex, read.CaptainPriorities[1].Runtime);
                    AssertEqual("local", read.CaptainPriorities[3].Endpoint);
                    AssertEqual("gpt-oss:120b", read.CaptainPriorities[3].Model);
                    AssertEqual(CaptainTierEnum.Economy, read.CaptainPriorities[3].MinimumTier);
                    AssertEqual(employee.PriorityAvailability, read.PriorityAvailability);
                    AssertEqual(employee.PriorityExhaustion, read.PriorityExhaustion);
                    AssertEqual(4, (await db.Driver.Employees.ReadByNameAsync(employee.Name, token).ConfigureAwait(false))!.CaptainPriorities.Count);
                    AssertEqual(4, (await db.Driver.Employees.EnumerateAsync(Armada.Core.Models.ScopedEnumerationFilter.ForTenant(Armada.Core.Constants.DefaultTenantId), token: token).ConfigureAwait(false)).Single(p => p.Id == employee.Id).CaptainPriorities.Count);
                    AssertEqual(4, (await db.Driver.Employees.EnumeratePageAsync(new EnumerationQuery(), Armada.Core.Models.ScopedEnumerationFilter.ForTenant(Armada.Core.Constants.DefaultTenantId), token: token).ConfigureAwait(false)).Objects.Single(p => p.Id == employee.Id).CaptainPriorities.Count);
                    read.CaptainPriorities.Reverse();
                    await db.Driver.Employees.UpdateAsync(read, token).ConfigureAwait(false);
                    AssertEqual(AgentRuntimeEnum.Mux, (await db.Driver.Employees.ReadAsync(employee.Id, token).ConfigureAwait(false))!.CaptainPriorities[0].Runtime);
                    read.CaptainPriorities.Clear();
                    await db.Driver.Employees.UpdateAsync(read, token).ConfigureAwait(false);
                    AssertEqual(0, (await db.Driver.Employees.ReadAsync(employee.Id, token).ConfigureAwait(false))!.CaptainPriorities.Count);
                    read.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux });
                    await db.Driver.Employees.UpdateAsync(read, token).ConfigureAwait(false);
                    await db.Driver.Employees.RetireAsync(read, null, null, token).ConfigureAwait(false);
                    AssertEqual(1, (await db.Driver.Employees.ReadAsync(read.Id, token).ConfigureAwait(false))!.CaptainPriorities.Count, "a retired employee keeps its priorities");
                }
            }));
            return new TestSuiteDescriptor(_SuiteId, "Employee captain priorities", cases);
        }

        private static Employee Hierarchy()
        {
            return new Employee("PriorityRole", "employee.worker")
            {
                CaptainPriorities = new List<EmployeeCaptainPriority>
                {
                    new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex },
                    new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode }
                }
            };
        }

        private static TestCaseDescriptor Case(string id, Action body)
        {
            return new TestCaseDescriptor(_SuiteId, id, id.Replace('_', ' '), token =>
            {
                token.ThrowIfCancellationRequested();
                body();
                return Task.CompletedTask;
            });
        }
    }
}
