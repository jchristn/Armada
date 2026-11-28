namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Request to import a credential into an existing runtime login's directory on its host.
    /// </summary>
    public class RuntimeLoginImportRequest
    {
        /// <summary>
        /// Where the credential comes from.
        /// </summary>
        public RuntimeLoginImportSourceEnum Source { get; set; } = RuntimeLoginImportSourceEnum.CurrentLogin;

        /// <summary>
        /// Path on the login's host, required for <see cref="RuntimeLoginImportSourceEnum.CredentialFile"/>.
        /// </summary>
        public string? Path { get; set; } = null;
    }
}
