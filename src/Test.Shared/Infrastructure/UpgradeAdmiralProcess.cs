namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Settings;
    using Armada.Server;

    /// <summary>
    /// The Admiral of this build as a process of its own, for tests that kill it in the middle of an upgrade. Its home, its
    /// data directory and its ports are its own, and every agent command names a program that does not exist.
    /// </summary>
    public sealed class UpgradeAdmiralProcess : IDisposable
    {
        private const int _StartMinutes = 4;

        private readonly Process _Process;
        private readonly StringBuilder _Output = new StringBuilder();
        private readonly TaskCompletionSource<bool> _Ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly int? _KillAtVersion;
        private volatile bool _Killed = false;

        /// <summary>
        /// What the process wrote so far.
        /// </summary>
        public string Output
        {
            get
            {
                lock (_Output) return _Output.ToString();
            }
        }

        private UpgradeAdmiralProcess(Process process, int? killAtVersion)
        {
            _Process = process;
            _KillAtVersion = killAtVersion;
        }

        /// <summary>
        /// Start the Admiral on the settings file of a data directory.
        /// </summary>
        /// <param name="settings">Settings; its ports are chosen here and it is saved to its settings file.</param>
        /// <param name="killAtVersion">Kill the process as soon as it says that it starts this migration, or null to leave it running.</param>
        /// <param name="save">False to start on the settings file as it is.</param>
        /// <returns>The process, ready to serve, or ended when it was to be killed.</returns>
        /// <exception cref="ArgumentNullException">The settings are missing.</exception>
        /// <exception cref="TimeoutException">The Admiral did not get ready, or was never killed although it was to be.</exception>
        public static async Task<UpgradeAdmiralProcess> StartAsync(ArmadaSettings settings, int? killAtVersion = null, bool save = true)
        {
            ArgumentNullException.ThrowIfNull(settings);
            string directory = settings.DataDirectory;
            if (save)
            {
                int[] ports = TestPorts.Reserve(2);
                settings.AdmiralPort = ports[0];
                settings.McpPort = ports[1];
                foreach (AgentSettings agent in settings.Agents) agent.Command = "armada-upgrade-test-no-such-agent";
                await settings.SaveAsync(Path.Combine(directory, "settings.json")).ConfigureAwait(false);
            }

            ProcessStartInfo info = new ProcessStartInfo("dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = directory
            };
            info.ArgumentList.Add("exec");
            info.ArgumentList.Add(typeof(ArmadaServer).Assembly.Location);
            foreach (string name in info.Environment.Keys.Where(k => k.StartsWith("ARMADA_", StringComparison.OrdinalIgnoreCase)).ToList()) info.Environment.Remove(name);
            string home = Path.Combine(directory, "process-home");
            Directory.CreateDirectory(home);
            foreach (string name in new[] { "HOME", "USERPROFILE", "XDG_DATA_HOME", "XDG_CONFIG_HOME", "XDG_CACHE_HOME" }) info.Environment[name] = home;
            info.Environment[Constants.DataDirectoryEnvVar] = directory;

            Process process = new Process { StartInfo = info, EnableRaisingEvents = true };
            UpgradeAdmiralProcess admiral = new UpgradeAdmiralProcess(process, killAtVersion);
            process.OutputDataReceived += (sender, e) => admiral.OnOutput(e.Data);
            process.ErrorDataReceived += (sender, e) => admiral.OnOutput(e.Data);
            if (!process.Start()) throw new InvalidOperationException("The Admiral process did not start.");
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await Task.WhenAny(admiral._Ready.Task, process.WaitForExitAsync(), Task.Delay(TimeSpan.FromMinutes(_StartMinutes))).ConfigureAwait(false);
            if (killAtVersion.HasValue ? admiral._Killed : admiral._Ready.Task.IsCompleted)
            {
                if (killAtVersion.HasValue) await process.WaitForExitAsync().ConfigureAwait(false);
                return admiral;
            }

            string ended = admiral._Ready.Task.IsCompleted ? "It got ready"
                : process.HasExited ? "It exited by itself with code " + process.ExitCode
                : "It was still starting after " + _StartMinutes + " minutes";
            string output = admiral.Output;
            admiral.Dispose();
            throw new TimeoutException((killAtVersion.HasValue
                ? "The Admiral was never killed: it did not print \"" + KillLine(killAtVersion.Value) + "\". "
                : "The Admiral did not get ready. ")
                + ended + ". Output:\n" + output.Substring(Math.Max(0, output.Length - 3000)));
        }

        /// <summary>
        /// Kill the process if it is still running.
        /// </summary>
        public void Dispose()
        {
            try
            {
                if (!_Process.HasExited) _Process.Kill();
                _Process.WaitForExit(10000);
            }
            catch (InvalidOperationException)
            {
            }

            _Process.Dispose();
        }

        private static string KillLine(int version)
        {
            return "applying migration v" + version + ":";
        }

        private void OnOutput(string? line)
        {
            if (line == null) return;
            lock (_Output) _Output.AppendLine(line);
            if (_KillAtVersion.HasValue && !_Killed && line.Contains(KillLine(_KillAtVersion.Value), StringComparison.Ordinal))
            {
                _Process.Kill();
                _Killed = true;
            }

            if (line.Contains("Admiral running on port", StringComparison.Ordinal)) _Ready.TrySetResult(true);
        }
    }
}
