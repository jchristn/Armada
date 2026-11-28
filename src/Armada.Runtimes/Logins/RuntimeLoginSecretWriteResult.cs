namespace Armada.Runtimes.Logins
{
    /// <summary>
    /// Outcome of storing (or removing) an API-key login's key on its host. Never carries the key.
    /// </summary>
    public class RuntimeLoginSecretWriteResult
    {
        /// <summary>
        /// Last four characters of the stored key, or null when the key was removed.
        /// </summary>
        public string? ApiKeyPreview { get; set; } = null;

        /// <summary>
        /// The resolved login directory on this host.
        /// </summary>
        public string ResolvedDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Warning about the directory's access, or null.
        /// </summary>
        public string? Warning { get; set; } = null;
    }
}
