namespace Armada.Core.Harbor
{
    /// <summary>
    /// Server-to-Harbor request to list login locations on the Harbor host (wire type <c>runtimeLoginDiscover</c>): the host
    /// default of every installed harness and each directory under the managed root, each probed. <see cref="HarborRuntimeLoginRequest.Runtime"/>
    /// is ignored. Answered by <see cref="HarborRuntimeLoginDiscoverResult"/>.
    /// </summary>
    public class HarborRuntimeLoginDiscoverRequest : HarborRuntimeLoginRequest
    {
        #region Public-Members

        /// <summary>
        /// Managed root as configured (for example <c>~/.armada/logins</c>), expanded on the host, or null for the host's default.
        /// </summary>
        public string? ManagedRoot { get; set; } = null;

        /// <summary>
        /// Deadline in seconds for each status command, or 0 for the host's default.
        /// </summary>
        public int TimeoutSeconds { get; set; } = 0;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override HarborRuntimeLoginReply CreateReply()
        {
            return new HarborRuntimeLoginDiscoverResult { RequestId = RequestId, CorrelationId = CorrelationId };
        }

        #endregion
    }
}
