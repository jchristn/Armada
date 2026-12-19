namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What one line of a release approval says (AG-8.11).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseApprovalLineKindEnum
    {
        /// <summary>
        /// A version the person may pick, with the reason it would apply.
        /// </summary>
        Alternative,

        /// <summary>
        /// A breaking change since the last release.
        /// </summary>
        Breaking,

        /// <summary>
        /// A feature since the last release.
        /// </summary>
        Feature,

        /// <summary>
        /// A fix since the last release.
        /// </summary>
        Fix,

        /// <summary>
        /// Any other change since the last release.
        /// </summary>
        Other,

        /// <summary>
        /// A package and the registry it goes to.
        /// </summary>
        Package,

        /// <summary>
        /// A file that would change.
        /// </summary>
        File,

        /// <summary>
        /// A sentence the person should read before answering.
        /// </summary>
        Note
    }
}
