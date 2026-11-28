namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// The only place that knows each harness's login variables. Given a captain's runtime and its resolved login, it
    /// builds the <see cref="RuntimeLoginLaunchPlan"/> that points the harness at the login's config directory (or API key)
    /// on this host:
    /// <list type="bullet">
    /// <item>Claude Code: CLAUDE_CONFIG_DIR and CLAUDE_SECURESTORAGE_CONFIG_DIR set to the directory, ANTHROPIC_CONFIG_DIR set
    /// to <c>&lt;dir&gt;/anthropic</c> so an expired subscription cannot fall back to an unrelated login.</item>
    /// <item>Codex: CODEX_HOME set to the directory, plus <c>-c cli_auth_credentials_store="file"</c> so the login never goes
    /// to an OS credential store.</item>
    /// <item>Gemini: GEMINI_CLI_HOME set to the directory; GEMINI_FORCE_FILE_STORAGE=true (Gemini CLI 0.68.0 honors it in its
    /// keychain service, which then keeps any keychain-backed secret in <c>&lt;dir&gt;/.gemini</c>; the Google sign-in itself
    /// is the file <c>&lt;dir&gt;/.gemini/oauth_creds.json</c>).</item>
    /// <item>Cursor: HOME (and USERPROFILE on Windows) set to the directory.</item>
    /// <item>OpenCode: XDG_DATA_HOME and XDG_CONFIG_HOME set to <c>&lt;dir&gt;/data</c> and <c>&lt;dir&gt;/config</c>.</item>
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
        /// <returns>True for Claude Code, Codex, Gemini, Cursor, OpenCode, Pi and Mux.</returns>
        public static bool SupportsLogins(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Pi:
                case AgentRuntimeEnum.Mux:
                    return true;
                case AgentRuntimeEnum.Antigravity:
                    // Antigravity logins follow AntigravityLoginEnvironment, applied by the Antigravity runtime itself.
                    return false;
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
                throw new RuntimeLoginUnavailableException(runtime, loginId, ex.Message, ex);
            }

            if (!Directory.Exists(Platform.ToIoPath(directory)))
                throw new RuntimeLoginUnavailableException(runtime, loginId, "The config directory '" + directory + "' of runtime login " + loginId + " does not exist on this host. Sign in again or restore the directory; Armada does not fall back to the host default login.");

            try
            {
                Platform.EnsureNoLinks(directory);
            }
            catch (IOException ex)
            {
                throw new RuntimeLoginUnavailableException(runtime, loginId, ex.Message, ex);
            }

            plan.ConfigDirectory = directory;
            plan.AccessWarning = SafeAccessWarning(directory);
            plan.RemoveVariables.AddRange(Settings.InheritedCredentialVariables);
            ApplyRuntimeContract(plan, runtime, directory);

            if (mode == RuntimeLoginModeEnum.ApiKey) ApplyApiKey(plan, runtime, loginId, directory);
            return plan;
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

        private void ApplyRuntimeContract(RuntimeLoginLaunchPlan plan, AgentRuntimeEnum runtime, string directory)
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
                    plan.ExtraArguments.Add("-c");
                    plan.ExtraArguments.Add("cli_auth_credentials_store=\"file\"");
                    break;
                case AgentRuntimeEnum.Gemini:
                    plan.EnvironmentOverrides["GEMINI_CLI_HOME"] = directory;
                    if (Settings.GeminiForceFileStorage) plan.EnvironmentOverrides["GEMINI_FORCE_FILE_STORAGE"] = "true";
                    break;
                case AgentRuntimeEnum.Cursor:
                    foreach (KeyValuePair<string, string> kvp in Platform.HomeVariables(directory))
                        plan.EnvironmentOverrides[kvp.Key] = kvp.Value;
                    break;
                case AgentRuntimeEnum.OpenCode:
                    plan.EnvironmentOverrides["XDG_DATA_HOME"] = Path.Combine(directory, "data");
                    plan.EnvironmentOverrides["XDG_CONFIG_HOME"] = Path.Combine(directory, "config");
                    break;
                case AgentRuntimeEnum.Pi:
                    plan.EnvironmentOverrides["PI_CODING_AGENT_DIR"] = directory;
                    break;
                case AgentRuntimeEnum.Mux:
                    plan.EnvironmentOverrides["MUX_CONFIG_DIR"] = directory;
                    break;
                case AgentRuntimeEnum.Antigravity:
                default:
                    break;
            }
        }

        private void ApplyApiKey(RuntimeLoginLaunchPlan plan, AgentRuntimeEnum runtime, string? loginId, string directory)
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
