namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Runtimes;
    using Touchstone.Core;

    /// <summary>
    /// Keeps the tests from launching a real agent CLI, which runs on the account of whoever runs them and costs money. A launch
    /// of one is refused before it starts, and the case during which it was tried fails, also when the product handled the
    /// refusal. A fake CLI in the temporary folder is no real one. A case that needs a real one says so with <see cref="Allow"/>.
    /// </summary>
    public static class RealHarnessGuard
    {
        private static readonly HashSet<string> _Harnesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "claude", "codex", "gemini", "cursor", "cursor-agent", "agent", "mux", "opencode", "pi", "agy", "antigravity"
        };

        private static readonly ConcurrentQueue<string> _Refused = new ConcurrentQueue<string>();
        private static readonly AsyncLocal<bool> _Allowed = new AsyncLocal<bool>();

        /// <summary>
        /// Refuse real agent CLIs in this process from now on.
        /// </summary>
        public static void Arm()
        {
            HarnessLaunchGuard.BeforeLaunch = Check;
        }

        /// <summary>
        /// Let the current flow launch a real agent CLI. Only for a case that runs when somebody asks for it by name.
        /// </summary>
        public static void Allow()
        {
            _Allowed.Value = true;
        }

        /// <summary>
        /// The launches refused since the last call.
        /// </summary>
        /// <returns>What was refused, oldest first.</returns>
        public static List<string> TakeRefused()
        {
            List<string> refused = new List<string>();
            while (_Refused.TryDequeue(out string? one)) refused.Add(one);
            return refused;
        }

        /// <summary>
        /// The same suite, where each case also fails when a real agent CLI was about to be launched during it.
        /// </summary>
        /// <param name="suite">Suite.</param>
        /// <returns>The guarded suite.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="suite"/> is null.</exception>
        public static TestSuiteDescriptor Guarded(TestSuiteDescriptor suite)
        {
            ArgumentNullException.ThrowIfNull(suite);
            List<TestCaseDescriptor> cases = suite.Cases.Select(c => new TestCaseDescriptor(c.SuiteId, c.CaseId, c.DisplayName, token => RunAsync(c, token), tags: c.Tags, skip: c.Skip, skipReason: c.SkipReason)).ToList();
            return new TestSuiteDescriptor(suite.SuiteId, suite.DisplayName, cases, beforeSuiteAsync: suite.BeforeSuiteAsync, afterSuiteAsync: suite.AfterSuiteAsync);
        }

        private static async Task RunAsync(TestCaseDescriptor testCase, CancellationToken token)
        {
            try
            {
                await testCase.ExecuteAsync(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!_Refused.IsEmpty)
            {
                throw new AssertionException(String.Join(" ", TakeRefused()) + " The case then failed with: " + ex.Message);
            }

            List<string> refused = TakeRefused();
            if (refused.Count > 0) throw new AssertionException(String.Join(" ", refused));
        }

        private static void Check(string command)
        {
            if (_Allowed.Value) return;
            if (!_Harnesses.Contains(Path.GetFileNameWithoutExtension(command))) return;
            string? path = Path.IsPathRooted(command) ? command : HarborRuntimeDetector.ResolveOnPath(command, Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows());
            // One that is not installed cannot run, and several cases check what is said then.
            if (path == null || !File.Exists(path) || Path.GetFullPath(path).StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.Ordinal)) return;
            string message = "A test was about to launch the real agent CLI " + path + ", which is refused: it would run on the account of whoever runs the tests. Put a stub or script in place before the server starts (StubAgentProcesses.InstallOn, ScriptedOrganization.Install), or call RealHarnessGuard.Allow in a case that only runs on request.";
            _Refused.Enqueue(message);
            throw new InvalidOperationException(message);
        }
    }
}
