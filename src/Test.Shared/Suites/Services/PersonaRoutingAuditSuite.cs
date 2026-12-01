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
    /// The doctor's persona routing check names every priority no captain can match, such as a Mux endpoint name that no
    /// Mux captain uses (a live Admiral's Worker, Linter, Test Engineer and Recorder fallbacks never matched).
    /// </summary>
    public sealed class PersonaRoutingAuditSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PersonaRoutingAudit";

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
                Persona worker = new Persona("Worker", "persona.worker") { TenantId = "ten_a" };
                worker.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode });
                worker.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
                worker.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = "homedns-qwen-3-8-27b" });
                worker.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = "qwen3-8-27b" });

                List<string> unmatched = PersonaRoutingAudit.FindUnmatchedPriorities(new[] { worker }, captains);
                AssertEqual(2, unmatched.Count, String.Join(" | ", unmatched));
                AssertEqual("Worker priority 2 (Runtime Codex)", unmatched[0]);
                AssertEqual("Worker priority 3 (Runtime Mux, Endpoint homedns-qwen-3-8-27b)", unmatched[1]);
            }));

            cases.Add(Case("inactive_and_other_tenant_captains_do_not_count", "Only active captains in the persona's tenant satisfy a priority; a built-in persona with no tenant matches any tenant", () =>
            {
                List<Captain> captains = new List<Captain>
                {
                    new Captain("idle-claude", AgentRuntimeEnum.ClaudeCode) { TenantId = "ten_a", Active = false },
                    new Captain("other-tenant", AgentRuntimeEnum.Codex) { TenantId = "ten_b" }
                };
                Persona tenantPersona = new Persona("Judge", "persona.judge") { TenantId = "ten_a" };
                tenantPersona.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.ClaudeCode });
                tenantPersona.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
                Persona builtIn = new Persona("Architect", "persona.architect");
                builtIn.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.Codex });
                Persona inactive = new Persona("Recorder", "persona.recorder") { Active = false };
                inactive.CaptainPriorities.Add(new PersonaCaptainPriority { Runtime = AgentRuntimeEnum.Gemini });

                List<string> unmatched = PersonaRoutingAudit.FindUnmatchedPriorities(new[] { tenantPersona, builtIn, inactive }, captains);
                AssertEqual(2, unmatched.Count, String.Join(" | ", unmatched));
                AssertContains("Judge priority 1", unmatched[0], "an inactive captain does not satisfy it");
                AssertContains("Judge priority 2", unmatched[1], "another tenant's captain does not satisfy it");
            }));

            cases.Add(Case("no_priorities_nothing_reported", "Personas without priorities, or with none unmatched, report nothing", () =>
            {
                AssertEqual(0, PersonaRoutingAudit.FindUnmatchedPriorities(new[] { new Persona("Worker", "persona.worker") }, new List<Captain>()).Count);
                AssertThrows<ArgumentNullException>(() => PersonaRoutingAudit.FindUnmatchedPriorities(null!, new List<Captain>()));
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Persona Routing Audit", cases: cases);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => { body(); return Task.CompletedTask; });
        }
    }
}
