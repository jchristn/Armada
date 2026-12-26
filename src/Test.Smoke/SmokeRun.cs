namespace Test.Smoke
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.IO.Pipes;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;

    /// <summary>
    /// Runs the smoke suites in several processes at once. Each worker takes the next unit when it is done with one. Processes, not
    /// threads, because suites change process-wide state such as environment variables.
    /// </summary>
    internal sealed class SmokeRun
    {
        private const int _MaxWorkers = 6;
        private const int _TailLines = 60;

        // Slowest first, from a timed run on 2026-12-26. A name that is gone or missing here costs time only.
        private static readonly IReadOnlyList<KeyValuePair<string, int>> _SlowFirst = new List<KeyValuePair<string, int>>
        {
            new KeyValuePair<string, int>("E2E.CompleteLandingEvidence", 6),
            new KeyValuePair<string, int>("Services.LandingConflict", 4),
            new KeyValuePair<string, int>("Services.HelmRemoteTarget", 1),
            new KeyValuePair<string, int>("Services.MultiRuntimeFlow", 1),
            new KeyValuePair<string, int>("Services.LandingPaths", 1),
            new KeyValuePair<string, int>("Services.MissionPrompt", 1),
            new KeyValuePair<string, int>("Services.MergeQueue", 1),
            new KeyValuePair<string, int>("E2E.Mission", 1),
            new KeyValuePair<string, int>("Services.CaptainRouting", 1),
            new KeyValuePair<string, int>("Database.MigrationHygiene", 1),
            new KeyValuePair<string, int>("Services.CapabilityRouting", 1),
            new KeyValuePair<string, int>("Services.NoOpCompletion", 1),
            new KeyValuePair<string, int>("Services.AskWorkTracker", 1)
        };

        private readonly ConcurrentQueue<TestUnit> _Queue;
        private readonly ConcurrentQueue<string> _Failures = new ConcurrentQueue<string>();
        private readonly ConcurrentDictionary<string, SmokeResult> _Results = new ConcurrentDictionary<string, SmokeResult>();
        private readonly int _Units;
        private readonly int _Cases;

        internal SmokeRun(IReadOnlyList<TestSuiteDescriptor> suites)
        {
            List<TestUnit> units = TestUnitPlan.Build(suites, _SlowFirst);
            _Queue = new ConcurrentQueue<TestUnit>(units);
            _Units = units.Count;
            _Cases = suites.Sum(s => s.Cases.Count);
        }

        /// <summary>
        /// Run every suite.
        /// </summary>
        /// <returns>One line about the run.</returns>
        /// <exception cref="InvalidOperationException">Thrown when a case failed, a worker ended early, or something did not run.</exception>
        internal async Task<string> RunAsync()
        {
            Stopwatch watch = Stopwatch.StartNew();
            int workers = Math.Min(Workers(), Math.Max(1, _Units));
            await Task.WhenAll(Enumerable.Range(1, workers).Select(WorkAsync)).ConfigureAwait(false);
            int cases = _Results.Values.Sum(r => r.Cases);
            if (_Failures.IsEmpty && (_Results.Count != _Units || cases != _Cases))
                _Failures.Enqueue("Only " + _Results.Count + " of " + _Units + " units and " + cases + " of " + _Cases + " cases ran.");
            string summary = "Smoke: " + cases + " of " + _Cases + " cases, " + workers + " workers, " + (watch.ElapsedMilliseconds / 1000) + " s. Slowest: "
                + String.Join(", ", _Results.OrderByDescending(r => r.Value.DurationMs).Take(5).Select(r => r.Key + " " + (r.Value.DurationMs / 1000) + " s"));
            if (!_Failures.IsEmpty) throw new InvalidOperationException(summary + Environment.NewLine + String.Join(Environment.NewLine, _Failures));
            return summary;
        }

        private static int Workers()
        {
            if (Int32.TryParse(Environment.GetEnvironmentVariable("ARMADA_SMOKE_WORKERS"), out int asked) && asked > 0) return asked;
            return Math.Clamp(Environment.ProcessorCount / 2, 1, _MaxWorkers);
        }

        private async Task WorkAsync(int number)
        {
            // Short: on macOS and Linux the name is part of a socket path, which has little room.
            string name = "smk" + Guid.NewGuid().ToString("N").Substring(0, 12);
            ConcurrentQueue<string> tail = new ConcurrentQueue<string>();
            TestUnit? unit = null;
            using NamedPipeServerStream pipe = new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
            using Process process = new Process { StartInfo = Start(name) };
            process.OutputDataReceived += (_, e) => Keep(tail, e.Data);
            process.ErrorDataReceived += (_, e) => Keep(tail, e.Data);
            try
            {
                process.Start();
                process.StandardInput.Close();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                using (CancellationTokenSource patience = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
                    await pipe.WaitForConnectionAsync(patience.Token).ConfigureAwait(false);
                using StreamReader reader = new StreamReader(pipe, leaveOpen: true);
                using StreamWriter writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
                while (_Queue.TryDequeue(out unit))
                {
                    await writer.WriteLineAsync(JsonSerializer.Serialize(unit)).ConfigureAwait(false);
                    string line = await reader.ReadLineAsync().ConfigureAwait(false) ?? throw new IOException("The worker process ended.");
                    SmokeResult result = JsonSerializer.Deserialize<SmokeResult>(line)!;
                    _Results[unit.ToString()] = result;
                    if (result.ExitCode != 0)
                        _Failures.Enqueue(unit + " failed." + Environment.NewLine + String.Join(Environment.NewLine, result.Reasons.Count > 0 ? result.Reasons : tail.ToList()));
                }
            }
            catch (Exception e)
            {
                _Failures.Enqueue("Worker " + number + " stopped at " + (unit?.ToString() ?? "its start") + ": " + e.Message + Environment.NewLine + String.Join(Environment.NewLine, tail));
            }
            finally
            {
                pipe.Dispose();
                await EndAsync(process).ConfigureAwait(false);
            }
        }

        private static ProcessStartInfo Start(string pipeName)
        {
            ProcessStartInfo start = new ProcessStartInfo
            {
                FileName = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
                WorkingDirectory = Environment.CurrentDirectory,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
            };
            start.ArgumentList.Add(typeof(SmokeRun).Assembly.Location);
            start.ArgumentList.Add("--worker");
            start.ArgumentList.Add(pipeName);
            return start;
        }

        private static async Task EndAsync(Process process)
        {
            try
            {
                using CancellationTokenSource patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await process.WaitForExitAsync(patience.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                process.Kill(true);
            }
            catch (InvalidOperationException)
            {
                // It never started, and the run says so already.
            }
        }

        private static void Keep(ConcurrentQueue<string> tail, string? line)
        {
            if (line == null) return;
            tail.Enqueue(line);
            while (tail.Count > _TailLines) tail.TryDequeue(out _);
        }
    }
}
