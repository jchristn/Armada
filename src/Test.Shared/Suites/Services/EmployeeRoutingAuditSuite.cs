namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The doctor's employee routing check names every priority no captain can match, such as a Mux endpoint name that no
    /// Mux captain uses (a live Admiral's Worker, Linter, Test Engineer and Recorder fallbacks never matched).
    /// </summary>
    public sealed class EmployeeRoutingAuditSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.EmployeeRoutingAudit";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("unmatched_mux_endpoint_is_reported", "A Mux priority whose endpoint no Mux captain uses is reported; matching priorities are not", () =>
            {
                List<Captain> captains = new List<Captain>
                {
                    new Captain("claude", AgentRuntimeEnum.ClaudeCode) { TenantId = "ten_a" },
                    new Captain("mux-qwen", AgentRuntimeEnum.Mux) { TenantId = "ten_a", RuntimeOptionsJson = "{\"schemaVersion\":1,\"endpoint\":\"qwen3-8-27b\"}" }
                };
                Employee worker = new Employee("Worker", "employee.worker") { TenantId = "ten_a" };
                worker.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode });
                worker.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
                worker.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = "homedns-qwen-3-8-27b" });
                worker.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = "qwen3-8-27b" });

                List<string> unmatched = EmployeeRoutingAudit.FindUnmatchedPriorities(new[] { worker }, captains);
                AssertEqual(2, unmatched.Count, String.Join(" | ", unmatched));
                AssertEqual("Worker priority 2 (Runtime Codex)", unmatched[0]);
                AssertEqual("Worker priority 3 (Runtime Mux, Endpoint homedns-qwen-3-8-27b)", unmatched[1]);

                Employee judge = new Employee("Judge", "employee.judge") { TenantId = "ten_a" };
                judge.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
                judge.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode, Model = "opus" });
                AssertEqual("there is no active Codex captain (Judge priority 1, Worker priority 2) | no active captain is Runtime ClaudeCode, Model opus (Judge priority 2) | "
                    + "no Mux captain uses the endpoint homedns-qwen-3-8-27b, they use qwen3-8-27b (Worker priority 3)", String.Join(" | ", EmployeeRoutingAudit.ExplainUnmatchedPriorities(new[] { worker, judge }, captains)), "why, one line per cause");
            }));

            cases.Add(Case("inactive_and_other_tenant_captains_do_not_count", "Only active captains in the employee's tenant satisfy a priority; a built-in employee with no tenant matches any tenant", () =>
            {
                List<Captain> captains = new List<Captain>
                {
                    new Captain("idle-claude", AgentRuntimeEnum.ClaudeCode) { TenantId = "ten_a", Active = false },
                    new Captain("other-tenant", AgentRuntimeEnum.Codex) { TenantId = "ten_b" }
                };
                Employee tenantEmployee = new Employee("Judge", "employee.judge") { TenantId = "ten_a" };
                tenantEmployee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode });
                tenantEmployee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
                Employee builtIn = new Employee("Architect", "employee.architect");
                builtIn.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
                Employee inactive = new Employee("Recorder", "employee.recorder") { Status = EmployeeStatusEnum.Retired };
                inactive.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Gemini });

                List<string> unmatched = EmployeeRoutingAudit.FindUnmatchedPriorities(new[] { tenantEmployee, builtIn, inactive }, captains);
                AssertEqual(2, unmatched.Count, String.Join(" | ", unmatched));
                AssertContains("Judge priority 1", unmatched[0], "an inactive captain does not satisfy it");
                AssertContains("Judge priority 2", unmatched[1], "another tenant's captain does not satisfy it");
            }));

            cases.Add(Case("no_priorities_nothing_reported", "Employees without priorities, or with none unmatched, report nothing", () =>
            {
                AssertEqual(0, EmployeeRoutingAudit.FindUnmatchedPriorities(new[] { new Employee("Worker", "employee.worker") }, new List<Captain>()).Count);
                AssertThrows<ArgumentNullException>(() => EmployeeRoutingAudit.FindUnmatchedPriorities(null!, new List<Captain>()));
            }));

            cases.Add(Case("stages_with_earlier_names_are_known", "A stage that names a built-in employee by its earlier name is known; one that names nobody is reported", () =>
            {
                Pipeline pipeline = new Pipeline("Reviewed") { TenantId = "ten_a" };
                pipeline.Stages.Add(new PipelineStage(1, "Worker"));
                pipeline.Stages.Add(new PipelineStage(2, "Security Judge"));
                Employee builder = new Employee(BuiltInEmployeeNames.SoftwareEngineer, "employee.worker") { TenantId = "ten_a", IsBuiltIn = true };
                AssertEqual("Reviewed stage 2 (Security Judge)", String.Join(" | ", EmployeeRoutingAudit.FindUnknownStages(new[] { pipeline }, new[] { builder })));
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Employee Routing Audit", cases: cases);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => { body(); return Task.CompletedTask; });
        }
    }
}
