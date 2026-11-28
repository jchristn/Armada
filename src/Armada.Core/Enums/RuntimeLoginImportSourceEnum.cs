namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where an imported runtime login's credential comes from on its host.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginImportSourceEnum
    {
        /// <summary>The harness's default location for the host user (copied, never moved).</summary>
        CurrentLogin,
        /// <summary>A credential file at a path on the login's host (copied, never moved).</summary>
        CredentialFile
    }
}
