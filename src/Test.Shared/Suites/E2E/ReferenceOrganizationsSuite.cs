namespace Test.Shared.Suites.E2E
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.Scenarios;
    using Touchstone.Core;

    /// <summary>
    /// The reference organizations of examples/organizations on the scripted captain (AG-10.2, AG-10.5): each one is applied to
    /// an empty Admiral, plays its scenario to the end and trips no guard (R5, R12).
    /// </summary>
    public sealed class ReferenceOrganizationsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ReferenceOrganizations";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            string? missing = TodoApp.SkipReason();
            List<TestCaseDescriptor> cases = OrganizationLibrary.Names().Select(Case).ToList();
            cases.Add(new TestCaseDescriptor(SuiteId, "todo_app_works", "The app that " + TodoApp.Organization + " builds passes its own tests after each piece, starts, and keeps the lists of two people apart",
                TodoApp.CheckAsync, tags: new[] { TestTags.Positive, TestTags.EndToEnd }, skip: missing != null, skipReason: missing));
            return new TestSuiteDescriptor(SuiteId, "Reference organizations on the scripted captain", cases);
        }

        private static TestCaseDescriptor Case(string name)
        {
            return new TestCaseDescriptor(SuiteId, name.Replace('-', '_'), "From an empty Admiral to the end of the scenario of " + name, async token =>
            {
                using ScenarioRunner runner = await ScenarioRunner.StartAsync(name).ConfigureAwait(false);
                await runner.PlayAsync().ConfigureAwait(false);
                if (name == TodoApp.Organization) TodoApp.AssertFinished(runner.Clone("todo-app"));
            }, tags: new[] { TestTags.Positive, TestTags.EndToEnd });
        }
    }
}
