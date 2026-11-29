namespace Test.Shared.Suites.Docs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// CAPTAIN_ROUTING.md describes the captain target pickers that ship (UT-16): it names the picker on every surface
    /// and no longer says they are still being built.
    /// </summary>
    public sealed class CaptainRoutingDocSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.CaptainRouting";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(new TestCaseDescriptor(SuiteId, "pickers_described_on_every_surface", "UT-16: the Strict section describes the target pickers on every surface, not pickers still being built", (CancellationToken ct) =>
            {
                string text = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs", "CAPTAIN_ROUTING.md"));
                AssertFalse(text.Contains("still being built", StringComparison.OrdinalIgnoreCase), "CAPTAIN_ROUTING.md says the pickers are still being built");
                AssertFalse(text.Contains("until they ship", StringComparison.OrdinalIgnoreCase), "CAPTAIN_ROUTING.md says the pickers have not shipped");
                foreach (string surface in new[] { "| Dashboard |", "| Mobile |", "| TUI |", "| VS Code |", "| Helm CLI |" })
                    AssertContains(surface, text, "the picker table names " + surface.Trim('|', ' '));
                AssertContains("--no-strict", text, "the CLI's way to ask for a preference");
                return Task.CompletedTask;
            }, new List<string> { TestTags.Positive }));

            return new TestSuiteDescriptor(SuiteId, "CAPTAIN_ROUTING.md", cases);
        }

        #endregion
    }
}
