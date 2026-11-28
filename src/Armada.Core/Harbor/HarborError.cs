namespace Armada.Core.Harbor
{
    /// <summary>
    /// An error report in either direction: a command could not be carried out, or a job failed outside its
    /// normal exit path. Never carries secrets.
    /// </summary>
    public class HarborError : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Job or request identifier the error relates to, or null when not job-specific.
        /// </summary>
        public string? JobId { get; set; } = null;

        /// <summary>
        /// Human-readable error message.
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Machine-readable reason, or null (every error before 1.6.0). Added in 1.6.0 additively; an older Admiral ignores it.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// <see cref="Code"/> of a launch refused because its runtime login cannot be used on the Harbor host (directory or API
        /// key missing, unsupported runtime).
        /// </summary>
        public const string RuntimeLoginUnavailableCode = "runtime-login-unavailable";

        #endregion
    }
}
