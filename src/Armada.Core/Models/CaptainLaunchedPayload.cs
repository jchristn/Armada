namespace Armada.Core.Models
{
    /// <summary>
    /// Payload of a <c>captain.launched</c> event for a captain bound to a runtime login (ML-2.8): which login the
    /// mission ran as and what was observed about it at launch, so the account a mission ran under is provable
    /// afterwards. The account email follows <c>RuntimeLogins.IdentityDisplay</c> (masked when set to Masked). Never
    /// carries a directory, key or token, and is not copied to telemetry or the black box.
    /// </summary>
    public class CaptainLaunchedPayload
    {
        #region Public-Members

        /// <summary>
        /// The runtime login the launch ran as (rlg_ prefix).
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The login's name at launch.
        /// </summary>
        public string? LoginName { get; set; } = null;

        /// <summary>
        /// The login's mode at launch.
        /// </summary>
        public Armada.Core.Enums.RuntimeLoginModeEnum? LoginMode { get; set; } = null;

        /// <summary>
        /// The login's account email as last observed before the launch, shown per IdentityDisplay, or null when unknown.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// The harness version the launch observed on its host (the <c>agy</c> version before an Antigravity
        /// Google-account session), or null when the launch did not read one.
        /// </summary>
        public string? HarnessVersion { get; set; } = null;

        /// <summary>
        /// The Harbor the launch ran on, or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        #endregion
    }
}
