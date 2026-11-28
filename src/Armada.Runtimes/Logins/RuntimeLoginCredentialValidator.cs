namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Text.Json;
    using Armada.Core.Enums;

    /// <summary>
    /// The authentication artifact of each harness that can be imported (ML-3.11) and the minimum shape it must have.
    /// Errors never include the input, which is a credential. Thread safe (stateless).
    /// </summary>
    public static class RuntimeLoginCredentialValidator
    {
        #region Public-Members

        /// <summary>
        /// Largest credential accepted, in bytes (1 MiB).
        /// </summary>
        public static int MaxCredentialBytes { get; set; } = 1024 * 1024;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Path of a harness's authentication artifact relative to a login directory, or null when the harness cannot be
        /// imported (Cursor, OpenCode, Pi).
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <returns>The relative path, or null.</returns>
        public static string? ArtifactPath(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode: return ClaudeCredentialStore.CredentialFileName;
                case AgentRuntimeEnum.Codex: return "auth.json";
                case AgentRuntimeEnum.Gemini: return Path.Combine(".gemini", "oauth_creds.json");
                case AgentRuntimeEnum.Antigravity: return AntigravityLoginEnvironment.TokenFileRelativePath;
                case AgentRuntimeEnum.Mux: return "endpoints.json";
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Pi:
                case AgentRuntimeEnum.ApiEndpoint:
                case AgentRuntimeEnum.Custom:
                default:
                    return null;
            }
        }

        /// <summary>
        /// Check that text is a harness's credential: Claude Code a <c>claudeAiOauth</c> with access and refresh tokens; Codex
        /// an API key or <c>tokens</c> with access and refresh tokens; Gemini a refresh token; Antigravity an
        /// <c>auth_method</c> of consumer or gcp with a token pair; Mux at least one endpoint with a name, adapter type and
        /// model.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="text">The credential text.</param>
        /// <exception cref="ArgumentNullException">text is null.</exception>
        /// <exception cref="InvalidDataException">The text is too large, not JSON, or not this harness's credential.</exception>
        public static void Validate(AgentRuntimeEnum runtime, string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (text.Length > MaxCredentialBytes) throw new InvalidDataException("Credential files must be smaller than " + MaxCredentialBytes + " bytes.");
            bool valid;
            try
            {
                switch (runtime)
                {
                    case AgentRuntimeEnum.ClaudeCode:
                        ClaudeCredentialDocument? claude = JsonSerializer.Deserialize<ClaudeCredentialDocument>(text);
                        valid = Has(claude?.ClaudeAiOauth?.AccessToken) && Has(claude?.ClaudeAiOauth?.RefreshToken);
                        break;
                    case AgentRuntimeEnum.Codex:
                        CodexAuthDocument? codex = JsonSerializer.Deserialize<CodexAuthDocument>(text);
                        valid = Has(codex?.OpenAiApiKey) || (Has(codex?.Tokens?.AccessToken) && Has(codex?.Tokens?.RefreshToken));
                        break;
                    case AgentRuntimeEnum.Gemini:
                        GeminiOAuthCredentials? gemini = JsonSerializer.Deserialize<GeminiOAuthCredentials>(text);
                        valid = Has(gemini?.RefreshToken);
                        break;
                    case AgentRuntimeEnum.Antigravity:
                        AntigravityTokenDocument? agy = JsonSerializer.Deserialize<AntigravityTokenDocument>(text);
                        valid = (String.Equals(agy?.AuthMethod, "consumer", StringComparison.Ordinal) || String.Equals(agy?.AuthMethod, "gcp", StringComparison.Ordinal))
                            && Has(agy?.Token?.AccessToken) && Has(agy?.Token?.RefreshToken);
                        break;
                    case AgentRuntimeEnum.Mux:
                        MuxEndpointsDocument? mux = JsonSerializer.Deserialize<MuxEndpointsDocument>(text);
                        valid = mux?.Endpoints != null && mux.Endpoints.Count > 0
                            && mux.Endpoints.TrueForAll(e => e != null && Has(e.Name) && Has(e.AdapterType) && Has(e.Model));
                        break;
                    case AgentRuntimeEnum.Cursor:
                    case AgentRuntimeEnum.OpenCode:
                    case AgentRuntimeEnum.Pi:
                    case AgentRuntimeEnum.ApiEndpoint:
                    case AgentRuntimeEnum.Custom:
                    default:
                        valid = false;
                        break;
                }
            }
            catch (JsonException)
            {
                throw new InvalidDataException("The credential file is not valid JSON, or a field has the wrong type.");
            }

            if (!valid)
                throw new InvalidDataException("This file does not contain a valid " + runtime + " credential. Import the harness's own credential file, or sign in instead.");
        }

        #endregion

        #region Private-Methods

        private static bool Has(string? value)
        {
            return !String.IsNullOrWhiteSpace(value);
        }

        #endregion
    }
}
