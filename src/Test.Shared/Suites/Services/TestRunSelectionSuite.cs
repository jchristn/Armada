namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The parts of a split test run hold every suite once, and a failure says why when it happens.
    /// </summary>
    public sealed class TestRunSelectionSuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Services.TestRunSelection";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(_SuiteId, "Test Run Selection", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(_SuiteId, "parts", "The parts of a run hold every suite once; a part that is not a number of a count is refused", _ => Parts()),
                new TestCaseDescriptor(_SuiteId, "reasons", "A failure prints its reason at once and still fails; a pass prints nothing", _ => ReasonsAsync())
            });
        }

        private static Task Parts()
        {
            List<TestSuiteDescriptor> suites = Enumerable.Range(0, 11).Select(i => Suite("S" + i, _ => Task.CompletedTask)).ToList();
            List<string> seen = Enumerable.Range(1, 4).SelectMany(i => TestRunSelection.Part(suites, i + "/4")).Select(s => s.SuiteId).ToList();
            AssertEqual(11, seen.Count, "every suite once");
            AssertEqual(11, seen.Distinct().Count(), "no suite twice");
            foreach (string bad in new[] { "", "2", "0/4", "5/4", "a/4", "1/4/4", "-1/4" })
            {
                bool refused = false;
                try { TestRunSelection.Part(suites, bad); }
                catch (ArgumentException) { refused = true; }
                AssertTrue(refused, "refused: " + bad);
            }

            return Task.CompletedTask;
        }

        private static async Task ReasonsAsync()
        {
            List<string> printed = new List<string>();
            IReadOnlyList<TestSuiteDescriptor> suites = TestRunSelection.WithReasonsAtOnce(new List<TestSuiteDescriptor>
            {
                Suite("Good", _ => Task.CompletedTask),
                Suite("Bad", _ => throw new InvalidOperationException("the reason"))
            }, printed.Add);
            await suites[0].Cases[0].ExecuteAsync(CancellationToken.None).ConfigureAwait(false);
            AssertEqual(0, printed.Count, "a pass prints nothing");
            bool failed = false;
            try { await suites[1].Cases[0].ExecuteAsync(CancellationToken.None).ConfigureAwait(false); }
            catch (InvalidOperationException) { failed = true; }
            AssertTrue(failed, "still fails");
            AssertEqual(1, printed.Count, "printed once");
            AssertContains("FAILED Bad.case: ", printed[0]);
            AssertContains("the reason", printed[0]);
        }

        private static TestSuiteDescriptor Suite(string id, Func<CancellationToken, Task> body)
        {
            return new TestSuiteDescriptor(id, id, new List<TestCaseDescriptor> { new TestCaseDescriptor(id, "case", id, body) });
        }
    }
}
