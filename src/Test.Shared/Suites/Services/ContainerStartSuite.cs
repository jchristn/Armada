namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Database.Postgresql;
    using Armada.Core.Services.Hosting;
    using Armada.Onboarding.Database;
    using Armada.Onboarding.Enums;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Starting in a container: the database may start later than the service, and a failed process 1 must end.
    /// </summary>
    public sealed class ContainerStartSuite : IArmadaTestSuite
    {
        private const string _Suite = "Services.ContainerStart";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("a_refused_connection_is_tried_until_the_limit", "A database that refuses connections is tried again, the reason is told once, and the wait ends at its limit", TestTags.Negative, async () =>
            {
                string connectionString = "Host=127.0.0.1;Port=" + TestPorts.Reserve(1)[0] + ";Database=x;Username=x;Password=x;Pooling=false";
                List<string> reasons = new List<string>();
                Stopwatch elapsed = Stopwatch.StartNew();
                await AssertThrowsAsync<DatabaseUnreachableException>(
                    () => PostgresqlReadiness.WaitAsync(connectionString, TimeSpan.FromSeconds(2), reasons.Add)).ConfigureAwait(false);
                AssertTrue(elapsed.Elapsed >= TimeSpan.FromSeconds(2), "it tried until the limit");
                AssertEqual(1, reasons.Count, "the reason is told once");

                // As on Windows, where a refusal alone takes about two seconds: the first attempt uses up the limit.
                reasons.Clear();
                await AssertThrowsAsync<DatabaseUnreachableException>(
                    () => PostgresqlReadiness.WaitAsync(connectionString, TimeSpan.Zero, reasons.Add)).ConfigureAwait(false);
                AssertEqual(1, reasons.Count, "the reason is told when the first attempt was the last");
            }));

            cases.Add(Case("sqlite_needs_no_wait", "The onboarding service on SQLite does not wait for anything", TestTags.Positive, () =>
            {
                OnboardingDatabase database = new OnboardingDatabase(DatabaseTypeEnum.Sqlite, "Data Source=:memory:");
                return database.WaitUntilReachableAsync(TimeSpan.Zero);
            }));

            cases.Add(Case("only_a_failing_process_1_ends_itself", "A program ends itself after an unhandled exception only as process 1, where the runtime's abort has no effect", TestTags.Positive, () =>
            {
                AssertTrue(InitProcessExit.IsNeeded(true, 1), "a failing process 1");
                AssertFalse(InitProcessExit.IsNeeded(true, 4711), "any other process ends by itself");
                AssertFalse(InitProcessExit.IsNeeded(false, 1), "a program that goes on");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(_Suite, "Starting in a container", cases);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: _Suite, caseId: caseId, displayName: displayName, tags: new List<string> { tag }, executeAsync: (CancellationToken token) => body());
        }
    }
}
