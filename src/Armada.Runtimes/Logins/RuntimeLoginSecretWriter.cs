namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Services;

    /// <summary>
    /// Host-side write of an API-key login's key (ML-2.18): the Admiral host's local equivalent of the Harbor
    /// <c>runtimeLoginSetSecret</c> message, and the Harbor's handler for it. Creates the login directory owner-only, writes
    /// the key file (and, for Codex, its <c>auth.json</c> in API-key form) atomically with owner-only access, and returns only
    /// the preview. Rotation needs the login to be idle on this host: it takes the login's exclusive lease and refuses with
    /// <see cref="RuntimeLoginBusyException"/> while a launch or usage check holds it. The key is never logged. Thread safe.
    /// </summary>
    public class RuntimeLoginSecretWriter
    {
        #region Public-Members

        /// <summary>
        /// The planner whose settings and platform decide the key file and its access.
        /// </summary>
        public RuntimeLoginEnvironmentPlanner Planner { get; }

        /// <summary>
        /// Leases of this host's logins.
        /// </summary>
        public RuntimeLoginLeases Leases { get; }

        /// <summary>
        /// Largest key accepted, in characters. Default 16384, minimum 16.
        /// </summary>
        public int MaxApiKeyLength
        {
            get => _MaxApiKeyLength;
            set => _MaxApiKeyLength = value < 16 ? 16 : value;
        }

        #endregion

        #region Private-Members

        private int _MaxApiKeyLength = 16384;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="planner">The planner, or null for <see cref="RuntimeLoginHost.Planner"/>.</param>
        /// <param name="leases">The host's leases, or null for <see cref="RuntimeLoginHost.Leases"/>.</param>
        public RuntimeLoginSecretWriter(RuntimeLoginEnvironmentPlanner? planner = null, RuntimeLoginLeases? leases = null)
        {
            Planner = planner ?? RuntimeLoginHost.Planner;
            Leases = leases ?? RuntimeLoginHost.Leases;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store or remove a login's API key on this host.
        /// </summary>
        /// <param name="runtime">The login's runtime.</param>
        /// <param name="loginId">The login (rlg_ prefix).</param>
        /// <param name="configDirectory">The login directory as written on this host.</param>
        /// <param name="apiKey">The key, or null to remove the stored key.</param>
        /// <returns>The preview, resolved directory and any access warning.</returns>
        /// <exception cref="ArgumentNullException">loginId or configDirectory is null or empty.</exception>
        /// <exception cref="ArgumentException">The directory is invalid on this host, or the key is empty, too long or has line
        /// breaks.</exception>
        /// <exception cref="RuntimeLoginBusyException">The login is in use on this host.</exception>
        /// <exception cref="IOException">The directory or file cannot be written, or the path traverses a link.</exception>
        public RuntimeLoginSecretWriteResult Write(AgentRuntimeEnum runtime, string loginId, string configDirectory, string? apiKey)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            if (String.IsNullOrWhiteSpace(configDirectory)) throw new ArgumentNullException(nameof(configDirectory));
            string? key = apiKey?.Trim();
            if (key != null)
            {
                if (key.Length == 0) throw new ArgumentException("The API key is empty.", nameof(apiKey));
                if (key.Length > _MaxApiKeyLength) throw new ArgumentException("The API key is longer than " + _MaxApiKeyLength + " characters.", nameof(apiKey));
                if (key.IndexOf('\n') >= 0 || key.IndexOf('\r') >= 0) throw new ArgumentException("The API key must be a single line.", nameof(apiKey));
            }

            string directory = Planner.Platform.ResolveDirectory(configDirectory);
            if (!Leases.TryAcquireExclusive(loginId, out IDisposable? lease) || lease == null)
                throw new RuntimeLoginBusyException(loginId, "set API key", null);

            using (lease)
            {
                Planner.Platform.CreateLoginDirectory(directory);
                string keyPath = Planner.ApiKeyFilePath(directory);
                if (key == null)
                {
                    Planner.Platform.EnsureNoLinks(keyPath);
                    if (File.Exists(keyPath)) File.Delete(keyPath);
                    if (runtime == AgentRuntimeEnum.Codex) RemoveCodexApiKeyAuth(Path.Combine(directory, "auth.json"));
                }
                else
                {
                    Planner.Platform.WritePrivateFile(keyPath, key);
                    if (runtime == AgentRuntimeEnum.Codex)
                    {
                        CodexApiKeyAuthFile auth = new CodexApiKeyAuthFile { OpenAiApiKey = key };
                        Planner.Platform.WritePrivateFile(Path.Combine(directory, "auth.json"), JsonSerializer.Serialize(auth));
                    }
                }

                return new RuntimeLoginSecretWriteResult
                {
                    ApiKeyPreview = key == null ? null : (key.Length > 4 ? key.Substring(key.Length - 4) : key),
                    ResolvedDirectory = directory,
                    Warning = Planner.Platform.AccessWarning(directory)
                };
            }
        }

        /// <summary>
        /// Handle a Harbor <c>runtimeLoginSetSecret</c> request on this host, turning every failure into a result without the
        /// key.
        /// </summary>
        /// <param name="request">The request.</param>
        /// <returns>The result to send back.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public HarborRuntimeLoginSetSecretResult Handle(HarborRuntimeLoginSetSecretRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            HarborRuntimeLoginSetSecretResult result = new HarborRuntimeLoginSetSecretResult { RequestId = request.RequestId, CorrelationId = request.CorrelationId };
            AgentRuntimeEnum? runtime = request.RuntimeType;
            if (runtime == null)
            {
                result.Error = "Unknown runtime '" + request.Runtime + "'.";
                return result;
            }

            try
            {
                RuntimeLoginSecretWriteResult written = Write(runtime.Value, request.LoginId, request.ConfigDirectory, request.ApiKey);
                result.Success = true;
                result.ApiKeyPreview = written.ApiKeyPreview;
                result.ResolvedDirectory = written.ResolvedDirectory;
                result.Warning = written.Warning;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException || ex is RuntimeLoginBusyException)
            {
                result.Error = ex.Message;
            }

            return result;
        }

        #endregion

        #region Private-Methods

        private void RemoveCodexApiKeyAuth(string authPath)
        {
            // Codex reads OPENAI_API_KEY from auth.json, so a removed key must not survive there; a subscription sign-in
            // (tokens) in the same file is left alone.
            if (!File.Exists(authPath)) return;
            Planner.Platform.EnsureNoLinks(authPath);
            CodexAuthDocument? document;
            try
            {
                document = JsonSerializer.Deserialize<CodexAuthDocument>(Planner.Platform.ReadPrivateFile(authPath, 1024 * 1024));
            }
            catch (JsonException)
            {
                return;
            }
            catch (InvalidDataException)
            {
                return;
            }

            if (document != null && !String.IsNullOrWhiteSpace(document.OpenAiApiKey) && document.Tokens == null) File.Delete(authPath);
        }

        #endregion
    }
}
