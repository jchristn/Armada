namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Touchstone.Core;

    /// <summary>
    /// Divides suites into units for several test processes. The units of a plan hold every case of every suite exactly once.
    /// </summary>
    public static class TestUnitPlan
    {
        /// <summary>
        /// Divide the suites. The slow ones come first, so that none of them starts when the others are done.
        /// </summary>
        /// <param name="suites">The suites.</param>
        /// <param name="slowFirst">Slow suites in the order they start, with the number of parts each is run in. Only a suite whose cases do not build on each other may have more than one.</param>
        /// <returns>The units in the order they start.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<TestUnit> Build(IReadOnlyList<TestSuiteDescriptor> suites, IReadOnlyList<KeyValuePair<string, int>> slowFirst)
        {
            ArgumentNullException.ThrowIfNull(suites);
            ArgumentNullException.ThrowIfNull(slowFirst);
            List<TestUnit> units = new List<TestUnit>();
            HashSet<string> placed = new HashSet<string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> slow in slowFirst)
            {
                if (!suites.Any(s => s.SuiteId == slow.Key) || !placed.Add(slow.Key)) continue;
                int parts = Math.Max(1, slow.Value);
                for (int part = 1; part <= parts; part++) units.Add(new TestUnit { SuiteId = slow.Key, Part = part, Parts = parts });
            }

            foreach (TestSuiteDescriptor suite in suites)
                if (placed.Add(suite.SuiteId)) units.Add(new TestUnit { SuiteId = suite.SuiteId });
            return units;
        }

        /// <summary>
        /// The suite a unit runs, with only the cases of its part.
        /// </summary>
        /// <param name="suites">The suites the plan was built from.</param>
        /// <param name="unit">The unit.</param>
        /// <returns>The suite to run.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no suite, or more than one, has the unit's id.</exception>
        public static TestSuiteDescriptor Resolve(IReadOnlyList<TestSuiteDescriptor> suites, TestUnit unit)
        {
            ArgumentNullException.ThrowIfNull(suites);
            ArgumentNullException.ThrowIfNull(unit);
            TestSuiteDescriptor suite = suites.Single(s => s.SuiteId == unit.SuiteId);
            if (unit.Parts == 1) return suite;
            return new TestSuiteDescriptor(suite.SuiteId, suite.DisplayName,
                suite.Cases.Where((test, position) => position % unit.Parts == unit.Part - 1).ToList(), suite.BeforeSuiteAsync, suite.AfterSuiteAsync);
        }
    }
}
