namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Helm.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Runs the CLI of this build as a child process, for what cannot run in the test process: another home directory, or
    /// standard input.
    /// </summary>
    public static class HelmChild
    {
        /// <summary>
        /// A start of the CLI that takes the test sandbox's data directory and credential store, and no target of the machine.
        /// </summary>
        /// <param name="args">Arguments.</param>
        /// <returns>The start info.</returns>
        public static ProcessStartInfo StartInfo(params string[] args)
        {
            string helmDll = typeof(Armada.Helm.Commands.McpStdioCommand).Assembly.Location;
            string runtimeConfig = Path.ChangeExtension(helmDll, ".runtimeconfig.json");
            AssertTrue(File.Exists(runtimeConfig), "Armada.Helm runtimeconfig beside the test host's Armada.Helm.dll: " + runtimeConfig);
            ProcessStartInfo info = new ProcessStartInfo(Dotnet())
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                StandardOutputEncoding = new UTF8Encoding(false),
                WorkingDirectory = TestTemp.NewDirectory("helm-child")
            };
            info.ArgumentList.Add(helmDll);
            foreach (string arg in args) info.ArgumentList.Add(arg);
            foreach (string name in new[] { AdmiralTargetResolver.ServerUrlEnvironmentVariable, AdmiralTargetResolver.LegacyServerUrlEnvironmentVariable, AdmiralTargetResolver.TokenEnvironmentVariable, McpBridgeCredential.RunTokenVariable, McpBridgeCredential.RunUrlVariable })
                info.Environment.Remove(name);
            return info;
        }

        /// <summary>
        /// Run the CLI with a home directory, project directory and executable search path of its own, so that no harness
        /// configuration of this machine is read or written.
        /// </summary>
        /// <param name="home">Home directory.</param>
        /// <param name="project">Working directory.</param>
        /// <param name="bin">The only directory on PATH beside the system's own.</param>
        /// <param name="args">Arguments.</param>
        /// <returns>The run.</returns>
        /// <exception cref="PlatformNotSupportedException">On Windows, where the home directory does not follow the environment.</exception>
        public static async Task<HelmCliRun> RunAtHomeAsync(string home, string project, string bin, params string[] args)
        {
            if (OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("The home directory cannot be replaced for a child process on Windows.");
            ProcessStartInfo info = StartInfo(args);
            info.RedirectStandardInput = true;
            info.WorkingDirectory = project;
            info.Environment["HOME"] = home;
            info.Environment["PATH"] = bin + ":/usr/bin:/bin";
            info.Environment["NO_COLOR"] = "1";
            foreach (string name in new[] { "MUX_CONFIG_DIR", "PI_CODING_AGENT_DIR", "CODEX_HOME", "CLAUDE_CONFIG_DIR", "XDG_CONFIG_HOME", "GEMINI_CLI_HOME" }) info.Environment.Remove(name);
            using Process process = Process.Start(info) ?? throw new InvalidOperationException("could not start the CLI");
            process.StandardInput.Close();
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync().ConfigureAwait(false);
            return new HelmCliRun { ExitCode = process.ExitCode, StandardOutput = await output.ConfigureAwait(false), StandardError = await error.ConfigureAwait(false) };
        }

        private static string Dotnet()
        {
            string? host = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
            if (!String.IsNullOrEmpty(host) && File.Exists(host)) return host;
            foreach (string directory in (Environment.GetEnvironmentVariable("PATH") ?? String.Empty).Split(Path.PathSeparator))
            {
                string candidate = Path.Combine(directory, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
                if (directory.Length > 0 && File.Exists(candidate)) return candidate;
            }

            return "dotnet";
        }
    }
}
