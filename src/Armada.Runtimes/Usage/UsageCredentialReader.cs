namespace Armada.Runtimes.Usage
{
    using System;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Runtimes.Logins;

    /// <summary>Read existing credentials only on the execution host, without refresh or write-back.</summary>
    internal static class UsageCredentialReader
    {
        internal static readonly JsonSerializerOptions Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        /// <summary>The host default Claude Code directory: CLAUDE_CONFIG_DIR of this process, or ~/.claude.</summary>
        internal static string ClaudeDirectory => Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");

        /// <summary>The host default Gemini CLI directory: GEMINI_CLI_HOME of this process (or the user profile) plus .gemini.</summary>
        internal static string GeminiDirectory => GeminiDirectoryFor(null);

        /// <summary>The Claude Code directory to read: a login's resolved directory, or the host default when null.</summary>
        internal static string ClaudeDirectoryFor(string? loginDirectory) => String.IsNullOrWhiteSpace(loginDirectory) ? ClaudeDirectory : loginDirectory;

        /// <summary>The Gemini CLI directory under a CLI home: a login's resolved directory as GEMINI_CLI_HOME, or the host default when null.</summary>
        internal static string GeminiDirectoryFor(string? cliHome)
        {
            string home = !String.IsNullOrWhiteSpace(cliHome)
                ? cliHome
                : (Environment.GetEnvironmentVariable("GEMINI_CLI_HOME") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            return Path.Combine(home, ".gemini");
        }

        internal static Task<UsageOAuthCredentials?> ReadAsync(string path, CancellationToken token, int maximumBytes = 65536) => ReadFileAsync<UsageOAuthCredentials>(path, token, maximumBytes);

        internal static async Task<T?> ReadFileAsync<T>(string path, CancellationToken token, int maximumBytes = 65536) where T : class
        {
            if (!File.Exists(path)) return null;
            FileInfo file = new FileInfo(path);
            if (file.Length > maximumBytes) return null;
            try { return JsonSerializer.Deserialize<T>(await File.ReadAllTextAsync(path, token).ConfigureAwait(false), Options); }
            catch (JsonException) { return null; }
        }

        /// <summary>
        /// Read the Claude Code sign-in a usage check should use: the fresher usable copy (by expiresAt) of the scoped
        /// Keychain item and <c>.credentials.json</c>; when neither can sign in, whichever copy still carries an access
        /// token (file first). A login directory is read with its scoped Keychain item; the host default reads the scoped
        /// item of this process's CLAUDE_CONFIG_DIR, or Claude Code's default item. No Keychain write, unlock or refresh.
        /// An unreadable Keychain is skipped.
        /// </summary>
        /// <param name="loginDirectory">Resolved login directory, or null for the host default.</param>
        /// <param name="keychain">The macOS Keychain, or null to read only the file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The saved login, or null when there is none with an access token.</returns>
        internal static async Task<ClaudeStoredLogin?> ClaudeAsync(string? loginDirectory, IClaudeKeychain? keychain, CancellationToken token)
        {
            string directory = ClaudeDirectoryFor(loginDirectory);
            string? file = await ClaudeCredentialStore.ReadFileAsync(directory, token).ConfigureAwait(false);
            string? live = null;
            if (keychain != null)
            {
                string service = !String.IsNullOrWhiteSpace(loginDirectory)
                    ? ClaudeCredentialStore.ServiceName(loginDirectory)
                    : ClaudeCredentialStore.ServiceName(Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"));
                try { live = (await keychain.ReadAsync(service, token).ConfigureAwait(false))?.Trim(); }
                catch (Exception e) when (e is IOException || e is InvalidOperationException || e is PlatformNotSupportedException || e is System.ComponentModel.Win32Exception) { live = null; }
            }

            ClaudeStoredLogin? freshest = ClaudeCredentialStore.Freshest(live, file);
            if (freshest != null) return freshest;
            ClaudeCredentialDocument? fileDocument = ClaudeCredentialStore.Parse(file);
            if (!String.IsNullOrWhiteSpace(fileDocument?.ClaudeAiOauth?.AccessToken)) return new ClaudeStoredLogin { Text = file!, Document = fileDocument! };
            ClaudeCredentialDocument? liveDocument = ClaudeCredentialStore.Parse(live);
            if (!String.IsNullOrWhiteSpace(liveDocument?.ClaudeAiOauth?.AccessToken)) return new ClaudeStoredLogin { Text = live!, Document = liveDocument!, FromKeychain = true };
            return null;
        }
    }
}
