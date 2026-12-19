namespace Test.Shared.Suites.Docs
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// docs/GLOSSARY.md is what its generator writes from the definitions and the catalog of the clients.
    /// </summary>
    public sealed class GlossarySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.Glossary";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Glossary", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "glossary_is_current", "The glossary matches the definitions and the catalog", CurrentAsync, new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static async Task CurrentAsync(CancellationToken token)
        {
            string script = Path.Combine(DashboardSource.RepoRoot(), "scripts", "common", "generate-glossary.py");
            using (Process process = Start(script))
            {
                Task<string> errors = process.StandardError.ReadToEndAsync(token);
                string output = await process.StandardOutput.ReadToEndAsync(token);
                await process.WaitForExitAsync(token);
                AssertEqual(0, process.ExitCode, (output + await errors).Trim());
            }
        }

        private static Process Start(string script)
        {
            try
            {
                return StartWith("python3", script);
            }
            catch (Win32Exception)
            {
                // Windows installs it as python.
                return StartWith("python", script);
            }
        }

        private static Process StartWith(string python, string script)
        {
            ProcessStartInfo start = new ProcessStartInfo(python) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            start.ArgumentList.Add(script);
            start.ArgumentList.Add("--check");
            return Process.Start(start) ?? throw new InvalidOperationException(python + " did not start");
        }

        #endregion
    }
}
