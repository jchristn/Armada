namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Gemini CLI has no status command (0.68.0), so the probe reads only what identifies the login and never a token: the
    /// presence of the sign-in file (<c>.gemini/oauth_creds.json</c>, or the encrypted <c>.gemini/gemini-credentials.json</c>)
    /// under the login's GEMINI_CLI_HOME, and the <c>active</c> email of <c>.gemini/google_accounts.json</c>. A host default
    /// login uses GEMINI_CLI_HOME or the home directory; one kept in the OS keychain
    /// (GEMINI_FORCE_ENCRYPTED_FILE_STORAGE without GEMINI_FORCE_FILE_STORAGE) cannot be checked without reading the store,
    /// so it stays Unverified, and a GEMINI_API_KEY in the host environment counts as signed in. Thread safe.
    /// </summary>
    public sealed class GeminiLoginProbe : IRuntimeLoginProbe
    {
        #region Public-Members

        /// <inheritdoc />
        public AgentRuntimeEnum Runtime => AgentRuntimeEnum.Gemini;

        /// <inheritdoc />
        public string DefaultExecutable => "gemini";

        /// <inheritdoc />
        public bool Verified => true;

        /// <summary>
        /// Largest google_accounts.json read, in bytes. Default 65536.
        /// </summary>
        public int MaxAccountsFileBytes { get; set; } = 65536;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<RuntimeLoginProbeResult> ProbeAsync(RuntimeLoginProbeContext context, RuntimeLoginCommandRunner runner, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            token.ThrowIfCancellationRequested();

            string home = context.ConfigDirectory ?? NonEmpty(context.EnvironmentLookup("GEMINI_CLI_HOME")) ?? context.HomeDirectory;
            string gemini = Path.Combine(home, ".gemini");
            bool hasFile = File.Exists(Path.Combine(gemini, "oauth_creds.json")) || File.Exists(Path.Combine(gemini, "gemini-credentials.json"));
            string? email = ReadActiveEmail(Path.Combine(gemini, "google_accounts.json"));

            if (hasFile)
            {
                RuntimeLoginProbeResult signedIn = RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn, "Signed in with Google.");
                signedIn.AccountEmail = email;
                return Task.FromResult(signedIn);
            }

            if (context.Mode == RuntimeLoginModeEnum.HostDefault)
            {
                if (NonEmpty(context.EnvironmentLookup("GEMINI_API_KEY")) != null)
                    return Task.FromResult(RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn, "Uses GEMINI_API_KEY from the host environment."));
                bool keychain = IsTrue(context.EnvironmentLookup("GEMINI_FORCE_ENCRYPTED_FILE_STORAGE")) && !IsTrue(context.EnvironmentLookup("GEMINI_FORCE_FILE_STORAGE"));
                if (keychain)
                {
                    RuntimeLoginProbeResult unverified = RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Unverified, "This host keeps the Gemini sign-in in the OS keychain, which Armada does not read. Use a login with its own directory to verify it.");
                    unverified.AccountEmail = email;
                    return Task.FromResult(unverified);
                }
            }

            return Task.FromResult(RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "Gemini is not signed in for this login. Run gemini and choose Sign in with Google."));
        }

        #endregion

        #region Private-Methods

        private string? ReadActiveEmail(string path)
        {
            try
            {
                FileInfo info = new FileInfo(path);
                if (!info.Exists || info.Length > MaxAccountsFileBytes) return null;
                if (info.LinkTarget != null || (info.Attributes & FileAttributes.ReparsePoint) != 0) return null;
                GeminiGoogleAccounts? accounts = JsonSerializer.Deserialize<GeminiGoogleAccounts>(File.ReadAllText(path));
                return NonEmpty(accounts?.Active);
            }
            catch (Exception ex) when (ex is JsonException || ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static string? NonEmpty(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool IsTrue(string? value)
        {
            return String.Equals(value?.Trim(), "true", StringComparison.OrdinalIgnoreCase) || String.Equals(value?.Trim(), "1", StringComparison.Ordinal);
        }

        #endregion
    }
}
