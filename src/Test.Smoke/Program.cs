namespace Test.Smoke
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.IO.Pipes;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Touchstone.Cli;
    using Touchstone.Core;

    /// <summary>
    /// A smoke worker process. It runs the units that <see cref="SmokeRun"/> sends it over a pipe, one at a time, and ends when
    /// the pipe does, so that no worker outlives a run that was stopped.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Entry point.
        /// </summary>
        /// <param name="args">The word --worker and the name of the pipe.</param>
        /// <returns>0 when the run ended, 2 when the arguments are wrong.</returns>
        public static async Task<int> Main(string[] args)
        {
            if (args.Length != 2 || args[0] != "--worker")
            {
                Console.Error.WriteLine("Run the smoke tests with: dotnet test src/Test.Smoke/Test.Smoke.csproj -c Release -f net10.0");
                return 2;
            }

            IReadOnlyList<TestSuiteDescriptor> suites = SmokeSuites.All;
            using NamedPipeClientStream pipe = new NamedPipeClientStream(".", args[1], PipeDirection.InOut, PipeOptions.Asynchronous);
            await pipe.ConnectAsync(30000).ConfigureAwait(false);
            using StreamReader reader = new StreamReader(pipe, leaveOpen: true);
            using StreamWriter writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
            string? line = await reader.ReadLineAsync().ConfigureAwait(false);
            while (line != null)
            {
                Task<string?> next = reader.ReadLineAsync();
                Task<SmokeResult> work = RunAsync(suites, JsonSerializer.Deserialize<TestUnit>(line)!);
                // The next unit is sent only after this result, so a line that ends first means that the run is gone.
                if (await Task.WhenAny(work, next).ConfigureAwait(false) == next) Environment.Exit(3);
                await writer.WriteLineAsync(JsonSerializer.Serialize(await work.ConfigureAwait(false))).ConfigureAwait(false);
                line = await next.ConfigureAwait(false);
            }

            // Something a test left running must not keep the process.
            Environment.Exit(0);
            return 0;
        }

        private static async Task<SmokeResult> RunAsync(IReadOnlyList<TestSuiteDescriptor> suites, TestUnit unit)
        {
            await Task.Yield();
            SmokeResult result = new SmokeResult();
            Stopwatch watch = Stopwatch.StartNew();
            try
            {
                TestSuiteDescriptor suite = TestUnitPlan.Resolve(suites, unit);
                result.Cases = suite.Cases.Count;
                IReadOnlyList<TestSuiteDescriptor> watched = TestRunSelection.WithReasonsAtOnce(new List<TestSuiteDescriptor> { suite }, reason =>
                {
                    lock (result.Reasons) result.Reasons.Add(reason);
                });
                result.ExitCode = await ConsoleRunner.RunAsync(watched).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                result.ExitCode = -1;
                lock (result.Reasons) result.Reasons.Add(e.ToString());
            }

            result.DurationMs = watch.ElapsedMilliseconds;
            return result;
        }
    }
}
