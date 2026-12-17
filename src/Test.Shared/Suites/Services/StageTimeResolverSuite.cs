namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-4.2: the stage time resolver applies the precedence stage, employee, captain, endpoint, server for every
    /// setting, names the level each value came from, and leaves a stage with nothing set exactly as in 1.6.0.
    /// </summary>
    public sealed class StageTimeResolverSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.StageTimeResolver";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "precedence_table", "Every level wins over every broader level for each setting", PrecedenceTableAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "unset_is_1_6_0", "Nothing set anywhere resolves to no timeout and no budget", UnsetAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "endpoint_only_for_first_response", "The endpoint level supplies only the first-response timeout", EndpointOnlyFirstResponseAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "description_names_sources", "The description names each value and its level", DescriptionAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "null_settings_rejected", "A null settings argument throws", NullSettingsAsync, tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Stage time resolver", cases);
        }

        private static Task PrecedenceTableAsync(CancellationToken ct)
        {
            // Each row sets the levels from the given one down to the server; the narrowest set level must win.
            StageTimeSourceEnum[] levels = { StageTimeSourceEnum.Stage, StageTimeSourceEnum.Employee, StageTimeSourceEnum.Captain, StageTimeSourceEnum.Endpoint, StageTimeSourceEnum.Server };
            for (int narrowest = 0; narrowest < levels.Length; narrowest++)
            {
                ArmadaSettings settings = new ArmadaSettings { FirstResponseTimeoutMs = 5000, StageBudgetMinutes = 5, StageOverrunAction = StageOverrunActionEnum.Fail };
                Mission mission = new Mission("stage");
                Employee employee = new Employee("P", "employee.worker");
                Captain captain = new Captain("c");
                ModelEndpoint endpoint = new ModelEndpoint();
                for (int level = narrowest; level < levels.Length; level++)
                {
                    int ms = 1000 * (level + 1);
                    int minutes = level + 1;
                    switch (levels[level])
                    {
                        case StageTimeSourceEnum.Stage:
                            mission.StageFirstResponseTimeoutMs = ms; mission.StageBudgetMinutes = minutes; mission.StageOverrunAction = StageOverrunActionEnum.WarnOnly; break;
                        case StageTimeSourceEnum.Employee:
                            employee.FirstResponseTimeoutMs = ms; employee.StageBudgetMinutes = minutes; employee.OverrunAction = StageOverrunActionEnum.RerouteThenTierUp; break;
                        case StageTimeSourceEnum.Captain:
                            captain.FirstResponseTimeoutMs = ms; captain.StageBudgetMinutes = minutes; captain.OverrunAction = StageOverrunActionEnum.WarnOnly; break;
                        case StageTimeSourceEnum.Endpoint:
                            endpoint.InferenceOptions.FirstResponseTimeoutMs = ms; break;
                    }
                }

                StageTimeSettings resolved = StageTimeResolver.Resolve(settings, mission, employee, captain, endpoint);
                string label = "narrowest " + levels[narrowest];
                AssertEqual(levels[narrowest], resolved.FirstResponseTimeoutSource, label + " first response source");
                AssertEqual(levels[narrowest] == StageTimeSourceEnum.Server ? 5000 : 1000 * (narrowest + 1), resolved.FirstResponseTimeoutMs, label + " first response");

                // The endpoint carries no budget or overrun action, so those fall through to the server.
                StageTimeSourceEnum budgetLevel = levels[narrowest] == StageTimeSourceEnum.Endpoint ? StageTimeSourceEnum.Server : levels[narrowest];
                AssertEqual(budgetLevel, resolved.StageBudgetSource, label + " budget source");
                AssertEqual(budgetLevel == StageTimeSourceEnum.Server ? 5 : narrowest + 1, resolved.StageBudgetMinutes, label + " budget");
                AssertEqual(budgetLevel, resolved.OverrunActionSource, label + " overrun source");
                StageOverrunActionEnum expected = budgetLevel switch
                {
                    StageTimeSourceEnum.Stage => StageOverrunActionEnum.WarnOnly,
                    StageTimeSourceEnum.Employee => StageOverrunActionEnum.RerouteThenTierUp,
                    StageTimeSourceEnum.Captain => StageOverrunActionEnum.WarnOnly,
                    _ => StageOverrunActionEnum.Fail
                };
                AssertEqual(expected, resolved.OverrunAction, label + " overrun action");
            }

            // Levels are independent: a stage budget with a captain first response takes each from its own level.
            Mission mixed = new Mission("mixed") { StageBudgetMinutes = 20 };
            Captain slow = new Captain("gate-qwen") { FirstResponseTimeoutMs = 300000 };
            StageTimeSettings independent = StageTimeResolver.Resolve(new ArmadaSettings(), mixed, null, slow, null);
            AssertEqual(StageTimeSourceEnum.Stage, independent.StageBudgetSource, "budget from the stage");
            AssertEqual(StageTimeSourceEnum.Captain, independent.FirstResponseTimeoutSource, "first response from the captain");
            AssertEqual(StageOverrunActionEnum.RerouteThenTierUp, independent.OverrunAction, "server default action (D2)");
            return Task.CompletedTask;
        }

        private static Task UnsetAsync(CancellationToken ct)
        {
            StageTimeSettings resolved = StageTimeResolver.Resolve(new ArmadaSettings(), new Mission("plain"), new Employee("Worker", "employee.worker"), new Captain("c"), new ModelEndpoint());
            AssertTrue(resolved.IsUnset, "nothing set anywhere");
            AssertNull(resolved.FirstResponseTimeoutMs, "no first-response timeout");
            AssertNull(resolved.StageBudgetMinutes, "no budget");
            AssertEqual(StageTimeSourceEnum.None, resolved.FirstResponseTimeoutSource, "first response source none");
            AssertEqual(StageTimeSourceEnum.None, resolved.StageBudgetSource, "budget source none");
            AssertTrue(StageTimeResolver.Resolve(new ArmadaSettings(), null, null, null, null).IsUnset, "all null is unset");
            return Task.CompletedTask;
        }

        private static Task EndpointOnlyFirstResponseAsync(CancellationToken ct)
        {
            ModelEndpoint endpoint = new ModelEndpoint();
            endpoint.InferenceOptions.FirstResponseTimeoutMs = 90000;
            StageTimeSettings resolved = StageTimeResolver.Resolve(new ArmadaSettings(), null, null, new Captain("c"), endpoint);
            AssertEqual(90000, resolved.FirstResponseTimeoutMs, "endpoint first response");
            AssertEqual(StageTimeSourceEnum.Endpoint, resolved.FirstResponseTimeoutSource, "endpoint source");
            AssertNull(resolved.StageBudgetMinutes, "endpoint has no budget");
            return Task.CompletedTask;
        }

        private static Task DescriptionAsync(CancellationToken ct)
        {
            StageTimeSettings resolved = StageTimeResolver.Resolve(new ArmadaSettings(), new Mission("m") { StageBudgetMinutes = 20 }, null, new Captain("c") { FirstResponseTimeoutMs = 300000 }, null);
            string text = resolved.ToString();
            AssertContains("first response 300000 ms (Captain)", text);
            AssertContains("budget 20 min (Stage)", text);
            AssertContains("on overrun RerouteThenTierUp (Server)", text);
            return Task.CompletedTask;
        }

        private static Task NullSettingsAsync(CancellationToken ct)
        {
            AssertThrows<ArgumentNullException>(() => StageTimeResolver.Resolve(null!, null, null, null, null));
            return Task.CompletedTask;
        }
    }
}
