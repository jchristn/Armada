namespace Test.Shared.Infrastructure
{
    using System;
    using System.Globalization;
    using System.IO;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// A throwaway login directory under the system temp directory, deleted on dispose. Never the real ~/.claude or
    /// ~/.codex. Also builds synthetic Claude login documents.
    /// </summary>
    public sealed class LoginTestDirectory : IDisposable
    {
        /// <summary>Root of the throwaway tree.</summary>
        public string Root { get; }

        /// <summary>Instantiate a new empty tree.</summary>
        public LoginTestDirectory()
        {
            Root = Path.Combine(Path.GetTempPath(), "armada-login-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
        }

        /// <summary>Create (or return) a login directory inside the tree.</summary>
        /// <param name="name">Directory name.</param>
        /// <returns>The absolute path.</returns>
        public string Login(string name)
        {
            string path = Path.Combine(Root, name);
            Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>A synthetic Claude login document.</summary>
        /// <param name="token">Token stem; the access token is synthetic-{token} and the refresh token synthetic-{token}-refresh.</param>
        /// <param name="expires">expiresAt in Unix milliseconds.</param>
        /// <returns>JSON text.</returns>
        public static string Claude(string token, long expires)
        {
            return "{\"claudeAiOauth\":{\"accessToken\":\"synthetic-" + token + "\",\"refreshToken\":\"synthetic-" + token + "-refresh\",\"expiresAt\":"
                + expires.ToString(CultureInfo.InvariantCulture) + ",\"scopes\":[\"user:inference\",\"user:profile\"],\"subscriptionType\":\"max\"}}";
        }

        /// <summary>Write a directory's .credentials.json.</summary>
        /// <param name="directory">Login directory.</param>
        /// <param name="credential">Document text.</param>
        public static void WriteFile(string directory, string credential)
        {
            Directory.CreateDirectory(directory);
            ClaudeCredentialStore.WriteFile(directory, credential);
        }

        /// <summary>Read a directory's .credentials.json, or null.</summary>
        /// <param name="directory">Login directory.</param>
        /// <returns>The text, or null.</returns>
        public static string? ReadFile(string directory)
        {
            string path = ClaudeCredentialStore.CredentialPath(directory);
            return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            try { if (Directory.Exists(Root)) Directory.Delete(Root, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
