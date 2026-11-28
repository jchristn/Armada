namespace Armada.Core.Harbor
{
    /// <summary>
    /// Harbor-to-server reply to a <see cref="HarborRuntimeLoginCleanupRequest"/> (wire type
    /// <c>runtimeLoginCleanupResult</c>).
    /// </summary>
    public class HarborRuntimeLoginCleanupResult : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Request identifier this result answers.
        /// </summary>
        public string RequestId { get; set; } = string.Empty;

        /// <summary>
        /// Whether the cleanup ran (true also when there was nothing to remove).
        /// </summary>
        public bool Success { get; set; } = false;

        /// <summary>
        /// Why the cleanup failed, or null.
        /// </summary>
        public string? Error { get; set; } = null;

        #endregion
    }
}
