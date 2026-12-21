namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Touchstone.Core;

    /// <summary>
    /// What the console runner does to the suites before a run: takes one part of them, so that a long run can be split
    /// over several machines, and prints why a test failed at once, so that a run that is stopped still says it.
    /// </summary>
    public static class TestRunSelection
    {
        private const int _MaxReasonLength = 4000;

        /// <summary>
        /// Take one part of the suites. The parts of one count hold every suite exactly once.
        /// </summary>
        /// <param name="suites">The suites, in their fixed order.</param>
        /// <param name="part">Which part of how many, such as 2/4.</param>
        /// <returns>The suites of the part.</returns>
        /// <exception cref="ArgumentNullException">Thrown when suites is null.</exception>
        /// <exception cref="ArgumentException">Thrown when part is not a number of a count, such as 2/4.</exception>
        public static IReadOnlyList<TestSuiteDescriptor> Part(IReadOnlyList<TestSuiteDescriptor> suites, string part)
        {
            ArgumentNullException.ThrowIfNull(suites);
            string[] numbers = (part ?? "").Split('/');
            if (numbers.Length != 2
                || !Int32.TryParse(numbers[0], NumberStyles.None, CultureInfo.InvariantCulture, out int index)
                || !Int32.TryParse(numbers[1], NumberStyles.None, CultureInfo.InvariantCulture, out int count)
                || index < 1 || count < index)
                throw new ArgumentException("A part is a number of a count, such as 2/4, and not \"" + part + "\".", nameof(part));
            return suites.Where((suite, position) => position % count == index - 1).ToList();
        }

        /// <summary>
        /// Print the reason of a failure when it happens. The runner prints all of them only at the end.
        /// </summary>
        /// <param name="suites">The suites.</param>
        /// <param name="print">Takes the text of one failure.</param>
        /// <returns>The same suites; a test that fails still fails.</returns>
        /// <exception cref="ArgumentNullException">Thrown when suites or print is null.</exception>
        public static IReadOnlyList<TestSuiteDescriptor> WithReasonsAtOnce(IReadOnlyList<TestSuiteDescriptor> suites, Action<string> print)
        {
            ArgumentNullException.ThrowIfNull(suites);
            ArgumentNullException.ThrowIfNull(print);
            return suites.Select(suite => new TestSuiteDescriptor(suite.SuiteId, suite.DisplayName,
                suite.Cases.Select(test => WithReason(test, print)).ToList(), suite.BeforeSuiteAsync, suite.AfterSuiteAsync)).ToList();
        }

        private static TestCaseDescriptor WithReason(TestCaseDescriptor test, Action<string> print)
        {
            if (test.Skip) return test;
            return new TestCaseDescriptor(test.SuiteId, test.CaseId, test.DisplayName, async (CancellationToken token) =>
            {
                try
                {
                    await test.ExecuteAsync(token).ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    string reason = e.ToString();
                    if (reason.Length > _MaxReasonLength) reason = reason.Substring(0, _MaxReasonLength) + " ...";
                    print("FAILED " + test.SuiteId + "." + test.CaseId + ": " + reason);
                    throw;
                }
            }, test.Tags, test.Skip, test.SkipReason);
        }
    }
}
