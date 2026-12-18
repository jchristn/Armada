namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Server.A2A;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.A2A;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Services.A2AStateMapping (AG-4.7): the table of task states against A2A's, row by row, both ways.
    /// </summary>
    public sealed class A2AStateMappingSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.A2AStateMapping";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Task states and A2A states", new List<TestCaseDescriptor>
            {
                Case("every_row", "Each of the eight states maps to its A2A state and back", () =>
                {
                    Dictionary<AgentTaskStateEnum, TaskState> table = new Dictionary<AgentTaskStateEnum, TaskState>
                    {
                        [AgentTaskStateEnum.Submitted] = TaskState.Submitted,
                        [AgentTaskStateEnum.Working] = TaskState.Working,
                        [AgentTaskStateEnum.InputRequired] = TaskState.InputRequired,
                        [AgentTaskStateEnum.AuthRequired] = TaskState.AuthRequired,
                        [AgentTaskStateEnum.Completed] = TaskState.Completed,
                        [AgentTaskStateEnum.Failed] = TaskState.Failed,
                        [AgentTaskStateEnum.Canceled] = TaskState.Canceled,
                        [AgentTaskStateEnum.Rejected] = TaskState.Rejected
                    };
                    AssertEqual(Enum.GetValues<AgentTaskStateEnum>().Length, table.Count, "every task state has a row");
                    foreach (KeyValuePair<AgentTaskStateEnum, TaskState> row in table)
                    {
                        AssertEqual(row.Value, A2AStateMapping.ToProtocol(row.Key), row.Key.ToString());
                        AssertEqual(row.Key, A2AStateMapping.FromProtocol(row.Value), row.Value.ToString());
                    }
                }),
                Case("unspecified_is_submitted", "An unspecified A2A state reads as Submitted", () =>
                {
                    AssertEqual(AgentTaskStateEnum.Submitted, A2AStateMapping.FromProtocol(TaskState.Unspecified));
                }),
                Case("ends_and_interruptions", "The final states agree with the protocol's terminal ones, and only input-required and auth-required interrupt", () =>
                {
                    foreach (AgentTaskStateEnum state in Enum.GetValues<AgentTaskStateEnum>())
                    {
                        TaskState mapped = A2AStateMapping.ToProtocol(state);
                        bool terminal = mapped == TaskState.Completed || mapped == TaskState.Failed || mapped == TaskState.Canceled || mapped == TaskState.Rejected;
                        AssertEqual(terminal, AgentTaskStates.IsFinal(state), state + " final");
                        AssertEqual(state == AgentTaskStateEnum.InputRequired || state == AgentTaskStateEnum.AuthRequired, A2AStateMapping.IsInterrupted(state), state + " interrupts");
                    }
                })
            });
        }

        private static TestCaseDescriptor Case(string id, string name, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, token =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new[] { TestTags.Positive });
        }
    }
}
