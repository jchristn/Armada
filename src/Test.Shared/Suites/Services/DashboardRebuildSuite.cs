namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The in-app rebuild installs the dashboard's packages when the checkout's lock file is newer than the last install.
    /// </summary>
    public sealed class DashboardRebuildSuite : IArmadaTestSuite
    {
        private const string _Suite = "Services.DashboardRebuild";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            TestCaseDescriptor install = new TestCaseDescriptor(
                suiteId: _Suite,
                caseId: "packages_are_installed_when_stale",
                displayName: "A missing or outdated install asks for npm ci, and a current one does not",
                executeAsync: (CancellationToken ct) =>
                {
                    string directory = Path.Combine(Path.GetTempPath(), "armada-rebuild-" + Guid.NewGuid().ToString("N"));
                    try
                    {
                        Directory.CreateDirectory(Path.Combine(directory, "node_modules"));
                        string wanted = Path.Combine(directory, "package-lock.json");
                        string installed = Path.Combine(directory, "node_modules", ".package-lock.json");
                        File.WriteAllText(wanted, "{}");
                        AssertTrue(ServerRebuildService.NeedsPackageInstall(directory), "never installed");
                        File.WriteAllText(installed, "{}");
                        File.SetLastWriteTimeUtc(wanted, DateTime.UtcNow.AddHours(-1));
                        AssertFalse(ServerRebuildService.NeedsPackageInstall(directory), "installed after the lock file changed");
                        File.SetLastWriteTimeUtc(wanted, DateTime.UtcNow.AddHours(1));
                        AssertTrue(ServerRebuildService.NeedsPackageInstall(directory), "the lock file changed since");
                    }
                    finally
                    {
                        Directory.Delete(directory, true);
                    }

                    return Task.CompletedTask;
                },
                tags: new List<string> { TestTags.Positive });
            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Dashboard rebuild", cases: new List<TestCaseDescriptor> { install });
        }
    }
}
