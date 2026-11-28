namespace Armada.Core.Harbor
{
    /// <summary>
    /// Harbor-to-server reply to a <see cref="HarborRuntimeLoginSetSecretRequest"/> (wire type
    /// <c>runtimeLoginSetSecretResult</c>). Carries only the key's preview, never the key.
    /// </summary>
    public class HarborRuntimeLoginSetSecretResult : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Request identifier this result answers.
        /// </summary>
        public string RequestId { get; set; } = string.Empty;

        /// <summary>
        /// Whether the key was written (or removed).
        /// </summary>
        public bool Success { get; set; } = false;

        /// <summary>
        /// Last four characters of the stored key, or null when no key is stored.
        /// </summary>
        public string? ApiKeyPreview { get; set; } = null;

        /// <summary>
        /// The resolved login directory on the Harbor host, for display, or null.
        /// </summary>
        public string? ResolvedDirectory { get; set; } = null;

        /// <summary>
        /// Warning about the directory's access (for example other users can read it), or null.
        /// </summary>
        public string? Warning { get; set; } = null;

        /// <summary>
        /// Why the write failed, without the key, or null on success.
        /// </summary>
        public string? Error { get; set; } = null;

        #endregion
    }
}
