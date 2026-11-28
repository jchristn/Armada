namespace Armada.Core.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// How a host launches captains bound to a runtime login: which inherited credential and selector variables are
    /// removed before the login's own are applied, where an API key is kept inside a login directory, and which variable
    /// carries the key for each harness. Defaults reproduce the verified contracts; operators can extend the lists when a
    /// vendor adds a variable. Not thread safe; configure before launches start.
    /// </summary>
    public class RuntimeLoginLaunchSettings
    {
        #region Public-Members

        /// <summary>
        /// Environment variables removed from a bound captain's inherited environment (the Admiral's or Harbor's process
        /// environment) before the login's variables are applied, so a key or token on the host can never leak into a
        /// login. Captains with no login (host default) keep 1.5.0 behavior and are not stripped. Null resets to
        /// <see cref="DefaultInheritedCredentialVariables"/>; names are compared case-insensitively on Windows.
        /// </summary>
        [Armada.Core.Services.CollectionBound(Armada.Core.Services.CollectionLimits.MaxConfigItems, Reason = "Configured variable names; at most 256 (CollectionLimits.MaxConfigItems)")]
        public List<string> InheritedCredentialVariables
        {
            get => _InheritedCredentialVariables;
            set => _InheritedCredentialVariables = Clean(value ?? new List<string>(DefaultInheritedCredentialVariables));
        }

        /// <summary>
        /// File name of the owner-only API key file inside an API-key login's directory. Default "armada-api-key". Must be
        /// a plain file name (no directory separators).
        /// </summary>
        /// <exception cref="ArgumentException">The value is empty or contains a directory separator.</exception>
        public string ApiKeyFileName
        {
            get => _ApiKeyFileName;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("ApiKeyFileName must not be empty.", nameof(ApiKeyFileName));
                string trimmed = value.Trim();
                if (trimmed.IndexOf('/') >= 0 || trimmed.IndexOf('\\') >= 0 || trimmed == "." || trimmed == "..")
                    throw new ArgumentException("ApiKeyFileName must be a plain file name.", nameof(ApiKeyFileName));
                _ApiKeyFileName = trimmed;
            }
        }

        /// <summary>
        /// Largest API key file read at launch, in bytes. Default 65536, minimum 64, maximum 1048576.
        /// </summary>
        public int MaxApiKeyFileBytes
        {
            get => _MaxApiKeyFileBytes;
            set => _MaxApiKeyFileBytes = value < 64 ? 64 : (value > 1048576 ? 1048576 : value);
        }

        /// <summary>
        /// Environment variable that carries an API-key login's key, per harness. A harness missing from the map does not
        /// support API-key logins and such a launch fails with a clear message. Defaults: Claude Code ANTHROPIC_API_KEY,
        /// Codex OPENAI_API_KEY (also written to the login's auth.json), Gemini and Antigravity GEMINI_API_KEY, Cursor
        /// CURSOR_API_KEY. OpenCode, Pi and Mux have no default: each reads a different variable per model provider
        /// (for example ANTHROPIC_API_KEY, OPENAI_API_KEY or GEMINI_API_KEY), so an operator who wants an API-key login for
        /// one of them adds the provider's variable here; until then creating such a login is refused with a 400.
        /// Null resets to the defaults.
        /// </summary>
        [Armada.Core.Services.CollectionBound(32, Reason = "At most one entry per AgentRuntimeEnum value")]
        public Dictionary<AgentRuntimeEnum, string> ApiKeyVariables
        {
            get => _ApiKeyVariables;
            set => _ApiKeyVariables = value != null ? new Dictionary<AgentRuntimeEnum, string>(value) : DefaultApiKeyVariables();
        }

        /// <summary>
        /// Whether a Gemini login sets GEMINI_FORCE_FILE_STORAGE=true so any keychain-backed Gemini storage falls back to a
        /// file inside the login directory instead of the shared OS keychain item. Default true.
        /// </summary>
        public bool GeminiForceFileStorage { get; set; } = true;

        /// <summary>
        /// The verified inherited credential and selector variables (Anthropic, Claude Code, OpenAI, Codex, Gemini, Google,
        /// Mux and Antigravity).
        /// </summary>
        public static IReadOnlyList<string> DefaultInheritedCredentialVariables { get; } = new List<string>
        {
            "ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_BASE_URL", "ANTHROPIC_CUSTOM_HEADERS",
            "ANTHROPIC_CONFIG_DIR", "ANTHROPIC_PROFILE", "ANTHROPIC_FEDERATION_RULE_ID", "ANTHROPIC_ORGANIZATION_ID",
            "ANTHROPIC_IDENTITY_TOKEN", "ANTHROPIC_IDENTITY_TOKEN_FILE", "CLAUDE_CODE_FEDERATION_CACHE_DIR",
            "CLAUDE_SECURESTORAGE_CONFIG_DIR",
            "CLAUDE_CODE_OAUTH_TOKEN", "CLAUDE_CODE_OAUTH_TOKEN_FILE_DESCRIPTOR", "CLAUDE_CODE_API_KEY_FILE_DESCRIPTOR",
            "CLAUDE_CODE_USE_BEDROCK", "CLAUDE_CODE_USE_VERTEX", "CLAUDE_CODE_USE_FOUNDRY", "CLAUDE_CONFIG_DIR",
            "OPENAI_API_KEY", "OPENAI_BASE_URL", "CODEX_API_KEY", "CODEX_HOME", "CODEX_ACCESS_TOKEN",
            "GEMINI_API_KEY", "GOOGLE_API_KEY", "GOOGLE_APPLICATION_CREDENTIALS", "GOOGLE_CLOUD_ACCESS_TOKEN",
            "GOOGLE_GENAI_USE_VERTEXAI", "GOOGLE_GENAI_USE_GCA", "GOOGLE_GEMINI_BASE_URL", "GEMINI_CLI_HOME",
            "GEMINI_FORCE_ENCRYPTED_FILE_STORAGE", "GEMINI_FORCE_FILE_STORAGE", "MUX_CONFIG_DIR",
            "CURSOR_API_KEY", "PI_CODING_AGENT_DIR",
            "AGY_ADC_AUTH", "AGY_ACCOUNT", "AGY_LLM_GATEWAY_API_KEY", "AGY_LLM_GATEWAY_URL", "AGY_LLM_GATEWAY_HEADERS",
            "AGY_CDE_ENTERPRISE_AUTH", "AGY_CDE_SEAMLESS_AUTH", "ANTIGRAVITY_GEMINI_DIR", "ANTIGRAVITY_CONFIG_REL_DIR",
            "ANTIGRAVITY_APP_DATA_DIR", "ANTIGRAVITY_CREDENTIAL_SCOPE"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a harness picks its API key variable by model provider rather than reading one fixed variable (OpenCode,
        /// Pi and Mux), so Armada cannot choose a default for it.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <returns>True for OpenCode, Pi and Mux.</returns>
        public static bool ChoosesKeyByProvider(AgentRuntimeEnum runtime)
        {
            return runtime == AgentRuntimeEnum.OpenCode || runtime == AgentRuntimeEnum.Pi || runtime == AgentRuntimeEnum.Mux;
        }

        #endregion

        #region Private-Members

        private List<string> _InheritedCredentialVariables = new List<string>(DefaultInheritedCredentialVariables);
        private string _ApiKeyFileName = "armada-api-key";
        private int _MaxApiKeyFileBytes = 65536;
        private Dictionary<AgentRuntimeEnum, string> _ApiKeyVariables = DefaultApiKeyVariables();

        #endregion

        #region Private-Methods

        private static Dictionary<AgentRuntimeEnum, string> DefaultApiKeyVariables()
        {
            return new Dictionary<AgentRuntimeEnum, string>
            {
                [AgentRuntimeEnum.ClaudeCode] = "ANTHROPIC_API_KEY",
                [AgentRuntimeEnum.Codex] = "OPENAI_API_KEY",
                [AgentRuntimeEnum.Gemini] = "GEMINI_API_KEY",
                [AgentRuntimeEnum.Antigravity] = "GEMINI_API_KEY",
                [AgentRuntimeEnum.Cursor] = "CURSOR_API_KEY"
            };
        }

        private static List<string> Clean(List<string> values)
        {
            List<string> cleaned = new List<string>();
            foreach (string value in values)
            {
                if (String.IsNullOrWhiteSpace(value)) continue;
                string trimmed = value.Trim();
                if (!cleaned.Contains(trimmed, StringComparer.OrdinalIgnoreCase)) cleaned.Add(trimmed);
            }
            return cleaned;
        }

        #endregion
    }
}
