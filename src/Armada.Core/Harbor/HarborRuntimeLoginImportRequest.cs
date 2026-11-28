namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// Server-to-Harbor request to copy a credential into a login's directory on the Harbor host (wire type
    /// <c>runtimeLoginImport</c>): only the authentication artifact, never moving or editing the source, under the login's
    /// exclusive lease. Answered by <see cref="HarborRuntimeLoginImportResult"/>.
    /// </summary>
    public class HarborRuntimeLoginImportRequest : HarborRuntimeLoginRequest
    {
        #region Public-Members

        /// <summary>
        /// The login's mode (only <see cref="RuntimeLoginModeEnum.ConfigDirectory"/> logins take an import).
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.ConfigDirectory;

        /// <summary>
        /// The login's directory as the host wrote it.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Where the credential comes from.
        /// </summary>
        public RuntimeLoginImportSourceEnum Source { get; set; } = RuntimeLoginImportSourceEnum.CurrentLogin;

        /// <summary>
        /// Source file on the host, required for <see cref="RuntimeLoginImportSourceEnum.CredentialFile"/>.
        /// </summary>
        public string? Path { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override HarborRuntimeLoginReply CreateReply()
        {
            return new HarborRuntimeLoginImportResult { RequestId = RequestId, CorrelationId = CorrelationId };
        }

        #endregion
    }
}
