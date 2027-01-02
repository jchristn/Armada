namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Runtime.Loader;
    using System.Threading;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Hosting;
    using Armada.Core.Settings;

    /// <summary>
    /// Admiral server entry point.
    /// </summary>
    public class Program
    {
        private static ArmadaSettings _Settings = null!;
        private static LoggingModule _Logging = null!;
        private static ArmadaServer _Server = null!;
        private static bool _ShuttingDown = false;
        private static readonly object _ShutdownGate = new object();
        private static CancellationTokenSource _TokenSource = new CancellationTokenSource();
        private static readonly EventWaitHandle _StopSignal = new EventWaitHandle(false, EventResetMode.ManualReset);

        static async Task<int> Main(string[] args)
        {
            RegistrationCommandLine registration = RegistrationCommandLine.Parse(args);
            if (!registration.IsValid)
            {
                foreach (string error in registration.Errors) Console.Error.WriteLine("ERROR: " + error);
                PrintRegistrationUsage();
                return RegistrationExitCode.InvalidArguments;
            }

            switch (registration.Action)
            {
                case RegistrationActionEnum.InstallService:
                case RegistrationActionEnum.UninstallService:
                    return RunRegistration(registration);
                case RegistrationActionEnum.InstallStartup:
                case RegistrationActionEnum.UninstallStartup:
                    Console.Error.WriteLine("ERROR: " + RegistrationCommandLine.InstallStartupFlag + " and " + RegistrationCommandLine.UninstallStartupFlag
                        + " belong to armada-harbor. For the Admiral use " + RegistrationCommandLine.InstallServiceFlag + ".");
                    return RegistrationExitCode.InvalidArguments;
                default:
                    break;
            }

            bool serviceMode = registration.Action == RegistrationActionEnum.RunService;
            if (serviceMode && OperatingSystem.IsWindows())
            {
                // A Windows service running as LocalSystem would otherwise keep its data under the system profile.
                if (String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Constants.DataDirectoryEnvVar))
                    && String.Equals(Environment.UserName, "SYSTEM", StringComparison.OrdinalIgnoreCase))
                {
                    Environment.SetEnvironmentVariable(Constants.DataDirectoryEnvVar,
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Armada"));
                }

                System.ServiceProcess.ServiceBase.Run(new ArmadaWindowsService(RegistrationDefaults.AdmiralServiceName));
                return 0;
            }

            await RunServerAsync(serviceMode).ConfigureAwait(false);
            return 0;
        }

        /// <summary>
        /// Ask a running server loop to stop (used by the Windows service host).
        /// </summary>
        internal static void RequestStop()
        {
            lock (_ShutdownGate)
            {
                _ShuttingDown = true;
            }

            _StopSignal.Set();
        }

        /// <summary>
        /// Run the Admiral until it is asked to stop.
        /// </summary>
        /// <param name="serviceMode">True when started by a service manager (--run-service): no banner, no console colors.</param>
        /// <returns>Task that completes when the server has stopped.</returns>
        internal static async Task RunServerAsync(bool serviceMode)
        {
            // Catch unhandled exceptions so the server doesn't silently die
            AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            {
                Exception? ex = e.ExceptionObject as Exception;
                string msg = "[Program] FATAL unhandled exception: " + (ex?.ToString() ?? e.ExceptionObject?.ToString() ?? "unknown");
                try { _Logging?.Warn(msg); } catch { }
                Console.Error.WriteLine(msg);
                try { File.AppendAllText(Path.Combine(Constants.DefaultDataDirectory, "crash.log"), DateTime.UtcNow.ToString("o") + " " + msg + Environment.NewLine); } catch { }
                InitProcessExit.ExitIfNeeded(e.IsTerminating);
            };

            TaskScheduler.UnobservedTaskException += (sender, e) =>
            {
                string msg = "[Program] unobserved task exception: " + e.Exception?.ToString();
                try { _Logging?.Warn(msg); } catch { }
                Console.Error.WriteLine(msg);
                try { File.AppendAllText(Path.Combine(Constants.DefaultDataDirectory, "crash.log"), DateTime.UtcNow.ToString("o") + " " + msg + Environment.NewLine); } catch { }
                e.SetObserved(); // Prevent process termination
            };

            if (!serviceMode)
            {
                Console.WriteLine(@"                        _      ");
                Console.WriteLine(@" __ _ _ _ _ __  __ _ __| |__ _ ");
                Console.WriteLine(@"/ _` | '_| '  \/ _` / _` / _` |");
                Console.WriteLine(@"\__,_|_| |_|_|_\__,_\__,_\__,_|");
                Console.WriteLine();
                Console.WriteLine(Constants.ProductName + " Admiral v" + Constants.ProductVersion);
                Console.WriteLine();
            }

            // Load settings
            string settingsPath = Path.Combine(Constants.DefaultDataDirectory, "settings.json");
            _Settings = await ArmadaSettings.LoadAndUpgradeAsync(settingsPath).ConfigureAwait(false);

            // Initialize directories
            _Settings.InitializeDirectories();

            // Initialize logging
            InitializeLogging(serviceMode);

            _Logging.Info("[Program] starting Admiral on port " + _Settings.AdmiralPort + (serviceMode ? " (service mode)" : String.Empty));

            // If this instance was launched as the replacement half of an in-place restart, wait for the
            // outgoing Admiral to fully exit before binding so the two never race for the listening port.
            await WaitForPredecessorExitAsync().ConfigureAwait(false);

            // Build and run server
            _Server = new ArmadaServer(_Logging, _Settings);
            _Server.OnStopping = () => _StopSignal.Set();
            try
            {
                await _Server.StartAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is MigrationBackupRequiredException || ex is MigrationStoppedException || ex is SchemaVerificationException || ex is UpgradeSourceTooOldException || ex is DatabaseUnreachableException)
            {
                Console.Error.WriteLine();
                Console.Error.WriteLine("Startup refused: " + ex.Message);
                Console.Error.WriteLine();
                try { _Server.Stop(); } catch { }
                Environment.Exit(3);
            }

            // Register before the running banner so a SIGTERM that arrives once the process is
            // serving still cancels the runtime default and wakes this wait. Stop stays on this thread.
            PosixSignalRegistration? sigTerm = RegisterSigTerm();
            try
            {
                if (!serviceMode)
                {
                    Console.WriteLine("Admiral running on port " + _Settings.AdmiralPort);
                    Console.WriteLine("MCP server on port " + _Settings.McpPort);
                    Console.WriteLine("WebSocket endpoint at /ws");
                    Console.WriteLine("Dashboard: http://localhost:" + _Settings.AdmiralPort + "/dashboard");
                }

                // Wait for shutdown signal (Ctrl+C, SIGTERM, API stop, service stop, or assembly unload)
                AssemblyLoadContext.Default.Unloading += (ctx) => _StopSignal.Set();
                Console.CancelKeyPress += (sender, e) =>
                {
                    e.Cancel = true;
                    BeginShutdown(true);
                };

                bool waitHandleSignal = false;
                do
                {
                    waitHandleSignal = _StopSignal.WaitOne(1000);
                }
                while (!waitHandleSignal);

                _Server.Stop();
                _Logging.Info("[Program] stopped at " + DateTime.UtcNow.ToString("o"));
            }
            finally
            {
                if (sigTerm != null) sigTerm.Dispose();
            }
        }

        private static PosixSignalRegistration? RegisterSigTerm()
        {
            try
            {
                return PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnSigTerm);
            }
            catch (PlatformNotSupportedException)
            {
                return null;
            }
        }

        private static void OnSigTerm(PosixSignalContext context)
        {
            context.Cancel = true;
            BeginShutdown(false);
        }

        private static void BeginShutdown(bool announce)
        {
            bool first;
            lock (_ShutdownGate)
            {
                first = !_ShuttingDown;
                if (first) _ShuttingDown = true;
            }

            if (!first) return;

            if (announce)
            {
                Console.WriteLine(
                    Environment.NewLine +
                    Environment.NewLine +
                    "Shutdown requested" +
                    Environment.NewLine +
                    Environment.NewLine);
            }

            _TokenSource.Cancel();
            _StopSignal.Set();
        }

        private static int RunRegistration(RegistrationCommandLine registration)
        {
            RegistrationContext context = RegistrationDefaults.ApplyAdmiral(RegistrationContext.FromCurrentProcess(registration));
            ServiceRegistrar registrar = new ServiceRegistrar(context, new ProcessRegistrationCommandRunner(), Console.Out);
            return registration.Action == RegistrationActionEnum.InstallService ? registrar.Install() : registrar.Uninstall();
        }

        private static void PrintRegistrationUsage()
        {
            Console.Error.WriteLine("Usage: armada-server [" + RegistrationCommandLine.InstallServiceFlag + " | " + RegistrationCommandLine.UninstallServiceFlag
                + " | " + RegistrationCommandLine.RunServiceFlag + "] [" + RegistrationCommandLine.DryRunFlag + "] [" + RegistrationCommandLine.NoStartFlag + "] ["
                + RegistrationCommandLine.ServiceUserOption + " <account>]");
            Console.Error.WriteLine("With no flags the Admiral runs in the foreground. See docs/OPERATIONS.md, \"Service and startup registration\".");
        }

        private static async Task WaitForPredecessorExitAsync()
        {
            string? pidValue = Environment.GetEnvironmentVariable(Constants.RestartWaitPidEnvVar);
            if (string.IsNullOrWhiteSpace(pidValue)) return;
            if (!int.TryParse(pidValue, out int pid) || pid <= 0) return;

            _Logging.Debug("[Program] restart: waiting for predecessor process " + pid + " to exit before binding");

            System.Diagnostics.Process? predecessor = null;
            try
            {
                predecessor = System.Diagnostics.Process.GetProcessById(pid);
            }
            catch (ArgumentException)
            {
                // Predecessor already gone; nothing to wait for.
                return;
            }

            using (predecessor)
            {
                // Bound the wait so a stuck predecessor cannot hang startup indefinitely.
                for (int i = 0; i < 30; i++)
                {
                    try
                    {
                        predecessor.Refresh();
                        if (predecessor.HasExited)
                        {
                            _Logging.Debug("[Program] restart: predecessor process " + pid + " exited");
                            return;
                        }
                    }
                    catch (InvalidOperationException)
                    {
                        return;
                    }

                    await Task.Delay(1000).ConfigureAwait(false);
                }

                _Logging.Warn("[Program] restart: predecessor process " + pid + " did not exit within the timeout; binding anyway");
            }
        }

        private static void InitializeLogging(bool serviceMode)
        {
            List<SyslogServer> syslogServers = _Settings.SyslogServers ?? new List<SyslogServer>();

            _Logging = syslogServers.Count > 0
                ? new LoggingModule(syslogServers, true)
                : new LoggingModule();
            // Without this the library leaves the console off when standard output is not a terminal, and Docker, systemd and
            // launchd would collect no log lines. It must be set before EnableConsole.
            _Logging.Settings.DetectConsole = false;
            _Logging.Settings.EnableConsole = true;
            // Service managers capture stdout into journald or the launchd/Windows logs, where ANSI colors are noise.
            _Logging.Settings.EnableColors = !serviceMode;
            _Logging.Settings.MinimumSeverity = Severity.Debug;
            _Logging.Settings.FileLogging = FileLoggingMode.FileWithDate;
            if (!Directory.Exists(_Settings.LogDirectory))
            {
                Directory.CreateDirectory(_Settings.LogDirectory);
            }

            _Logging.Settings.LogFilename = Path.Combine(_Settings.LogDirectory, "admiral.log");
        }
    }
}
