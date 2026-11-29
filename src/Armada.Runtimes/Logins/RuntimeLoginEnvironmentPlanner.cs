namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// The only place that knows each harness's login variables, for launches and for usage helper processes alike. Given
    /// a captain's runtime and its resolved login, it builds the <see cref="RuntimeLoginLaunchPlan"/> that points the
    /// harness at the login's config directory (or API key) on this host (verified facts in
    /// docs/runtime-logins/CLI_VERIFICATION_1.6.0.md):
    /// <list type="bullet">
    /// <item>Claude Code: CLAUDE_CONFIG_DIR and CLAUDE_SECURESTORAGE_CONFIG_DIR set to the directory, ANTHROPIC_CONFIG_DIR set
    /// to <c>&lt;dir&gt;/anthropic</c> so an expired subscription cannot fall back to an unrelated login.</item>
    /// <item>Codex: CODEX_HOME set to the directory, plus <c>-c cli_auth_credentials_store="file"</c> so the login never goes
    /// to an OS credential store.</item>
    /// <item>Gemini: GEMINI_CLI_HOME set to the directory; an inherited GEMINI_FORCE_ENCRYPTED_FILE_STORAGE is always removed
    /// (it selects the shared <c>gemini-cli-oauth</c> keychain item) and GEMINI_FORCE_FILE_STORAGE=true is set as a guard,
    /// so every login keeps its own file under <c>&lt;dir&gt;/.gemini</c>.</item>
    /// <item>Antigravity: the <see cref="AntigravityLoginEnvironment"/> contract (<c>--gemini_dir</c>, the file token store,
    /// SSH_CONNECTION, the updater off; for an API key GEMINI_API_KEY and the gemini model provider).</item>
    /// <item>Cursor: HOME (and USERPROFILE on Windows) set to the directory.</item>
    /// <item>OpenCode: XDG_DATA_HOME, XDG_CONFIG_HOME, XDG_STATE_HOME and XDG_CACHE_HOME under the directory, plus
    /// <c>--standalone</c> so the CLI runs a private server instead of joining the host's shared service.</item>
    /// <item>Pi: PI_CODING_AGENT_DIR. Mux: MUX_CONFIG_DIR.</item>
    /// </list>
    /// API-key logins also read the key from the owner-only key file in the directory at launch and set only that
    /// harness's key variable (never an argument, never through a shell). A host default login (or no login) yields an
    /// empty plan: exact 1.5.0 behavior. Thread safe once configured (reads the file system per call).
    /// </summary>
    public class RuntimeLoginEnvironmentPlanner
    {
        #region Public-Members

        /// <summary>
        /// Launch settings (stripped variables, API key file and variables).
        /// </summary>
        public RuntimeLoginLaunchSettings Settings { get; }

        /// <summary>
        /// The host platform that resolves and checks login paths.
        /// </summary>
        public IRuntimeLoginPlatform Platform { get; }

        /// <summary>
        /// Arguments a bound captain may not pass, per runtime, because they replace the login's directory or credential
        /// store. An argument matches when it equals an entry or starts with the entry followed by '='. Defaults: Claude Code
        /// --settings; Mux --config-dir. Null resets to the defaults.
        /// </summary>
        public Dictionary<AgentRuntimeEnum, List<string>> BlockedArguments
        {
            get => _BlockedArguments;
            set => _BlockedArguments = value ?? DefaultBlockedArguments();
        }

        /// <summary>
        /// Text a bound captain's argument may not contain, per runtime. Default for Codex: cli_auth_credentials_store and
        /// forced_login_method. Null resets to the defaults.
        /// </summary>
        public Dictionary<AgentRuntimeEnum, List<string>> BlockedArgumentFragments
        {
            get => _BlockedArgumentFragments;
            set => _BlockedArgumentFragments = value ?? DefaultBlockedArgumentFragments();
        }

        #endregion

        #region Private-Members

        private static readonly string _GeminiEncryptedStorageVariable = "GEMINI_FORCE_ENCRYPTED_FILE_STORAGE";
        private static readonly string _OpenCodeStandaloneArgument = "--standalone";

        private Dictionary<AgentRuntimeEnum, List<string>> _BlockedArguments = DefaultBlockedArguments();
        private Dictionary<AgentRuntimeEnum, List<string>> _BlockedArgumentFragments = DefaultBlockedArgumentFragments();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Launch settings, or null for the defaults.</param>
        /// <param name="platform">Host platform, or null for this host's.</param>
        public RuntimeLoginEnvironmentPlanner(RuntimeLoginLaunchSettings? settings = null, IRuntimeLoginPlatform? platform = null)
        {
            Settings = settings ?? new RuntimeLoginLaunchSettings();
            Platform = platform ?? RuntimeLoginPlatforms.ForCurrentHost();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a runtime is a harness that can run as a runtime login.
        /// </summary>
        /// <param name="runtime">The runtime.</param>
        /// <returns>True for Claude Code, Codex, Gemini, Antigravity, Cursor, OpenCode, Pi and Mux.</returns>
        public static bool SupportsLogins(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Antigravity:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Pi:
                case AgentRuntimeEnum.Mux:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Build the plan for a runtime and its resolved login.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="login">The resolved login, or null for none.</param>
        /// <returns>The plan; empty for no login or a host default login.</returns>
        /// <exception cref="RuntimeLoginUnavailableException">The login is for another runtime, is inactive, or its directory or
        /// API key is missing or unusable on this host.</exception>
        public RuntimeLoginLaunchPlan Plan(AgentRuntimeEnum runtime, RuntimeLogin? login)
        {
            if (login == null) return new RuntimeLoginLaunchPlan();
            if (login.Runtime != runtime)
                throw new RuntimeLoginUnavailableException(runtime, login.Id, "Runtime login " + login.Id + " is a " + login.Runtime + " login and cannot launch a " + runtime + " captain.");
            if (!login.Active)
                throw new RuntimeLoginUnavailableException(runtime, login.Id, "Runtime login " + login.Id + " is inactive.");
            return Plan(runtime, login.Id, login.Mode, login.ConfigDirectory);
        }

        /// <summary>
        /// Build the plan from a login's id, mode and directory as written on this host (the Harbor path, where the launch
        /// request carries only these fields).
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="loginId">The login, or null.</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="configDirectory">The directory as written on this host, or null for a host default login.</param>
        /// <returns>The plan.</returns>
        /// <exception cref="RuntimeLoginUnavailableException">The directory or API key is missing or unusable on this host, or
        /// the runtime cannot run as a login.</exception>
        public RuntimeLoginLaunchPlan Plan(AgentRuntimeEnum runtime, string? loginId, RuntimeLoginModeEnum mode, string? configDirectory)
        {
            return Plan(runtime, loginId, mode, configDirectory, true);
        }

        /// <summary>
        /// Build the variables a sign-in command sets for a subscription login whose directory may not exist yet (UX2-T20):
        /// the same contract as a launch in <see cref="RuntimeLoginModeEnum.ConfigDirectory"/> mode, but a missing directory
        /// is allowed, because showing sign-in commands must not create it. The path is still resolved and checked for links.
        /// Nothing is read or written.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="loginId">The login, or null.</param>
        /// <param name="configDirectory">The directory as written on this host.</param>
        /// <returns>The plan; <see cref="RuntimeLoginLaunchPlan.AccessWarning"/> is set only when the directory exists.</returns>
        /// <exception cref="RuntimeLoginUnavailableException">The directory is unusable on this host, or the runtime cannot run
        /// as a login.</exception>
        public RuntimeLoginLaunchPlan PlanSignIn(AgentRuntimeEnum runtime, string? loginId, string? configDirectory)
        {
            return Plan(runtime, loginId, RuntimeLoginModeEnum.ConfigDirectory, configDirectory, false);
        }

        /// <summary>
        /// Environment for a helper process (a usage probe, an identity check) that runs as the subscription login in a
        /// directory on this host: every inherited credential and selector variable removed (a null value) and the
        /// runtime's directory variables set, exactly as a launch would. No API key is read.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="directory">The login directory, already resolved on this host.</param>
        /// <returns>The variables; a null value removes the variable.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public Dictionary<string, string?> HelperEnvironment(AgentRuntimeEnum runtime, string directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            RuntimeLoginLaunchPlan plan = new RuntimeLoginLaunchPlan { Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = directory };
            plan.RemoveVariables.AddRange(Settings.InheritedCredentialVariables);
            ApplyRuntimeContract(plan, runtime, RuntimeLoginModeEnum.ConfigDirectory, directory, null);

            Dictionary<string, string?> environment = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (string name in plan.RemoveVariables) environment[name] = null;
            foreach (KeyValuePair<string, string> kvp in plan.EnvironmentOverrides) environment[kvp.Key] = kvp.Value;
            return environment;
        }

        /// <summary>
        /// Arguments a helper process of a harness must carry to keep a login in its directory's file store (Codex:
        /// <c>-c cli_auth_credentials_store="file"</c>, placed before the subcommand). Empty for every other harness.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <returns>The arguments; never null.</returns>
        public List<string> HelperArguments(AgentRuntimeEnum runtime)
        {
            if (runtime == AgentRuntimeEnum.Codex) return CodexFileStoreArguments();
            return new List<string>();
        }

        /// <summary>
        /// Refuse a bound captain's arguments that would replace the login's directory or credential store.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="arguments">The launch arguments built for the captain (before the login's own are added).</param>
        /// <exception cref="RuntimeLoginConflictException">An argument overrides the login.</exception>
        public void ValidateArguments(AgentRuntimeEnum runtime, IEnumerable<string>? arguments)
        {
            if (arguments == null) return;
            if (runtime == AgentRuntimeEnum.Antigravity)
            {
                foreach (string argument in arguments)
                {
                    // Only flags are checked: a prompt or a flag's value is free text.
                    if (String.IsNullOrEmpty(argument) || !argument.StartsWith("-", StringComparison.Ordinal)) continue;
                    if (argument.StartsWith("--print=", StringComparison.Ordinal) || argument.StartsWith("-p=", StringComparison.Ordinal)) continue;
                    if (AntigravityLoginEnvironment.OverridesIsolation(argument))
                        throw new RuntimeLoginConflictException(runtime, argument.Split('=')[0]);
                }
            }

            _BlockedArguments.TryGetValue(runtime, out List<string>? blocked);
            _BlockedArgumentFragments.TryGetValue(runtime, out List<string>? fragments);
            foreach (string argument in arguments)
            {
                if (String.IsNullOrEmpty(argument)) continue;
                if (blocked != null)
                {
                    foreach (string flag in blocked)
                    {
                        if (String.Equals(argument, flag, StringComparison.Ordinal) || argument.StartsWith(flag + "=", StringComparison.Ordinal))
                            throw new RuntimeLoginConflictException(runtime, flag);
                    }
                }

                if (fragments != null)
                {
                    foreach (string fragment in fragments)
                    {
                        if (argument.IndexOf(fragment, StringComparison.Ordinal) >= 0)
                            throw new RuntimeLoginConflictException(runtime, fragment);
                    }
                }
            }
        }

        /// <summary>
        /// Path of the API key file inside a login directory.
        /// </summary>
        /// <param name="directory">The resolved login directory.</param>
        /// <returns>The key file path.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public string ApiKeyFilePath(string directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            return Path.Combine(directory, Settings.ApiKeyFileName);
        }

        #endregion

        #region Private-Methods

        private RuntimeLoginLaunchPlan Plan(AgentRuntimeEnum runtime, string? loginId, RuntimeLoginModeEnum mode, string? configDirectory, bool requireDirectory)
        {
            RuntimeLoginLaunchPlan plan = new RuntimeLoginLaunchPlan { LoginId = String.IsNullOrWhiteSpace(loginId) ? null : loginId, Mode = mode };
            if (mode == RuntimeLoginModeEnum.HostDefault) return plan;

            if (!SupportsLogins(runtime))
                throw new RuntimeLoginUnavailableException(runtime, loginId, runtime + " captains cannot run as a runtime login; " + runtime + " accounts are configured on model endpoints.");
            if (String.IsNullOrWhiteSpace(configDirectory))
                throw new RuntimeLoginUnavailableException(runtime, loginId, "Runtime login " + loginId + " has no config directory on this host. Create the login on its host first.");

            string directory;
            try
            {
                directory = Platform.ResolveDirectory(configDirectory);
            }
            catch (ArgumentException ex)
            {
                throw new RuntimeLoginUnavailableException(runtime, loginId, UserFacingExceptionMessage.For(ex), ex);
            }

            bool exists = Directory.Exists(Platform.ToIoPath(directory));
            if (requireDirectory && !exists)
                throw new RuntimeLoginUnavailableException(runtime, loginId, "The config directory '" + directory + "' of runtime login " + loginId + " does not exist on this host. Sign in again or restore the directory; Armada does not fall back to the host default login.");

            try
            {
                Platform.EnsureNoLinks(directory);
            }
            catch (IOException ex)
            {
                throw new RuntimeLoginUnavailableException(runtime, loginId, UserFacingExceptionMessage.For(ex), ex);
            }

            plan.ConfigDirectory = directory;
            plan.AccessWarning = exists ? SafeAccessWarning(directory) : null;
            plan.RemoveVariables.AddRange(Settings.InheritedCredentialVariables);
            string? apiKey = mode == RuntimeLoginModeEnum.ApiKey ? ApplyApiKey(plan, runtime, loginId, directory) : null;
            ApplyRuntimeContract(plan, runtime, mode, directory, apiKey);
            return plan;
        }
        private void ApplyRuntimeContract(RuntimeLoginLaunchPlan plan, AgentRuntimeEnum runtime, RuntimeLoginModeEnum mode, string directory, string? apiKey)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    plan.EnvironmentOverrides["CLAUDE_CONFIG_DIR"] = directory;
                    plan.EnvironmentOverrides["CLAUDE_SECURESTORAGE_CONFIG_DIR"] = directory;
                    plan.EnvironmentOverrides["ANTHROPIC_CONFIG_DIR"] = Path.Combine(directory, "anthropic");
                    break;
                case AgentRuntimeEnum.Codex:
                    plan.EnvironmentOverrides["CODEX_HOME"] = directory;
                    plan.ExtraArguments.AddRange(CodexFileStoreArguments());
                    break;
                case AgentRuntimeEnum.Gemini:
                    plan.EnvironmentOverrides["GEMINI_CLI_HOME"] = directory;
                    if (!plan.RemoveVariables.Contains(_GeminiEncryptedStorageVariable, StringComparer.OrdinalIgnoreCase))
                        plan.RemoveVariables.Add(_GeminiEncryptedStorageVariable);
                    if (Settings.GeminiForceFileStorage) plan.EnvironmentOverrides["GEMINI_FORCE_FILE_STORAGE"] = "true";
                    break;
                case AgentRuntimeEnum.Antigravity:
                    ApplyAntigravity(plan, mode, directory, apiKey);
                    break;
                case AgentRuntimeEnum.Cursor:
                    foreach (KeyValuePair<string, string> kvp in Platform.HomeVariables(directory))
                        plan.EnvironmentOverrides[kvp.Key] = kvp.Value;
                    break;
                case AgentRuntimeEnum.OpenCode:
                    plan.EnvironmentOverrides["XDG_DATA_HOME"] = Path.Combine(directory, "data");
                    plan.EnvironmentOverrides["XDG_CONFIG_HOME"] = Path.Combine(directory, "config");
                    plan.EnvironmentOverrides["XDG_STATE_HOME"] = Path.Combine(directory, "state");
                    plan.EnvironmentOverrides["XDG_CACHE_HOME"] = Path.Combine(directory, "cache");
                    plan.ExtraArguments.Add(_OpenCodeStandaloneArgument);
                    break;
                case AgentRuntimeEnum.Pi:
                    plan.EnvironmentOverrides["PI_CODING_AGENT_DIR"] = directory;
                    break;
                case AgentRuntimeEnum.Mux:
                    plan.EnvironmentOverrides["MUX_CONFIG_DIR"] = directory;
                    break;
                default:
                    break;
            }
        }

        private static void ApplyAntigravity(RuntimeLoginLaunchPlan plan, RuntimeLoginModeEnum mode, string directory, string? apiKey)
        {
            // A real SSH_CONNECTION of this host process is kept; otherwise the contract sets a loopback placeholder.
            AntigravityLoginPlan contract = AntigravityLoginEnvironment.Plan(mode, directory, apiKey, Environment.GetEnvironmentVariable("SSH_CONNECTION"));
            foreach (string name in contract.RemoveEnvironment)
                if (!plan.RemoveVariables.Contains(name, StringComparer.OrdinalIgnoreCase)) plan.RemoveVariables.Add(name);
            plan.RemoveVariablePrefixes.AddRange(contract.RemoveEnvironmentPrefixes);
            foreach (KeyValuePair<string, string> kvp in contract.SetEnvironment) plan.EnvironmentOverrides[kvp.Key] = kvp.Value;
            plan.ExtraArguments.AddRange(contract.ExtraArguments);
            plan.RequiresAccountIsolation = contract.RequiresAccountIsolation;
        }

        private static List<string> CodexFileStoreArguments()
        {
            return new List<string> { "-c", "cli_auth_credentials_store=\"file\"" };
        }

        private string ApplyApiKey(RuntimeLoginLaunchPlan plan, AgentRuntimeEnum runtime, string? loginId, string directory)
        {
            if (!Settings.ApiKeyVariables.TryGetValue(runtime, out string? variable) || String.IsNullOrWhiteSpace(variable))
                throw new RuntimeLoginUnavailableException(runtime, loginId, runtime + " has no API key variable configured, so runtime login " + loginId + " cannot use an API key. Use a subscription login or configure the variable.");

            string keyPath = ApiKeyFilePath(directory);
            string text;
            try
            {
                text = Platform.ReadPrivateFile(keyPath, Settings.MaxApiKeyFileBytes);
            }
            catch (FileNotFoundException ex)
            {
                throw new RuntimeLoginUnavailableException(runtime, loginId, "Runtime login " + loginId + " has no API key stored on this host. Set the key again.", ex);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)
            {
                throw new RuntimeLoginUnavailableException(runtime, loginId, "The API key of runtime login " + loginId + " cannot be read on this host: " + ex.GetType().Name + ".", ex);
            }

            string key = text.Trim();
            if (key.Length == 0)
                throw new RuntimeLoginUnavailableException(runtime, loginId, "The API key file of runtime login " + loginId + " is empty. Set the key again.");

            plan.EnvironmentOverrides[variable] = key;
            plan.SensitiveVariables.Add(variable);
            return key;
        }

        private string? SafeAccessWarning(string directory)
        {
            try
            {
                return Platform.AccessWarning(directory);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is PlatformNotSupportedException || ex is InvalidOperationException)
            {
                return null;
            }
        }

        private static Dictionary<AgentRuntimeEnum, List<string>> DefaultBlockedArguments()
        {
            return new Dictionary<AgentRuntimeEnum, List<string>>
            {
                [AgentRuntimeEnum.ClaudeCode] = new List<string> { "--settings" },
                [AgentRuntimeEnum.Mux] = new List<string> { "--config-dir" }
            };
        }

        private static Dictionary<AgentRuntimeEnum, List<string>> DefaultBlockedArgumentFragments()
        {
            return new Dictionary<AgentRuntimeEnum, List<string>>
            {
                [AgentRuntimeEnum.Codex] = new List<string> { "cli_auth_credentials_store", "forced_login_method" }
            };
        }

        #endregion
    }
}
