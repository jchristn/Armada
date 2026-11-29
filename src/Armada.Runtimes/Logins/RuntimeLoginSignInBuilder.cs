namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Builds sign-in guidance for a login on this host (ML-3.5, ML-3.9, ML-3.13). The variables come from
    /// <see cref="RuntimeLoginEnvironmentPlanner"/> (and the Antigravity contract), so a sign-in writes exactly where a
    /// launch reads; commands are written for each shell of the host, its preferred shell first (PowerShell then cmd on
    /// Windows; POSIX sh then PowerShell on macOS and Linux), quoted by <see cref="RuntimeLoginShellQuoting"/>. Armada never
    /// runs the command. Thread safe once configured.
    /// </summary>
    public class RuntimeLoginSignInBuilder
    {
        #region Public-Members

        /// <summary>
        /// The planner whose platform and per-harness variables apply.
        /// </summary>
        public RuntimeLoginEnvironmentPlanner Planner { get; }

        /// <summary>
        /// Executable per harness, overriding the default command name. Empty by default.
        /// </summary>
        public Dictionary<AgentRuntimeEnum, string> Executables { get; } = new Dictionary<AgentRuntimeEnum, string>();

        #endregion

        #region Private-Members

        private static readonly Regex _PlainEmail = new Regex("^[A-Za-z0-9._+'-]+@[A-Za-z0-9-]+(\\.[A-Za-z0-9-]+)+$", RegexOptions.CultureInvariant);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="planner">The planner, or null for <see cref="RuntimeLoginHost.Planner"/>.</param>
        public RuntimeLoginSignInBuilder(RuntimeLoginEnvironmentPlanner? planner = null)
        {
            Planner = planner ?? RuntimeLoginHost.Planner;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the guidance for a login. Nothing is written: when the login's directory does not exist yet, each command
        /// creates it owner-only before signing in (see <see cref="RuntimeLoginSignInCommand.CreateDirectory"/>).
        /// </summary>
        /// <param name="loginId">The login.</param>
        /// <param name="runtime">The harness.</param>
        /// <param name="name">The login's name (an email-shaped name is a browser hint for Claude Code).</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="directory">The resolved directory, or null for a host default login.</param>
        /// <returns>The guidance.</returns>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        /// <exception cref="RuntimeLoginUnavailableException">The directory is unusable on this host.</exception>
        public RuntimeLoginSignIn Build(string loginId, AgentRuntimeEnum runtime, string? name, RuntimeLoginModeEnum mode, string? directory)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            HostPlatformEnum platform = Planner.Platform.Platform;
            RuntimeLoginSignIn signIn = new RuntimeLoginSignIn { LoginId = loginId, HostPlatform = platform, ConfigDirectory = directory };

            if (mode == RuntimeLoginModeEnum.ApiKey)
            {
                AddNote(signIn, RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.ApiKeyNoSignIn));
                return signIn;
            }

            RuntimeLoginSignInCommand? command = Describe(runtime, name, mode, directory);
            if (command == null)
            {
                AddNote(signIn, runtime == AgentRuntimeEnum.Mux
                    ? RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.MuxNoSignIn)
                    : RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.NoSignInCommand, "runtime", runtime.ToString()));
                return signIn;
            }

            if (mode != RuntimeLoginModeEnum.HostDefault && !String.IsNullOrWhiteSpace(directory) && !Directory.Exists(Planner.Platform.ToIoPath(directory!)))
                command.CreateDirectory = directory;

            List<RuntimeLoginSignInNote> renderNotes = new List<RuntimeLoginSignInNote>();
            signIn.Commands.AddRange(Render(command, platform, renderNotes));
            foreach (RuntimeLoginSignInNote note in renderNotes) AddNote(signIn, note);
            foreach (RuntimeLoginSignInNote note in NoteDetailsFor(runtime, name, mode, platform)) AddNote(signIn, note);
            return signIn;
        }

        /// <summary>
        /// The command a harness signs in with, with the login's variables, or null when the harness has none (Mux).
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="name">The login's name.</param>
        /// <param name="mode">The login's mode; HostDefault sets no variables.</param>
        /// <param name="directory">The resolved directory, or null for a host default login.</param>
        /// <returns>The command, or null.</returns>
        /// <exception cref="RuntimeLoginUnavailableException">The directory is unusable on this host.</exception>
        public RuntimeLoginSignInCommand? Describe(AgentRuntimeEnum runtime, string? name, RuntimeLoginModeEnum mode, string? directory)
        {
            RuntimeLoginSignInCommand command = new RuntimeLoginSignInCommand();
            bool bound = mode != RuntimeLoginModeEnum.HostDefault && !String.IsNullOrWhiteSpace(directory);
            List<string> loginArguments = new List<string>();

            if (bound && runtime == AgentRuntimeEnum.Antigravity)
            {
                AntigravityLoginPlan plan = AntigravityLoginEnvironment.Plan(RuntimeLoginModeEnum.ConfigDirectory, directory, null, null);
                foreach (KeyValuePair<string, string> variable in plan.SetEnvironment) command.Variables.Add(variable);
                loginArguments.Add("--gemini_dir");
                loginArguments.Add(directory!);
            }
            else if (bound && RuntimeLoginEnvironmentPlanner.SupportsLogins(runtime))
            {
                RuntimeLoginLaunchPlan plan = Planner.PlanSignIn(runtime, null, directory);
                foreach (KeyValuePair<string, string> variable in plan.EnvironmentOverrides) command.Variables.Add(variable);
                loginArguments.AddRange(plan.ExtraArguments);
            }

            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    command.Executable = ExecutableFor(runtime, "claude");
                    command.Arguments.Add("auth");
                    command.Arguments.Add("login");
                    if (IsEmailHint(name))
                    {
                        command.Arguments.Add("--email");
                        command.Arguments.Add(name!.Trim());
                    }
                    break;
                case AgentRuntimeEnum.Codex:
                    command.Executable = ExecutableFor(runtime, "codex");
                    command.Arguments.AddRange(loginArguments);
                    command.Arguments.Add("login");
                    break;
                case AgentRuntimeEnum.Gemini:
                    command.Executable = ExecutableFor(runtime, "gemini");
                    break;
                case AgentRuntimeEnum.Antigravity:
                    command.Executable = ExecutableFor(runtime, "agy");
                    command.Arguments.AddRange(loginArguments);
                    break;
                case AgentRuntimeEnum.Cursor:
                    command.Executable = ExecutableFor(runtime, "cursor-agent");
                    command.Arguments.Add("login");
                    break;
                case AgentRuntimeEnum.OpenCode:
                    command.Executable = ExecutableFor(runtime, "opencode");
                    command.Arguments.Add("auth");
                    command.Arguments.Add("login");
                    if (bound) command.Arguments.Add("--standalone");
                    break;
                case AgentRuntimeEnum.Pi:
                    command.Executable = ExecutableFor(runtime, "pi");
                    break;
                case AgentRuntimeEnum.Mux:
                case AgentRuntimeEnum.ApiEndpoint:
                case AgentRuntimeEnum.Custom:
                default:
                    return null;
            }

            return command;
        }

        /// <summary>
        /// Write a command for each shell of a host platform, its preferred shell first. A shell that cannot carry a value
        /// unchanged is omitted and a note says why.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="platform">The host platform; Unknown is treated as macOS and Linux.</param>
        /// <param name="notes">Receives a note for an omitted shell.</param>
        /// <returns>Commands, the preferred shell first.</returns>
        /// <exception cref="ArgumentNullException">command or notes is null.</exception>
        public static List<RuntimeLoginShellCommand> Render(RuntimeLoginSignInCommand command, HostPlatformEnum platform, List<string> notes)
        {
            if (notes == null) throw new ArgumentNullException(nameof(notes));
            List<RuntimeLoginSignInNote> details = new List<RuntimeLoginSignInNote>();
            List<RuntimeLoginShellCommand> commands = Render(command, platform, details);
            notes.AddRange(details.Select(n => n.Text));
            return commands;
        }

        /// <summary>
        /// Write a command for each shell of a host platform, its preferred shell first, with localizable notes. A shell
        /// that cannot carry a value unchanged is omitted and a note says why.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="platform">The host platform; Unknown is treated as macOS and Linux.</param>
        /// <param name="notes">Receives a note for an omitted shell.</param>
        /// <returns>Commands, the preferred shell first.</returns>
        /// <exception cref="ArgumentNullException">command or notes is null.</exception>
        public static List<RuntimeLoginShellCommand> Render(RuntimeLoginSignInCommand command, HostPlatformEnum platform, List<RuntimeLoginSignInNote> notes)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            if (notes == null) throw new ArgumentNullException(nameof(notes));
            List<RuntimeLoginShellCommand> commands = new List<RuntimeLoginShellCommand>();
            foreach (HostShellEnum shell in ShellsFor(platform))
            {
                string? text = RenderFor(command, shell);
                if (text == null)
                {
                    notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.CmdOmitted));
                    continue;
                }

                commands.Add(new RuntimeLoginShellCommand { Shell = shell, Command = text });
            }

            return commands;
        }

        /// <summary>
        /// The shells a host platform offers, its preferred shell first.
        /// </summary>
        /// <param name="platform">The host platform.</param>
        /// <returns>The shells.</returns>
        public static List<HostShellEnum> ShellsFor(HostPlatformEnum platform)
        {
            if (platform == HostPlatformEnum.Windows) return new List<HostShellEnum> { HostShellEnum.PowerShell, HostShellEnum.Cmd };
            return new List<HostShellEnum> { HostShellEnum.Posix, HostShellEnum.PowerShell };
        }

        /// <summary>
        /// Write a command for one shell.
        /// </summary>
        /// <param name="command">The command.</param>
        /// <param name="shell">The shell.</param>
        /// <returns>The command text, or null when the shell cannot carry a value unchanged.</returns>
        /// <exception cref="ArgumentNullException">command is null.</exception>
        public static string? RenderFor(RuntimeLoginSignInCommand command, HostShellEnum shell)
        {
            if (command == null) throw new ArgumentNullException(nameof(command));
            StringBuilder text = new StringBuilder();
            string? create = String.IsNullOrWhiteSpace(command.CreateDirectory) ? null : command.CreateDirectory;
            switch (shell)
            {
                case HostShellEnum.PowerShell:
                    if (create != null) text.Append("New-Item -ItemType Directory -Force -Path ").Append(QuoteAlways(create)).Append(" -ErrorAction Stop | Out-Null; ");
                    foreach (KeyValuePair<string, string> variable in command.Variables)
                        text.Append("$env:").Append(variable.Key).Append(" = ").Append(QuoteAlways(variable.Value)).Append("; ");
                    string executable = RuntimeLoginShellQuoting.PowerShell(command.Executable);
                    if (!String.Equals(executable, command.Executable, StringComparison.Ordinal)) text.Append("& ");
                    text.Append(executable);
                    foreach (string argument in command.Arguments) text.Append(' ').Append(RuntimeLoginShellQuoting.PowerShell(argument));
                    return text.ToString();
                case HostShellEnum.Cmd:
                    if (create != null)
                    {
                        if (!RuntimeLoginShellQuoting.CanQuoteForCmd(create)) return null;
                        text.Append("(if not exist \"").Append(create).Append("\" mkdir \"").Append(create).Append("\") && ");
                    }

                    foreach (KeyValuePair<string, string> variable in command.Variables)
                    {
                        if (!RuntimeLoginShellQuoting.CanQuoteForCmd(variable.Value)) return null;
                        text.Append("set \"").Append(variable.Key).Append('=').Append(variable.Value).Append("\" && ");
                    }

                    if (!RuntimeLoginShellQuoting.CanQuoteForCmd(command.Executable, false)) return null;
                    text.Append(RuntimeLoginShellQuoting.Cmd(command.Executable));
                    foreach (string argument in command.Arguments)
                    {
                        if (!RuntimeLoginShellQuoting.CanQuoteForCmd(argument, false)) return null;
                        text.Append(' ').Append(RuntimeLoginShellQuoting.Cmd(argument));
                    }

                    return text.ToString();
                case HostShellEnum.Posix:
                default:
                    if (create != null) text.Append("(umask 077 && mkdir -p ").Append(RuntimeLoginShellQuoting.Posix(create)).Append(") && ");
                    foreach (KeyValuePair<string, string> variable in command.Variables)
                        text.Append(variable.Key).Append('=').Append(RuntimeLoginShellQuoting.Posix(variable.Value)).Append(' ');
                    text.Append(RuntimeLoginShellQuoting.Posix(command.Executable));
                    foreach (string argument in command.Arguments) text.Append(' ').Append(RuntimeLoginShellQuoting.Posix(argument));
                    return text.ToString();
            }
        }

        /// <summary>
        /// Operator notes for a harness's sign-in.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="name">The login's name.</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="platform">The host platform.</param>
        /// <returns>The notes.</returns>
        public static List<string> NotesFor(AgentRuntimeEnum runtime, string? name, RuntimeLoginModeEnum mode, HostPlatformEnum platform)
        {
            return NoteDetailsFor(runtime, name, mode, platform).Select(n => n.Text).ToList();
        }

        /// <summary>
        /// Operator notes for a harness's sign-in, with their stable keys and templates (UX1-27).
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="name">The login's name.</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="platform">The host platform.</param>
        /// <returns>The notes.</returns>
        public static List<RuntimeLoginSignInNote> NoteDetailsFor(AgentRuntimeEnum runtime, string? name, RuntimeLoginModeEnum mode, HostPlatformEnum platform)
        {
            List<RuntimeLoginSignInNote> notes = new List<RuntimeLoginSignInNote>();
            notes.Add(platform == HostPlatformEnum.Unknown
                ? RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.RunOnHost)
                : RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.RunOnPlatformHost, "platform", HostPlatformText.Display(platform)));
            if (mode == RuntimeLoginModeEnum.HostDefault)
                notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.HostDefault));

            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    if (IsEmailHint(name))
                        notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.ClaudeEmailHint, "email", name!.Trim()));
                    break;
                case AgentRuntimeEnum.Codex:
                    notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.CodexDeviceAuth));
                    break;
                case AgentRuntimeEnum.Gemini:
                    notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.GeminiGoogle));
                    break;
                case AgentRuntimeEnum.Antigravity:
                    notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.AntigravityCode));
                    break;
                case AgentRuntimeEnum.Cursor:
                    notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.CursorUnverified));
                    break;
                case AgentRuntimeEnum.Pi:
                    notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.PiLogin));
                    break;
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Mux:
                case AgentRuntimeEnum.ApiEndpoint:
                case AgentRuntimeEnum.Custom:
                default:
                    break;
            }

            if (runtime != AgentRuntimeEnum.Mux && runtime != AgentRuntimeEnum.Pi && runtime != AgentRuntimeEnum.OpenCode)
                notes.Add(RuntimeLoginSignInNotes.Create(RuntimeLoginSignInNotes.ConfirmAccount));
            return notes;
        }

        #endregion

        #region Private-Methods

        private static bool IsEmailHint(string? name)
        {
            // The name becomes a command argument, so only a plain address is offered as the browser hint: quotes, spaces and
            // shell characters are legal in a name but could split the argument in a shell or in PowerShell 5.1.
            return RuntimeLoginIdentity.IsEmailShaped(name) && _PlainEmail.IsMatch(name!.Trim());
        }

        private static void AddNote(RuntimeLoginSignIn signIn, RuntimeLoginSignInNote note)
        {
            signIn.NoteDetails.Add(note);
            signIn.Notes.Add(note.Text);
        }

        private string ExecutableFor(AgentRuntimeEnum runtime, string fallback)
        {
            return Executables.TryGetValue(runtime, out string? configured) && !String.IsNullOrWhiteSpace(configured) ? configured : fallback;
        }

        private static string QuoteAlways(string value)
        {
            string quoted = RuntimeLoginShellQuoting.PowerShell(value);
            return quoted.StartsWith("'", StringComparison.Ordinal) ? quoted : "'" + quoted + "'";
        }

        #endregion
    }
}
