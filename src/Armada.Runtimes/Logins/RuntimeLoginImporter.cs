namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Imports a credential into a login's directory on this host (ML-3.11), ported from Kameo's import contract: only the
    /// authentication artifact is copied (Claude Code <c>.credentials.json</c>, or on macOS the default Keychain item, into
    /// the file and the login's scoped item; Codex <c>auth.json</c>; Gemini <c>.gemini/oauth_creds.json</c> plus the
    /// account list <c>.gemini/google_accounts.json</c>, which names the account and holds no credential; Antigravity
    /// <c>antigravity-cli/antigravity-oauth-token</c>; Mux <c>endpoints.json</c>), never hooks, settings, history or plugins.
    /// The source is only read, never moved or edited; a source or target that passes through a symbolic link or reparse
    /// point is refused; the shape is checked before anything is written; and the write is atomic and owner-only. The login's
    /// exclusive lease is held throughout, so an import is refused while a launch or usage check uses the login. A sign-in
    /// kept only in an OS store Armada cannot read safely (Codex or Antigravity in a keyring) is refused with "sign in
    /// instead". Thread safe.
    /// </summary>
    public class RuntimeLoginImporter
    {
        #region Public-Members

        /// <summary>
        /// The planner whose platform resolves and protects paths.
        /// </summary>
        public RuntimeLoginEnvironmentPlanner Planner { get; }

        /// <summary>
        /// The host's login leases.
        /// </summary>
        public RuntimeLoginLeases Leases { get; }

        /// <summary>
        /// The Claude Code Keychain bridge (macOS). Default <see cref="ClaudeKeychainBridge.Default"/>; tests use a fake.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public ClaudeKeychainBridge KeychainBridge
        {
            get => _KeychainBridge;
            set => _KeychainBridge = value ?? throw new ArgumentNullException(nameof(KeychainBridge));
        }

        /// <summary>
        /// Reads a host environment variable (CLAUDE_CONFIG_DIR, CODEX_HOME, GEMINI_CLI_HOME, MUX_CONFIG_DIR for the current
        /// login's location). Default the process environment.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<string, string?> EnvironmentLookup
        {
            get => _EnvironmentLookup;
            set => _EnvironmentLookup = value ?? throw new ArgumentNullException(nameof(EnvironmentLookup));
        }

        #endregion

        #region Private-Members

        private static readonly string _SignInInstead = "Sign in instead: open this login's sign-in instructions.";
        private ClaudeKeychainBridge _KeychainBridge = ClaudeKeychainBridge.Default;
        private Func<string, string?> _EnvironmentLookup = Environment.GetEnvironmentVariable;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="planner">The planner, or null for <see cref="RuntimeLoginHost.Planner"/>.</param>
        /// <param name="leases">The host's leases, or null for <see cref="RuntimeLoginHost.Leases"/>.</param>
        public RuntimeLoginImporter(RuntimeLoginEnvironmentPlanner? planner = null, RuntimeLoginLeases? leases = null)
        {
            Planner = planner ?? RuntimeLoginHost.Planner;
            Leases = leases ?? RuntimeLoginHost.Leases;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The host default location of a harness's credential for the current user, or null when the harness cannot be
        /// imported.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <returns>The absolute file path, or null.</returns>
        public string? CurrentLoginPath(AgentRuntimeEnum runtime)
        {
            string home = Planner.Platform.HomeDirectory;
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    return Path.Combine(Configured("CLAUDE_CONFIG_DIR") ?? Path.Combine(home, ".claude"), ClaudeCredentialStore.CredentialFileName);
                case AgentRuntimeEnum.Codex:
                    return Path.Combine(Configured("CODEX_HOME") ?? Path.Combine(home, ".codex"), "auth.json");
                case AgentRuntimeEnum.Gemini:
                    return Path.Combine(Configured("GEMINI_CLI_HOME") ?? home, ".gemini", "oauth_creds.json");
                case AgentRuntimeEnum.Antigravity:
                    return Path.Combine(home, ".gemini", AntigravityLoginEnvironment.TokenFileRelativePath);
                case AgentRuntimeEnum.Mux:
                    return Path.Combine(Configured("MUX_CONFIG_DIR") ?? Path.Combine(home, ".mux"), "endpoints.json");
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
        /// Import a credential into a login's directory.
        /// </summary>
        /// <param name="runtime">The login's harness.</param>
        /// <param name="loginId">The login (rlg_ prefix).</param>
        /// <param name="mode">The login's mode; only ConfigDirectory logins take an import.</param>
        /// <param name="configDirectory">The login's directory as written on this host.</param>
        /// <param name="source">Where the credential comes from.</param>
        /// <param name="path">The source file on this host, for <see cref="RuntimeLoginImportSourceEnum.CredentialFile"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was written.</returns>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        /// <exception cref="ArgumentException">The mode, directory or source path is invalid.</exception>
        /// <exception cref="NotSupportedException">The harness cannot be imported, or its current sign-in is kept only in an
        /// OS store Armada cannot read safely.</exception>
        /// <exception cref="FileNotFoundException">The source does not exist.</exception>
        /// <exception cref="InvalidDataException">The source is not this harness's credential.</exception>
        /// <exception cref="IOException">A path passes through a link, or a file cannot be read or written.</exception>
        /// <exception cref="RuntimeLoginBusyException">The login is in use on this host.</exception>
        public async Task<RuntimeLoginImportOutcome> ImportAsync(
            AgentRuntimeEnum runtime,
            string loginId,
            RuntimeLoginModeEnum mode,
            string? configDirectory,
            RuntimeLoginImportSourceEnum source,
            string? path,
            CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            token.ThrowIfCancellationRequested();
            if (mode == RuntimeLoginModeEnum.HostDefault)
                throw new ArgumentException("A host default login already uses the harness's default location; there is nothing to import.", nameof(mode));
            if (mode == RuntimeLoginModeEnum.ApiKey)
                throw new ArgumentException("An API-key login takes a key, not a credential file. Set the key instead.", nameof(mode));
            if (String.IsNullOrWhiteSpace(configDirectory))
                throw new ArgumentException("The login has no directory on its host yet. Open its sign-in instructions to create one first.", nameof(configDirectory));

            string? artifact = RuntimeLoginCredentialValidator.ArtifactPath(runtime);
            if (artifact == null)
                throw new NotSupportedException(runtime + " logins cannot be imported. " + _SignInInstead);

            IRuntimeLoginPlatform platform = Planner.Platform;
            string directory = platform.ResolveDirectory(configDirectory!);
            string target = Path.Combine(directory, artifact);

            if (!Leases.TryAcquireExclusive(loginId, out IDisposable? lease) || lease == null)
                throw new RuntimeLoginBusyException(loginId, "import a credential", null);

            using (lease)
            {
                string text;
                string? sourcePath;
                if (source == RuntimeLoginImportSourceEnum.CredentialFile)
                {
                    if (String.IsNullOrWhiteSpace(path)) throw new ArgumentException("Give the path of the credential file on the login's host.", nameof(path));
                    sourcePath = ResolveFile(path!);
                    if (platform.PathsEqual(sourcePath, target)) throw new ArgumentException("The credential file is already this login's own file.", nameof(path));
                    text = ReadSource(sourcePath);
                }
                else
                {
                    sourcePath = CurrentLoginPath(runtime);
                    string? current = await ReadCurrentLoginAsync(runtime, sourcePath, token).ConfigureAwait(false);
                    if (current == null) throw CurrentLoginMissing(runtime);
                    text = current;
                }

                RuntimeLoginCredentialValidator.Validate(runtime, text);
                token.ThrowIfCancellationRequested();

                RuntimeLoginImportOutcome outcome = new RuntimeLoginImportOutcome { Directory = directory };
                platform.CreatePrivateDirectory(directory);
                platform.WritePrivateFile(target, text);
                outcome.ImportedFiles.Add(artifact);

                if (runtime == AgentRuntimeEnum.Gemini && sourcePath != null)
                    CopyGeminiAccounts(sourcePath, directory, outcome);
                if (runtime == AgentRuntimeEnum.ClaudeCode && _KeychainBridge.Enabled)
                    await WriteScopedKeychainAsync(directory, text, outcome, token).ConfigureAwait(false);

                outcome.Warning = RuntimeLoginIdentity.Join(outcome.Warning, platform.AccessWarning(directory));
                return outcome;
            }
        }

        #endregion

        #region Private-Methods

        private string? Configured(string variable)
        {
            string? value = _EnvironmentLookup(variable);
            if (String.IsNullOrWhiteSpace(value)) return null;
            try
            {
                return Planner.Platform.ResolveDirectory(value);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private string ResolveFile(string path)
        {
            string expanded = Planner.Platform.ExpandPath(path);
            if (!Path.IsPathFullyQualified(expanded))
                throw new ArgumentException("The credential file '" + expanded + "' is not an absolute path on the login's host.", nameof(path));
            if (Planner.Platform.IsNetworkPath(expanded))
                throw new ArgumentException("The credential file '" + expanded + "' is on a network path. Copy it to a local disk first.", nameof(path));
            return Path.GetFullPath(expanded);
        }

        private string ReadSource(string path)
        {
            return Planner.Platform.ReadPrivateFile(Planner.Platform.ToIoPath(path), RuntimeLoginCredentialValidator.MaxCredentialBytes);
        }

        private async Task<string?> ReadCurrentLoginAsync(AgentRuntimeEnum runtime, string? path, CancellationToken token)
        {
            string? file = null;
            if (path != null && File.Exists(path)) file = ReadSource(path);

            if (runtime != AgentRuntimeEnum.ClaudeCode || !_KeychainBridge.Enabled) return file;

            // On macOS Claude Code keeps the default login in the Keychain; the freshest copy wins, as at launch.
            // Claude Code hashes CLAUDE_CONFIG_DIR exactly as the variable holds it.
            string? configured = _EnvironmentLookup("CLAUDE_CONFIG_DIR");
            string service = ClaudeCredentialStore.ServiceName(String.IsNullOrEmpty(configured) ? null : configured);
            string? live;
            try
            {
                live = (await _KeychainBridge.Keychain!.ReadAsync(service, token).ConfigureAwait(false))?.Trim();
            }
            catch (IOException)
            {
                if (file != null) return file;
                throw new IOException("The macOS Keychain is locked, so the current Claude Code login cannot be read. Unlock the login keychain and try again.");
            }

            ClaudeStoredLogin? freshest = ClaudeCredentialStore.Freshest(live, file);
            return freshest?.Text ?? file;
        }

        private Exception CurrentLoginMissing(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.Codex:
                    return new NotSupportedException("This host has no Codex auth.json: Codex is signed out here or keeps its sign-in in the OS keyring, which Armada cannot copy safely. " + _SignInInstead);
                case AgentRuntimeEnum.Antigravity:
                    return new NotSupportedException("This host has no Antigravity token file: agy keeps the host's Google sign-in in the shared OS keyring, which Armada cannot copy safely. " + _SignInInstead);
                case AgentRuntimeEnum.Gemini:
                    return new NotSupportedException("This host has no Gemini oauth_creds.json: Gemini is signed out here or keeps its sign-in in the OS keychain, which Armada cannot copy safely. " + _SignInInstead);
                case AgentRuntimeEnum.ClaudeCode:
                    return new FileNotFoundException("This host has no Claude Code sign-in to import. " + _SignInInstead);
                case AgentRuntimeEnum.Mux:
                    return new FileNotFoundException("This host has no Mux endpoints.json to import.");
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Pi:
                case AgentRuntimeEnum.ApiEndpoint:
                case AgentRuntimeEnum.Custom:
                default:
                    return new NotSupportedException(runtime + " logins cannot be imported. " + _SignInInstead);
            }
        }

        private void CopyGeminiAccounts(string credentialPath, string directory, RuntimeLoginImportOutcome outcome)
        {
            string? folder = Path.GetDirectoryName(credentialPath);
            if (folder == null) return;
            string accounts = Path.Combine(folder, "google_accounts.json");
            if (!File.Exists(accounts)) return;
            try
            {
                string text = ReadSource(accounts);
                string relative = Path.Combine(".gemini", "google_accounts.json");
                Planner.Platform.WritePrivateFile(Path.Combine(directory, relative), text);
                outcome.ImportedFiles.Add(relative);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)
            {
                outcome.Warning = RuntimeLoginIdentity.Join(outcome.Warning, "The Gemini account list was not copied, so the account email stays unknown until the next sign-in.");
            }
        }

        private async Task WriteScopedKeychainAsync(string directory, string text, RuntimeLoginImportOutcome outcome, CancellationToken token)
        {
            try
            {
                using (await _KeychainBridge.LockAsync(directory, token).ConfigureAwait(false))
                {
                    await _KeychainBridge.Keychain!.WriteAsync(ClaudeCredentialStore.ServiceName(directory), text, token).ConfigureAwait(false);
                }

                outcome.WroteKeychainItem = true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidOperationException)
            {
                outcome.Warning = RuntimeLoginIdentity.Join(outcome.Warning, "The login's Keychain item could not be written; the next launch restores it from the imported file.");
            }
        }

        #endregion
    }
}
