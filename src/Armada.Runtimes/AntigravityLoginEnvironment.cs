namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;

    /// <summary>
    /// The Antigravity (<c>agy</c>) login contract, as a plan the shared runtime-login planner applies to a launch. Verified
    /// on <c>agy</c> 1.5.18 (docs/runtime-logins/CLI_VERIFICATION_1.6.0.md) and carried over from the contract checked on
    /// 1.5.7:
    /// <list type="bullet">
    /// <item>Host default: nothing changes (1.5.0 behavior).</item>
    /// <item>Google account (<see cref="RuntimeLoginModeEnum.ConfigDirectory"/>): <c>--gemini_dir &lt;dir&gt;</c>,
    /// <c>AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true</c> (1.5.18 ignores the SSH indicator on macOS and would otherwise use the
    /// shared OS keyring), a nonempty <c>SSH_CONNECTION</c> (keeps a real one, else a placeholder; what 1.5.7 needs),
    /// <c>AGY_CLI_DISABLE_AUTO_UPDATE=true</c>, inherited provider credentials removed, and
    /// <c>--settings {"modelProvider":""}</c> so the native provider is used.</item>
    /// <item>API key (<see cref="RuntimeLoginModeEnum.ApiKey"/>): <c>--gemini_dir &lt;dir&gt;</c>, <c>GEMINI_API_KEY</c>
    /// in the child environment only, and <c>--settings {"modelProvider":"gemini"}</c>.</item>
    /// </list>
    /// Tools a Google-account session starts inherit the SSH indicator, which can change how they detect a remote session.
    /// </summary>
    public static class AntigravityLoginEnvironment
    {
        #region Public-Members

        /// <summary>
        /// SSH_CONNECTION value used when the launch has none (loopback, so nothing treats it as a real peer).
        /// </summary>
        public const string PlaceholderSshConnection = "127.0.0.1 1 127.0.0.1 22";

        /// <summary>
        /// Variable that makes <c>agy</c> 1.5.18 keep the Google token in the profile directory instead of the OS keyring.
        /// </summary>
        public const string ForceFileTokenStorageVariable = "AGY_CLI_FORCE_FILE_TOKEN_STORAGE";

        /// <summary>
        /// Variable that disables the <c>agy</c> auto-updater.
        /// </summary>
        public const string DisableAutoUpdateVariable = "AGY_CLI_DISABLE_AUTO_UPDATE";

        /// <summary>
        /// Relative path of the Google token file inside a profile directory (not observed on 1.5.18 without a sign-in).
        /// </summary>
        public static readonly string TokenFileRelativePath = Path.Combine("antigravity-cli", "antigravity-oauth-token");

        /// <summary>
        /// Relative path of the profile's persisted settings.
        /// </summary>
        public static readonly string SettingsRelativePath = Path.Combine("antigravity-cli", "settings.json");

        /// <summary>
        /// Relative path of the profile's MCP server file. <c>agy</c> reads MCP servers from here and nowhere else.
        /// </summary>
        public static readonly string McpConfigRelativePath = Path.Combine("config", "mcp_config.json");

        /// <summary>
        /// Exact inherited variable names removed for every login launch: credentials and account selectors that would
        /// point <c>agy</c> at another account.
        /// </summary>
        public static readonly IReadOnlyList<string> StrippedVariables = new List<string>
        {
            "GEMINI_API_KEY", "GOOGLE_API_KEY", "GOOGLE_APPLICATION_CREDENTIALS", "AGY_ACCOUNT", "AGY_ADC_AUTH"
        };

        /// <summary>
        /// Prefixes of inherited variables removed for every login launch (<c>ANTIGRAVITY_GEMINI_DIR</c> and
        /// <c>ANTIGRAVITY_APP_DATA_DIR</c> would move the profile; gateway and CDE variables select another provider).
        /// </summary>
        public static readonly IReadOnlyList<string> StrippedPrefixes = new List<string>
        {
            "ANTIGRAVITY_", "AGY_LLM_GATEWAY_", "AGY_CDE_"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the plan for one launch.
        /// </summary>
        /// <param name="mode">The login's mode.</param>
        /// <param name="profileDirectory">The login's directory on this host (required unless <paramref name="mode"/> is HostDefault).</param>
        /// <param name="apiKey">The API key read on this host (required for <see cref="RuntimeLoginModeEnum.ApiKey"/>).</param>
        /// <param name="inheritedSshConnection">The launch's current SSH_CONNECTION, kept when nonempty.</param>
        /// <returns>The plan; empty for the host default.</returns>
        /// <exception cref="ArgumentNullException">The directory, or for an API-key login the key, is missing.</exception>
        public static AntigravityLoginPlan Plan(RuntimeLoginModeEnum mode, string? profileDirectory, string? apiKey, string? inheritedSshConnection)
        {
            AntigravityLoginPlan plan = new AntigravityLoginPlan();
            if (mode == RuntimeLoginModeEnum.HostDefault) return plan;
            if (String.IsNullOrWhiteSpace(profileDirectory)) throw new ArgumentNullException(nameof(profileDirectory));

            plan.ProfileDirectory = profileDirectory;
            plan.RemoveEnvironment.AddRange(StrippedVariables);
            plan.RemoveEnvironmentPrefixes.AddRange(StrippedPrefixes);
            plan.ExtraArguments.Add("--gemini_dir");
            plan.ExtraArguments.Add(profileDirectory!);
            plan.SetEnvironment[DisableAutoUpdateVariable] = "true";

            JsonObject overrides = new JsonObject();
            if (mode == RuntimeLoginModeEnum.ApiKey)
            {
                if (String.IsNullOrWhiteSpace(apiKey)) throw new ArgumentNullException(nameof(apiKey));
                plan.SetEnvironment["GEMINI_API_KEY"] = apiKey!;
                overrides["modelProvider"] = "gemini";
            }
            else
            {
                plan.RequiresAccountIsolation = true;
                plan.SetEnvironment[ForceFileTokenStorageVariable] = "true";
                plan.SetEnvironment["SSH_CONNECTION"] = String.IsNullOrWhiteSpace(inheritedSshConnection) ? PlaceholderSshConnection : inheritedSshConnection!;
                overrides["modelProvider"] = "";
            }

            plan.ExtraArguments.Add("--settings");
            plan.ExtraArguments.Add(overrides.ToJsonString());
            return plan;
        }

        /// <summary>
        /// The MCP server file <c>agy</c> loads for a profile.
        /// </summary>
        /// <param name="profileDirectory">A login's directory, or null for the host's own profile (<c>~/.gemini</c>).</param>
        /// <returns>Absolute path.</returns>
        public static string McpConfigPath(string? profileDirectory)
        {
            string directory = !String.IsNullOrWhiteSpace(profileDirectory)
                ? profileDirectory
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini");
            return Path.Combine(directory, McpConfigRelativePath);
        }

        /// <summary>
        /// Whether a captain-supplied argument would override the login's isolation (directory, provider, settings,
        /// flag files, remote agents, the updater). Such arguments are rejected for login launches.
        /// </summary>
        /// <param name="argument">One argument.</param>
        /// <returns>True when the argument must be rejected.</returns>
        /// <exception cref="ArgumentNullException">argument is null.</exception>
        public static bool OverridesIsolation(string argument)
        {
            if (argument == null) throw new ArgumentNullException(nameof(argument));
            string name = argument.TrimStart('-');
            int equals = name.IndexOf('=');
            if (equals >= 0) name = name.Substring(0, equals);
            name = name.Replace('_', '-');
            switch (name)
            {
                case "gemini-dir":
                case "app-data-dir":
                case "cli-dir-name":
                case "config-rel-dir":
                case "product":
                case "settings":
                case "remote-agent":
                case "remote-control":
                case "flagfile":
                case "undefok":
                case "bg-updater":
                case "release-base-url":
                case "update":
                case "install":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Rewrite the profile's persisted <c>modelProvider</c> to match the login: removed for a Google account, "gemini"
        /// for an API key. Other settings are kept. The session-only <c>--settings</c> override already wins; this keeps an
        /// interactive <c>agy --gemini_dir</c> session in the directory consistent with the login.
        /// </summary>
        /// <param name="profileDirectory">The login's directory.</param>
        /// <param name="mode">The login's mode; HostDefault does nothing.</param>
        /// <exception cref="ArgumentNullException">profileDirectory is null or empty.</exception>
        /// <exception cref="InvalidDataException">The settings file is not a JSON object.</exception>
        public static void AlignPersistedProvider(string profileDirectory, RuntimeLoginModeEnum mode)
        {
            if (String.IsNullOrWhiteSpace(profileDirectory)) throw new ArgumentNullException(nameof(profileDirectory));
            if (mode == RuntimeLoginModeEnum.HostDefault) return;

            string path = Path.Combine(profileDirectory, SettingsRelativePath);
            JsonObject settings;
            if (File.Exists(path))
            {
                JsonNode? parsed;
                try { parsed = JsonNode.Parse(File.ReadAllText(path)); }
                catch (System.Text.Json.JsonException ex) { throw new InvalidDataException("Antigravity settings must be a JSON object.", ex); }
                settings = parsed as JsonObject ?? throw new InvalidDataException("Antigravity settings must be a JSON object.");
            }
            else
            {
                settings = new JsonObject();
            }

            if (mode == RuntimeLoginModeEnum.ApiKey) settings["modelProvider"] = "gemini";
            else settings.Remove("modelProvider");

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + ".tmp";
            File.WriteAllText(temp, settings.ToJsonString());
            File.Move(temp, path, true);
        }

        #endregion
    }
}
