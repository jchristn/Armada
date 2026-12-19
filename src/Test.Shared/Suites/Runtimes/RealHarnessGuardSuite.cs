namespace Test.Shared.Suites.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Runtimes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// No test launches a real agent CLI unless it asks to. The "real" one here is a file outside the temporary folder that only
    /// carries the name.
    /// </summary>
    public sealed class RealHarnessGuardSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Runtimes.RealHarnessGuard";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Real agent CLIs stay out of the tests", new List<TestCaseDescriptor>
            {
                Case("refused", "A launch of a real CLI is refused before it starts, and fails the case that handled the refusal", TestTags.Negative, RefusedAsync),
                Case("opt_in", "A case that asks for it may launch one, and the next case may not", TestTags.Positive, OptInAsync),
                Case("fakes", "A fake CLI in the temporary folder and a stub command are launched", TestTags.Positive, FakesAsync)
            });
        }

        private static async Task RefusedAsync(string named)
        {
            string? said = null;
            TestCaseDescriptor swallows = Inner(async () =>
            {
                try { await LaunchAsync(named).ConfigureAwait(false); }
                catch (InvalidOperationException ex) { said = ex.Message; }
            });
            AssertionException failed = await FailsAsync(swallows).ConfigureAwait(false);
            AssertContains(named, said!, "it names the command");
            AssertContains("real agent CLI", failed.Message);
            AssertContains("RealHarnessGuard.Allow", failed.Message, "and says what to do");
            AssertEqual(0, RealHarnessGuard.TakeRefused().Count, "one case does not fail for another");

            failed = await FailsAsync(Inner(() => { HarnessLaunchGuard.Check(named); return Task.CompletedTask; })).ConfigureAwait(false);
            AssertContains("real agent CLI", failed.Message, "also when the case let it through");
        }

        private static async Task OptInAsync(string named)
        {
            bool checkedIt = false;
            await Guarded(Inner(() => { RealHarnessGuard.Allow(); HarnessLaunchGuard.Check(named); checkedIt = true; return Task.CompletedTask; })).ConfigureAwait(false);
            AssertTrue(checkedIt, "allowed");
            await FailsAsync(Inner(() => { HarnessLaunchGuard.Check(named); return Task.CompletedTask; })).ConfigureAwait(false);
        }

        private static Task FakesAsync(string named)
        {
            string fake = Path.Combine(TestTemp.NewDirectory("fake-cli"), "claude");
            File.WriteAllText(fake, "#!/bin/sh\n");
            HarnessLaunchGuard.Check(fake);
            HarnessLaunchGuard.Check("sleep");
            AssertEqual(0, RealHarnessGuard.TakeRefused().Count);
            return Task.CompletedTask;
        }

        private static async Task LaunchAsync(string executable)
        {
            ClaudeCodeRuntime runtime = new ClaudeCodeRuntime(new LoggingModule { Settings = { EnableConsole = false } }) { ExecutablePath = executable };
            await runtime.StartAsync(TestTemp.NewDirectory("guard"), "Say hello.").ConfigureAwait(false);
        }

        private static TestCaseDescriptor Inner(Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, "inner", "inner", _ => body());
        }

        private static Task Guarded(TestCaseDescriptor inner)
        {
            return RealHarnessGuard.Guarded(new TestSuiteDescriptor(SuiteId, "inner", new List<TestCaseDescriptor> { inner })).Cases.Single().ExecuteAsync(CancellationToken.None);
        }

        private static async Task<AssertionException> FailsAsync(TestCaseDescriptor inner)
        {
            try { await Guarded(inner).ConfigureAwait(false); }
            catch (AssertionException ex) { return ex; }
            throw new AssertionException("the case passed although a real agent CLI was about to be launched");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<string, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, async _ =>
            {
                string directory = Path.Combine(AppContext.BaseDirectory, "real-harness-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(directory);
                try
                {
                    string named = Path.Combine(directory, "claude");
                    File.WriteAllText(named, "#!/bin/sh\nexit 0\n");
                    await body(named).ConfigureAwait(false);
                }
                finally
                {
                    Directory.Delete(directory, true);
                }
            }, tags: new List<string> { tag });
        }
    }
}
