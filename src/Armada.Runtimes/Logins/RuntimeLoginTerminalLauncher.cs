namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Security.Cryptography;
    using System.Text;
    using Armada.Core.Enums;
    using ShellLaunch = Armada.Core.Hosting.ShellLaunch;
    using Armada.Core.Services;

    /// <summary>
    /// Opens a terminal on this host's desktop that runs a login's sign-in command in the login's directory (ML-0.8,
    /// ML-10.2): the Harbor app's Sign in. The command comes from <see cref="RuntimeLoginSignInBuilder.Describe"/>, so the
    /// terminal signs in exactly where a launch reads; the terminal comes from <see cref="RuntimeLoginTerminalBuilder"/>. A
    /// login directory that does not exist yet is created owner-only first. Armada never reads what the operator types.
    /// Thread safe once configured.
    /// </summary>
    public class RuntimeLoginTerminalLauncher
    {
        #region Public-Members

        /// <summary>
        /// The host operations whose platform, sign-in builder and executable resolver apply.
        /// </summary>
        public RuntimeLoginHostOperations Operations { get; }

        /// <summary>
        /// Folder for launcher scripts (macOS), absolute on this host.
        /// </summary>
        public string LauncherDirectory { get; }

        /// <summary>
        /// Starts the first launch that works and returns null, or returns why none did. Default
        /// <see cref="Armada.Core.Hosting.DesktopShellLauncher.TryStartFirst"/>; tests replace it so no terminal opens.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<List<ShellLaunch>, string?> Starter
        {
            get => _Starter;
            set => _Starter = value ?? throw new ArgumentNullException(nameof(Starter));
        }

        /// <summary>
        /// Returns why this process cannot open windows on a desktop, or null when it can. Default
        /// <see cref="Armada.Core.Hosting.DesktopShellLauncher.DesktopUnavailableReason"/> for "This Harbor".
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<string?> DesktopCheck
        {
            get => _DesktopCheck;
            set => _DesktopCheck = value ?? throw new ArgumentNullException(nameof(DesktopCheck));
        }

        #endregion

        #region Private-Members

        private Func<List<ShellLaunch>, string?> _Starter = Armada.Core.Hosting.DesktopShellLauncher.TryStartFirst;
        private Func<string?> _DesktopCheck = () => Armada.Core.Hosting.DesktopShellLauncher.DesktopUnavailableReason("This Harbor");

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="operations">The host operations.</param>
        /// <param name="launcherDirectory">Folder for launcher scripts, absolute on this host.</param>
        /// <exception cref="ArgumentNullException">A value is null or empty.</exception>
        public RuntimeLoginTerminalLauncher(RuntimeLoginHostOperations operations, string launcherDirectory)
        {
            Operations = operations ?? throw new ArgumentNullException(nameof(operations));
            if (String.IsNullOrWhiteSpace(launcherDirectory)) throw new ArgumentNullException(nameof(launcherDirectory));
            LauncherDirectory = launcherDirectory;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open a terminal that runs a login's sign-in command.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="name">The login's name (an email-shaped name is a browser hint for Claude Code), or null.</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="configDirectory">The login's directory as written on this host, or null for a host default login.</param>
        /// <returns>The outcome; <see cref="RuntimeLoginTerminalOutcome.Error"/> says why no terminal opened.</returns>
        public RuntimeLoginTerminalOutcome OpenSignIn(AgentRuntimeEnum runtime, string? name, RuntimeLoginModeEnum mode, string? configDirectory)
        {
            RuntimeLoginTerminalOutcome outcome = new RuntimeLoginTerminalOutcome();
            if (mode == RuntimeLoginModeEnum.ApiKey)
            {
                outcome.Error = "API-key logins need no sign-in. Set or rotate the key on the login in the dashboard, then choose Verify.";
                return outcome;
            }

            IRuntimeLoginPlatform platform = Operations.Planner.Platform;
            string? directory = null;
            try
            {
                if (mode != RuntimeLoginModeEnum.HostDefault)
                {
                    if (String.IsNullOrWhiteSpace(configDirectory))
                    {
                        outcome.Error = "This login has no directory on this computer yet. Open its sign-in instructions in the dashboard to create one.";
                        return outcome;
                    }

                    directory = platform.ResolveDirectory(configDirectory!);
                    if (!Directory.Exists(platform.ToIoPath(directory))) platform.CreatePrivateDirectory(directory);
                    else platform.EnsureNoLinks(directory);
                }

                RuntimeLoginSignInCommand? command = Operations.SignIn.Describe(runtime, name, mode, directory);
                if (command == null)
                {
                    outcome.Error = runtime == AgentRuntimeEnum.Mux
                        ? "Mux has no account sign-in. Import an endpoints.json into this login instead."
                        : runtime + " has no sign-in command Armada can run.";
                    return outcome;
                }

                // A terminal started from the desktop may not have the PATH of a login shell; use the program Harbor finds.
                string? resolved = Operations.Prober.Runner.Resolver.Find(command.Executable);
                if (!String.IsNullOrWhiteSpace(resolved)) command.Executable = resolved!;

                string workingDirectory = directory ?? platform.HomeDirectory;
                RuntimeLoginTerminalPlan plan = RuntimeLoginTerminalBuilder.Build(platform.Platform, workingDirectory, command, LauncherDirectory, LauncherName(runtime, mode, directory));
                outcome.Command = plan.Command;
                outcome.WorkingDirectory = plan.WorkingDirectory;

                string? noDesktop = _DesktopCheck();
                if (noDesktop != null)
                {
                    outcome.Error = noDesktop + " Run the command in a terminal on this computer instead.";
                    return outcome;
                }

                if (plan.ScriptPath != null && plan.ScriptContents != null) WriteScript(platform, plan.ScriptPath, plan.ScriptContents);
                string? error = _Starter(plan.Launches);
                if (error != null)
                {
                    outcome.Error = error + " Run the command in a terminal on this computer instead.";
                    return outcome;
                }

                outcome.Opened = true;
                return outcome;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException || ex is PlatformNotSupportedException || ex is RuntimeLoginUnavailableException)
            {
                outcome.Error = ex.Message;
                return outcome;
            }
        }

        /// <summary>
        /// The launcher script name for a login: the harness and either "default" or a short hash of the directory, so one
        /// script per login is reused and the name never carries the path.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="directory">The resolved directory, or null.</param>
        /// <returns>Letters, digits and '-' only.</returns>
        public static string LauncherName(AgentRuntimeEnum runtime, RuntimeLoginModeEnum mode, string? directory)
        {
            string suffix;
            if (mode == RuntimeLoginModeEnum.HostDefault || String.IsNullOrWhiteSpace(directory))
            {
                suffix = "default";
            }
            else
            {
                byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(directory!));
                suffix = Convert.ToHexString(hash, 0, 6).ToLowerInvariant();
            }

            return "sign-in-" + runtime.ToString().ToLowerInvariant() + "-" + suffix;
        }

        #endregion

        #region Private-Methods

        private static void WriteScript(IRuntimeLoginPlatform platform, string path, string contents)
        {
            string? folder = Path.GetDirectoryName(path);
            if (!String.IsNullOrEmpty(folder)) platform.CreatePrivateDirectory(folder);
            platform.WritePrivateFile(path, contents);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(platform.ToIoPath(path), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        #endregion
    }
}
