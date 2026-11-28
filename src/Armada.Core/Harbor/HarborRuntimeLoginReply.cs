namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// Base of the Harbor-to-server replies to a <see cref="HarborRuntimeLoginRequest"/>. A failure carries a typed
    /// <see cref="ErrorKind"/> and an operator-facing <see cref="Error"/>, never a credential.
    /// </summary>
    public abstract class HarborRuntimeLoginReply : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Request identifier this reply answers.
        /// </summary>
        public string RequestId { get; set; } = string.Empty;

        /// <summary>
        /// Whether the operation succeeded.
        /// </summary>
        public bool Success { get; set; } = false;

        /// <summary>
        /// Why the operation failed, or <see cref="RuntimeLoginHostErrorEnum.None"/>.
        /// </summary>
        public RuntimeLoginHostErrorEnum ErrorKind { get; set; } = RuntimeLoginHostErrorEnum.None;

        /// <summary>
        /// Operator-facing failure text, or null on success.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// Operating system of the host that answered.
        /// </summary>
        public HostPlatformEnum HostPlatform { get; set; } = HostPlatformEnum.Unknown;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Mark the reply failed.
        /// </summary>
        /// <param name="kind">Why; None is recorded as Failed.</param>
        /// <param name="error">Operator-facing text without any credential.</param>
        public void Fail(RuntimeLoginHostErrorEnum kind, string error)
        {
            Success = false;
            ErrorKind = kind == RuntimeLoginHostErrorEnum.None ? RuntimeLoginHostErrorEnum.Failed : kind;
            Error = error;
        }

        #endregion
    }
}
