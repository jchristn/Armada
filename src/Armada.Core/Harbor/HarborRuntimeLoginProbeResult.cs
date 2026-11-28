namespace Armada.Core.Harbor
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Harbor-to-server reply to a <see cref="HarborRuntimeLoginProbeRequest"/> (wire type <c>runtimeLoginProbeResult</c>).
    /// Carries the observed status and account identity, never a token.
    /// </summary>
    public class HarborRuntimeLoginProbeResult : HarborRuntimeLoginReply
    {
        #region Public-Members

        /// <summary>
        /// Observed status.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Operator-facing detail for the status, or null.
        /// </summary>
        public string? StatusDetail { get; set; } = null;

        /// <summary>
        /// Account email the harness reported, or null.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Account organization the harness reported, or null.
        /// </summary>
        public string? AccountOrganization { get; set; } = null;

        /// <summary>
        /// Plan the harness reported, or null.
        /// </summary>
        public string? AccountPlan { get; set; } = null;

        /// <summary>
        /// When the sign-in expires, if reported.
        /// </summary>
        public DateTime? LoginExpiresUtc { get; set; } = null;

        /// <summary>
        /// The resolved login directory on the host, for display, or null.
        /// </summary>
        public string? ResolvedDirectory { get; set; } = null;

        #endregion
    }
}
