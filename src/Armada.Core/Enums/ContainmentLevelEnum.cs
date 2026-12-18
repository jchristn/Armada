namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What keeps a captain that runs any command it likes away from the Admiral's data (AG-2.10). See docs/CONTAINMENT.md.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ContainmentLevelEnum
    {
        /// <summary>
        /// Armada could not check the facts. Treat it as <see cref="SharedAccount"/>.
        /// </summary>
        Unknown,

        /// <summary>
        /// Captains run, or may run, under the Admiral's own account.
        /// </summary>
        SharedAccount,

        /// <summary>
        /// Every captain runs on a Harbor under another account, and only the Admiral's account reads the Admiral's data.
        /// </summary>
        SeparateAccount
    }
}
