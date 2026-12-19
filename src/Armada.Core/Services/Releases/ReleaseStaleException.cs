namespace Armada.Core.Services.Releases
{
    using System;

    /// <summary>
    /// What a release approval was based on has moved, so the answer was not taken (AG-8.11). A new approval was asked.
    /// </summary>
    public class ReleaseStaleException : InvalidOperationException
    {
        /// <summary>
        /// The code.
        /// </summary>
        public const string ErrorCode = "Stale";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What moved.</param>
        /// <param name="approvalId">The approval to answer now, or null.</param>
        public ReleaseStaleException(string message, string? approvalId)
            : base(message)
        {
            ApprovalId = approvalId;
        }

        /// <summary>
        /// The approval to answer now, or null.
        /// </summary>
        public string? ApprovalId { get; }
    }
}
