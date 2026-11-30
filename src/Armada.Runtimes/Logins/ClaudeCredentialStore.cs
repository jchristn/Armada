namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Where a Claude Code login directory keeps its sign-in and how fresh each copy is. On macOS Claude Code keeps the
    /// sign-in of an explicit config directory in a Keychain item named <c>Claude Code-credentials-</c> plus the first eight
    /// lowercase hex characters of SHA-256 over the NFC-normalized directory string (the default login uses
    /// <c>Claude Code-credentials</c>); everywhere else, and as Armada's durable copy, in <c>&lt;dir&gt;/.credentials.json</c>.
    /// The directory string must be exactly the value given to <c>CLAUDE_CONFIG_DIR</c>, because Claude Code hashes that
    /// value as given. Values are secrets and are never logged. Thread safe.
    /// </summary>
    public static class ClaudeCredentialStore
    {
        #region Public-Members

        /// <summary>
        /// File name of the saved login inside a config directory.
        /// </summary>
        public static readonly string CredentialFileName = ".credentials.json";

        /// <summary>
        /// Keychain service of Claude Code's default login.
        /// </summary>
        public static readonly string DefaultServiceName = "Claude Code-credentials";

        /// <summary>
        /// Largest saved login accepted, in bytes. Default 1048576 (1 MiB), clamped to 4096..16777216.
        /// </summary>
        public static int MaximumCredentialBytes
        {
            get => _MaximumCredentialBytes;
            set => _MaximumCredentialBytes = value < 4096 ? 4096 : (value > 16777216 ? 16777216 : value);
        }

        #endregion

        #region Private-Members

        private static int _MaximumCredentialBytes = 1024 * 1024;
        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = false };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Claude Code's Keychain service for a config directory, or its default service when the directory is null.
        /// </summary>
        /// <param name="directory">The config directory exactly as given to <c>CLAUDE_CONFIG_DIR</c>, or null.</param>
        /// <returns>The service name.</returns>
        public static string ServiceName(string? directory)
        {
            if (directory == null) return DefaultServiceName;
            byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(directory.Normalize(NormalizationForm.FormC)));
            return DefaultServiceName + "-" + Convert.ToHexString(digest).ToLowerInvariant().Substring(0, 8);
        }

        /// <summary>
        /// Path of the saved login file in a config directory.
        /// </summary>
        /// <param name="directory">Config directory.</param>
        /// <returns>The file path.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public static string CredentialPath(string directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            return Path.Combine(directory, CredentialFileName);
        }

        /// <summary>
        /// Parse a saved login, or null when it is not a valid document.
        /// </summary>
        /// <param name="text">Saved login text, or null.</param>
        /// <returns>The document, or null.</returns>
        public static ClaudeCredentialDocument? Parse(string? text)
        {
            if (String.IsNullOrWhiteSpace(text) || text.Length > _MaximumCredentialBytes) return null;
            try { return JsonSerializer.Deserialize<ClaudeCredentialDocument>(text, _Options); }
            catch (JsonException) { return null; }
        }

        /// <summary>
        /// How fresh a saved login is: its access-token expiry in Unix milliseconds (0 when none is recorded), or null when
        /// it cannot sign in (blank, not JSON, or without both an access and a refresh token). Claude Code blanks the tokens
        /// after a failed refresh, so a blanked item is never treated as usable.
        /// </summary>
        /// <param name="text">Saved login text, or null.</param>
        /// <returns>The freshness, or null.</returns>
        public static long? Freshness(string? text)
        {
            return FreshnessOf(Parse(text));
        }

        /// <summary>
        /// How fresh a parsed login is. See <see cref="Freshness"/>.
        /// </summary>
        /// <param name="document">Parsed document, or null.</param>
        /// <returns>The freshness, or null.</returns>
        public static long? FreshnessOf(ClaudeCredentialDocument? document)
        {
            ClaudeOAuthCredential? oauth = document?.ClaudeAiOauth;
            if (oauth == null || String.IsNullOrWhiteSpace(oauth.AccessToken) || String.IsNullOrWhiteSpace(oauth.RefreshToken)) return null;
            return oauth.ExpiresAt ?? 0;
        }

        /// <summary>
        /// When a parsed login's sign-in ends for good: the end of its refresh chain (<c>refreshTokenExpiresAt</c>), which
        /// Claude Code reports as <c>loginExpiresAt</c> and which renewing the access token does not move. Null when the
        /// login records no such date. Never the access token's expiry, which is hours away and renewed in the background.
        /// </summary>
        /// <param name="document">Parsed document, or null.</param>
        /// <returns>The end of the sign-in in UTC, or null.</returns>
        public static DateTime? SignInEndOf(ClaudeCredentialDocument? document)
        {
            long? end = document?.ClaudeAiOauth?.RefreshTokenExpiresAt;
            if (!end.HasValue || end.Value <= 0) return null;
            try { return DateTimeOffset.FromUnixTimeMilliseconds(end.Value).UtcDateTime; }
            catch (ArgumentOutOfRangeException) { return null; }
        }

        /// <summary>
        /// Read the saved login file of a directory, trimmed, or null when it does not exist, is a symbolic link or reparse
        /// point (ML-13.7: a link could hand this login another account's refresh token), or is larger than
        /// <see cref="MaximumCredentialBytes"/>.
        /// </summary>
        /// <param name="directory">Config directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The file text, or null.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public static async Task<string?> ReadFileAsync(string directory, CancellationToken token = default)
        {
            string path = CredentialPath(directory);
            if (!File.Exists(path)) return null;
            FileInfo info = new FileInfo(path);
            if (info.LinkTarget != null || (info.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            if (info.Length > _MaximumCredentialBytes) return null;
            string text = await File.ReadAllTextAsync(path, token).ConfigureAwait(false);
            return text.Trim();
        }

        /// <summary>
        /// Write the saved login file of a directory atomically (sibling temporary file, flush, replace), owner-only on Unix.
        /// </summary>
        /// <param name="directory">Config directory. It must already exist: only sign-in, API key writes and imports create a
        /// login directory, so a renewal or Keychain synchronization never recreates a deleted one.</param>
        /// <param name="text">Saved login text.</param>
        /// <exception cref="ArgumentNullException">directory is null or empty, or text is null.</exception>
        /// <exception cref="DirectoryNotFoundException">The directory does not exist.</exception>
        /// <exception cref="IOException">The file could not be written.</exception>
        public static void WriteFile(string directory, string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            string path = CredentialPath(directory);
            if (!Directory.Exists(directory))
                throw new DirectoryNotFoundException("The login directory '" + directory + "' does not exist on this host. Sign in again or restore it.");

            string temporary = Path.Combine(directory, "." + CredentialFileName + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                FileStreamOptions options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
                if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
                using (FileStream stream = new FileStream(temporary, options))
                {
                    byte[] bytes = new UTF8Encoding(false).GetBytes(text);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                File.Move(temporary, path, true);
            }
            finally
            {
                try { if (File.Exists(temporary)) File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        /// <summary>
        /// Read the freshest usable saved login of a directory: the scoped Keychain item when it is at least as fresh as the
        /// file, otherwise the file.
        /// </summary>
        /// <param name="directory">Config directory exactly as given to <c>CLAUDE_CONFIG_DIR</c>.</param>
        /// <param name="keychain">The macOS Keychain, or null where Claude Code keeps its login only in the file.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freshest usable login, or null when neither copy can sign in.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        /// <exception cref="IOException">The Keychain could not be read, so which copy is freshest is unknown.</exception>
        public static async Task<ClaudeStoredLogin?> ReadFreshestAsync(string directory, IClaudeKeychain? keychain, CancellationToken token = default)
        {
            string? file = await ReadFileAsync(directory, token).ConfigureAwait(false);
            string? live = keychain == null ? null : (await keychain.ReadAsync(ServiceName(directory), token).ConfigureAwait(false))?.Trim();
            return Freshest(live, file);
        }

        /// <summary>
        /// Choose the fresher usable login of a Keychain copy and a file copy. The Keychain copy wins ties, because Claude
        /// Code reads and refreshes it.
        /// </summary>
        /// <param name="live">Keychain copy, or null.</param>
        /// <param name="file">File copy, or null.</param>
        /// <returns>The fresher usable login, or null when neither can sign in.</returns>
        public static ClaudeStoredLogin? Freshest(string? live, string? file)
        {
            ClaudeCredentialDocument? liveDocument = Parse(live);
            ClaudeCredentialDocument? fileDocument = Parse(file);
            long? liveFreshness = FreshnessOf(liveDocument);
            long? fileFreshness = FreshnessOf(fileDocument);
            if (liveFreshness != null && (fileFreshness == null || liveFreshness.Value >= fileFreshness.Value))
                return new ClaudeStoredLogin { Text = live!, Document = liveDocument!, Freshness = liveFreshness, FromKeychain = true };
            if (fileFreshness != null)
                return new ClaudeStoredLogin { Text = file!, Document = fileDocument!, Freshness = fileFreshness, FromKeychain = false };
            return null;
        }

        #endregion
    }
}
