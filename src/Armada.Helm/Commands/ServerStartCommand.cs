namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Net.Http;
    using System.Runtime.InteropServices;
    using System.Runtime.Versioning;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Start the Admiral server.
    /// </summary>
    [Description("Start the Admiral server")]
    public class ServerStartCommand : BaseCommand<ServerStartSettings>
    {
        /// <inheritdoc />
        protected override LocalOnlyCommandInfo? LocalOnly
        {
            get { return new LocalOnlyCommandInfo("server start", "it starts an Admiral process on this machine; start a remote Admiral on its own host"); }
        }

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ServerStartSettings settings, CancellationToken cancellationToken)
        {
            RequireTarget();

            Program.WriteBanner();
            AnsiConsole.MarkupLine("[bold dodgerblue1]Admiral Server[/]");
            AnsiConsole.WriteLine();

            // Check if already running (bypass EnsureServerAsync: just probe directly)
            try
            {
                using HttpClient probeClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
                HttpResponseMessage probeResp = await probeClient.GetAsync(GetBaseUrl() + "/api/v1/status/health", cancellationToken).ConfigureAwait(false);
                if (probeResp.IsSuccessStatusCode)
                {
                    AnsiConsole.MarkupLine("[gold1]Admiral server is already running![/]");
                    return 0;
                }
            }
            catch
            {
                // Not running: proceed to start
            }

            // Find the server: an installed one first (next to the CLI, in the tool store, or armada-server on the
            // PATH), then a development build from source.
            ServerLaunchTarget? target = ServerLaunchTarget.FindInstalled(
                Path.GetDirectoryName(Environment.ProcessPath),
                AppContext.BaseDirectory,
                Environment.GetEnvironmentVariable("PATH"),
                RuntimeInformation.IsOSPlatform(OSPlatform.Windows));
            if (target == null)
            {
                string? builtExe = FindServerExe();
                if (builtExe != null) target = ServerLaunchTarget.ForExecutable(builtExe);
            }

            if (target == null)
            {
                HelmConsole.Error.MarkupLine("[red]Admiral server executable not found.[/]");
                AnsiConsole.MarkupLine("[dim]Looked for Armada.Server next to the CLI, armada-server on the PATH, and common source locations.[/]");
                return 1;
            }

            string serverExe = target.ServerPath;
            AnsiConsole.MarkupLine($"[dim]  Server:     {Markup.Escape(serverExe)}[/]");

            // Build and deploy the React dashboard if source is available
            BuildAndDeployDashboard(serverExe);

            // Launch the server executable. Disposing the handle releases it and does not stop the server.
            ProcessStartInfo startInfo = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? new ProcessStartInfo
                {
                    FileName = target.FileName,
                    Arguments = target.JoinArguments(),
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Minimized
                }
                : BuildUnixServerStartInfo(target);

            using (Process process = new Process { StartInfo = startInfo })
            {
                bool started = process.Start();
                if (!started)
                {
                    HelmConsole.Error.MarkupLine("[red]Failed to start server process.[/]");
                    return 1;
                }

                string baseUrl = GetBaseUrl();
                AnsiConsole.MarkupLine($"[green]Admiral server starting...[/] (PID: {process.Id})");
                AnsiConsole.MarkupLine($"[dim]  REST API:   {baseUrl}[/]");
                AnsiConsole.MarkupLine($"[dim]  WebSocket:  ws://localhost:{GetSettings().AdmiralPort}/ws[/]");
                AnsiConsole.MarkupLine($"[dim]  Dashboard:  {baseUrl}/dashboard[/]");
                AnsiConsole.MarkupLine($"[dim]  MCP:        http://localhost:{GetSettings().McpPort}[/]");

                using HttpClient pollClient = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
                ServerStartResultEnum result = await WaitForStartAsync(
                    () => process.HasExited,
                    async token => (await pollClient.GetAsync(baseUrl + "/api/v1/status/health", token).ConfigureAwait(false)).IsSuccessStatusCode,
                    30,
                    TimeSpan.FromSeconds(1),
                    cancellationToken).ConfigureAwait(false);

                if (result == ServerStartResultEnum.Exited)
                {
                    HelmConsole.Error.MarkupLine($"[red]Server process exited with code {process.ExitCode}.[/] Its log is in " + Markup.Escape(GetSettings().LogDirectory) + ".");
                    return 1;
                }

                if (result == ServerStartResultEnum.Ready)
                {
                    AnsiConsole.WriteLine();
                    AnsiConsole.MarkupLine("[green]Admiral server is running![/]");
                    string notice = Path.Combine(GetSettings().DataDirectory, FirstCredentialService.NoticeFileName);
                    if (File.Exists(notice))
                    {
                        AnsiConsole.WriteLine();
                        AnsiConsole.MarkupLine("Nobody has signed in yet. What to sign in with is in");
                        Console.WriteLine("  " + notice);
                        AnsiConsole.MarkupLine("Then run [green]armada login[/] or open the dashboard.");
                    }
                }
                else
                    AnsiConsole.MarkupLine("[gold1]Server is still starting. Check [green]armada server status[/] in a few seconds.[/]");

                return 0;
            }
        }

        /// <summary>
        /// Wait until the started server answers, ends, or uses up its probes.
        /// </summary>
        /// <param name="hasExited">True when the server process ended.</param>
        /// <param name="isUp">Health probe; a failed request counts as no answer yet.</param>
        /// <param name="probes">How many probes to make.</param>
        /// <param name="interval">Delay before each probe.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The outcome.</returns>
        internal static async Task<ServerStartResultEnum> WaitForStartAsync(Func<bool> hasExited, Func<CancellationToken, Task<bool>> isUp, int probes, TimeSpan interval, CancellationToken token = default)
        {
            for (int i = 0; i < probes; i++)
            {
                await Task.Delay(interval, token).ConfigureAwait(false);
                if (hasExited()) return ServerStartResultEnum.Exited;
                try
                {
                    if (await isUp(token).ConfigureAwait(false)) return ServerStartResultEnum.Ready;
                }
                catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !token.IsCancellationRequested))
                {
                }
            }

            return hasExited() ? ServerStartResultEnum.Exited : ServerStartResultEnum.StillStarting;
        }

        /// <summary>
        /// Start information for the Admiral on Unix. The server writes its own log and outlives this command, so its
        /// standard streams go to /dev/null instead of unread pipes. The shell replaces itself, so the process is the
        /// server. Arguments are passed as separate values, not through the shell string.
        /// </summary>
        /// <param name="target">Resolved server launch.</param>
        /// <returns>The start information.</returns>
        private static ProcessStartInfo BuildUnixServerStartInfo(ServerLaunchTarget target)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "/bin/sh",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.ArgumentList.Add("-c");
            startInfo.ArgumentList.Add("exec \"$0\" \"$@\" </dev/null >/dev/null 2>&1");
            startInfo.ArgumentList.Add(target.FileName);
            foreach (string argument in target.Arguments) startInfo.ArgumentList.Add(argument);
            return startInfo;
        }

        /// <summary>
        /// Find a development build of the Admiral server: build the source project and return the built
        /// executable path. Installed servers are found first by <see cref="ServerLaunchTarget.FindInstalled"/>.
        /// </summary>
        private string? FindServerExe()
        {
            // Platform-aware executable name
            string exeName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? "Armada.Server.exe"
                : "Armada.Server";

            // Dev: find and build the source project
            string? projectDir = FindServerProject();
            if (projectDir == null) return null;

            string targetFramework = GetCliTargetFramework();
            string builtExe = Path.GetFullPath(Path.Combine(projectDir, "bin", "Debug", targetFramework, exeName));

            // If the exe exists and is locked by a recently-stopped server, wait for it to be released
            if (File.Exists(builtExe))
            {
                for (int attempt = 0; attempt < 10; attempt++)
                {
                    try
                    {
                        using FileStream probe = new FileStream(builtExe, FileMode.Open, FileAccess.Write, FileShare.None);
                        break; // File is unlocked
                    }
                    catch (IOException)
                    {
                        if (attempt == 0)
                            AnsiConsole.MarkupLine("[dim]Waiting for previous server process to release...[/]");
                        Thread.Sleep(1000);
                    }
                }
            }

            AnsiConsole.MarkupLine($"[dim]Building server from {Markup.Escape(projectDir)}...[/]");

            // Build the server project. Retry once without -q if the first attempt fails
            // (incremental build can fail with "Question build" on first run after code changes).
            for (int buildAttempt = 0; buildAttempt < 2; buildAttempt++)
            {
                ProcessStartInfo buildInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                buildInfo.ArgumentList.Add("build");
                buildInfo.ArgumentList.Add(projectDir);
                buildInfo.ArgumentList.Add("--framework");
                buildInfo.ArgumentList.Add(targetFramework);
                buildInfo.ArgumentList.Add("-p:TargetFramework=" + targetFramework);
                buildInfo.ArgumentList.Add("-p:TargetFrameworks=" + targetFramework);
                if (buildAttempt == 0)
                    buildInfo.ArgumentList.Add("-q");

                using (Process buildProcess = new Process { StartInfo = buildInfo })
                {
                    buildProcess.Start();
                    string buildStderr = ReadStandardError(buildProcess);

                    if (buildProcess.ExitCode == 0)
                        break;

                    if (buildAttempt == 0)
                    {
                        AnsiConsole.MarkupLine("[dim]Retrying build...[/]");
                        continue;
                    }

                    HelmConsole.Error.MarkupLine("[red]Server build failed.[/]");
                    if (!string.IsNullOrEmpty(buildStderr))
                        AnsiConsole.MarkupLine($"[dim]{Markup.Escape(buildStderr.Trim())}[/]");
                    return null;
                }
            }

            return File.Exists(builtExe) ? builtExe : null;
        }

        /// <summary>
        /// Find the Armada.Server source project directory.
        /// Searches relative to CWD, walks up the directory tree, and checks
        /// next to the CLI assembly to handle global-tool and dev scenarios.
        /// </summary>
        private string? FindServerProject()
        {
            // 1. Relative candidates from CWD (covers common dev layouts)
            string[] relativeCandidates = new[]
            {
                "src/Armada.Server",
                "Armada.Server",
                Path.Combine("..", "Armada.Server"),
                Path.Combine("..", "src", "Armada.Server")
            };

            foreach (string candidate in relativeCandidates)
            {
                string csproj = Path.Combine(candidate, "Armada.Server.csproj");
                if (File.Exists(csproj)) return Path.GetFullPath(candidate);
            }

            // 2. Walk up from CWD looking for Armada.Server.csproj
            try
            {
                DirectoryInfo? dir = new DirectoryInfo(Directory.GetCurrentDirectory());
                while (dir != null)
                {
                    string serverDir = Path.Combine(dir.FullName, "src", "Armada.Server");
                    if (File.Exists(Path.Combine(serverDir, "Armada.Server.csproj")))
                        return serverDir;

                    serverDir = Path.Combine(dir.FullName, "Armada.Server");
                    if (File.Exists(Path.Combine(serverDir, "Armada.Server.csproj")))
                        return serverDir;

                    dir = dir.Parent;
                }
            }
            catch { }

            // 3. Check relative to the CLI assembly location (global tool scenario)
            try
            {
                string? asmDir = Path.GetDirectoryName(typeof(ServerStartCommand).Assembly.Location);
                if (!string.IsNullOrEmpty(asmDir))
                {
                    DirectoryInfo? dir = new DirectoryInfo(asmDir);
                    while (dir != null)
                    {
                        string serverDir = Path.Combine(dir.FullName, "src", "Armada.Server");
                        if (File.Exists(Path.Combine(serverDir, "Armada.Server.csproj")))
                            return serverDir;
                        dir = dir.Parent;
                    }
                }
            }
            catch { }

            return null;
        }

        private static string GetCliTargetFramework()
        {
            try
            {
                string? frameworkName = typeof(ServerStartCommand).Assembly
                    .GetCustomAttributes(typeof(TargetFrameworkAttribute), inherit: false)
                    .OfType<TargetFrameworkAttribute>()
                    .FirstOrDefault()?
                    .FrameworkName;

                if (!String.IsNullOrWhiteSpace(frameworkName))
                {
                    FrameworkName parsed = new FrameworkName(frameworkName);
                    if (String.Equals(parsed.Identifier, ".NETCoreApp", StringComparison.OrdinalIgnoreCase))
                        return $"net{parsed.Version.Major}.{parsed.Version.Minor}";
                }
            }
            catch
            {
            }

            return "net10.0";
        }

        /// <summary>
        /// Build the React dashboard and deploy it to the data directory.
        /// </summary>
        private void BuildAndDeployDashboard(string serverExe)
        {
            // Find the dashboard source relative to the server project
            string? dashboardDir = FindDashboardProject(serverExe);
            if (dashboardDir == null) return;

            string distDir = Path.Combine(dashboardDir, "dist");
            string targetDir = Path.Combine(Constants.DefaultDataDirectory, "dashboard");
            bool hasExistingDist = Directory.Exists(distDir)
                && File.Exists(Path.Combine(distDir, "index.html"));
            bool hasExistingDeployedDashboard = Directory.Exists(targetDir)
                && File.Exists(Path.Combine(targetDir, "index.html"));

            // Check if dashboard needs rebuilding
            bool needsBuild = !hasExistingDist;

            if (!needsBuild)
            {
                // Check if source is newer than dist
                try
                {
                    DateTime srcMtime = Directory.GetFiles(Path.Combine(dashboardDir, "src"), "*", SearchOption.AllDirectories)
                        .Select(f => File.GetLastWriteTimeUtc(f))
                        .DefaultIfEmpty(DateTime.MinValue)
                        .Max();
                    DateTime distMtime = File.GetLastWriteTimeUtc(Path.Combine(distDir, "index.html"));
                    if (srcMtime > distMtime) needsBuild = true;
                }
                catch
                {
                    needsBuild = true;
                }
            }

            if (needsBuild)
            {
                AnsiConsole.MarkupLine("[dim]Building dashboard...[/]");

                string toolExtension = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? ".cmd" : String.Empty;
                string localBinDir = Path.Combine(dashboardDir, "node_modules", ".bin");
                string tscPath = Path.Combine(localBinDir, "tsc" + toolExtension);
                string vitePath = Path.Combine(localBinDir, "vite" + toolExtension);

                if (!File.Exists(tscPath) || !File.Exists(vitePath))
                {
                    if (hasExistingDist)
                        AnsiConsole.MarkupLine("[gold1]Dashboard build skipped because local dashboard tools are unavailable. Continuing with the existing React dashboard bundle.[/]");
                    else if (hasExistingDeployedDashboard)
                        AnsiConsole.MarkupLine("[gold1]Dashboard build skipped because local dashboard tools are unavailable. Keeping the existing deployed React dashboard.[/]");
                    else
                        AnsiConsole.MarkupLine("[gold1]Dashboard build skipped because local dashboard tools are unavailable. The server will run without a dashboard, and /dashboard will say how to build it.[/]");
                    return;
                }

                ProcessStartInfo tscInfo = new ProcessStartInfo
                {
                    FileName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "cmd" : tscPath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = dashboardDir
                };
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    tscInfo.ArgumentList.Add("/c");
                    tscInfo.ArgumentList.Add(tscPath);
                }

                string tscStderr;
                int tscExit;
                using (Process tscProcess = new Process { StartInfo = tscInfo })
                {
                    tscProcess.Start();
                    tscStderr = ReadStandardError(tscProcess);
                    tscExit = tscProcess.ExitCode;
                }

                if (tscExit != 0)
                {
                    if (hasExistingDist)
                        AnsiConsole.MarkupLine("[gold1]Dashboard build failed. Continuing with the existing React dashboard bundle.[/]");
                    else if (hasExistingDeployedDashboard)
                        AnsiConsole.MarkupLine("[gold1]Dashboard build failed. Keeping the existing deployed React dashboard.[/]");
                    else
                        AnsiConsole.MarkupLine("[gold1]Dashboard build failed. The server will run without a dashboard, and /dashboard will say how to build it.[/]");

                    if (!string.IsNullOrEmpty(tscStderr))
                        AnsiConsole.MarkupLine($"[dim]{Markup.Escape(tscStderr.Trim())}[/]");

                    return;
                }

                ProcessStartInfo viteInfo = new ProcessStartInfo
                {
                    FileName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "cmd" : vitePath,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = dashboardDir
                };
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    viteInfo.ArgumentList.Add("/c");
                    viteInfo.ArgumentList.Add(vitePath);
                }
                viteInfo.ArgumentList.Add("build");

                string viteStderr;
                int viteExit;
                using (Process viteProcess = new Process { StartInfo = viteInfo })
                {
                    viteProcess.Start();
                    viteStderr = ReadStandardError(viteProcess);
                    viteExit = viteProcess.ExitCode;
                }

                if (viteExit != 0)
                {
                    if (hasExistingDist)
                        AnsiConsole.MarkupLine("[gold1]Dashboard build failed. Continuing with the existing React dashboard bundle.[/]");
                    else if (hasExistingDeployedDashboard)
                        AnsiConsole.MarkupLine("[gold1]Dashboard build failed. Keeping the existing deployed React dashboard.[/]");
                    else
                        AnsiConsole.MarkupLine("[gold1]Dashboard build failed. The server will run without a dashboard, and /dashboard will say how to build it.[/]");

                    if (!string.IsNullOrEmpty(viteStderr))
                        AnsiConsole.MarkupLine($"[dim]{Markup.Escape(viteStderr.Trim())}[/]");

                    return;
                }
            }

            if (!Directory.Exists(distDir) || !File.Exists(Path.Combine(distDir, "index.html")))
            {
                return;
            }

            // Deploy: copy dist/ to {dataDir}/dashboard/
            try
            {
                string stagingDir = targetDir + ".staging";
                if (Directory.Exists(stagingDir))
                    Directory.Delete(stagingDir, recursive: true);

                CopyDirectory(distDir, stagingDir);
                if (Directory.Exists(targetDir))
                    Directory.Delete(targetDir, recursive: true);

                Directory.Move(stagingDir, targetDir);
                AnsiConsole.MarkupLine("[dim]Dashboard deployed to " + Markup.Escape(targetDir) + "[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[gold1]Dashboard deploy failed. Keeping any previously deployed React dashboard if present: {Markup.Escape(ex.Message)}[/]");
            }
        }

        /// <summary>
        /// Find the Armada.Dashboard source directory.
        /// </summary>
        private string? FindDashboardProject(string serverExe)
        {
            // From the server project dir: ../Armada.Dashboard
            string? serverProjectDir = FindServerProject();
            if (serverProjectDir != null)
            {
                string candidate = Path.GetFullPath(Path.Combine(serverProjectDir, "..", "Armada.Dashboard"));
                if (File.Exists(Path.Combine(candidate, "package.json")))
                    return candidate;
            }

            // From the server exe: walk up looking for src/Armada.Dashboard
            string? exeDir = Path.GetDirectoryName(serverExe);
            if (exeDir != null)
            {
                DirectoryInfo? dir = new DirectoryInfo(exeDir);
                while (dir != null)
                {
                    string candidate = Path.Combine(dir.FullName, "src", "Armada.Dashboard");
                    if (File.Exists(Path.Combine(candidate, "package.json")))
                        return candidate;
                    dir = dir.Parent;
                }
            }

            return null;
        }

        /// <summary>
        /// Read standard output and standard error together, then wait for exit. Reading one stream to the end
        /// first blocks when the other stream fills its pipe.
        /// </summary>
        /// <param name="process">Started process with both streams redirected.</param>
        /// <returns>The standard error text.</returns>
        private static string ReadStandardError(Process process)
        {
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            Task.WaitAll(outputTask, errorTask);
            process.WaitForExit();
            return errorTask.Result;
        }

        private static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);

            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, destFile, overwrite: true);
            }

            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = Path.Combine(destDir, Path.GetFileName(subDir));
                CopyDirectory(subDir, destSubDir);
            }
        }
    }
}
