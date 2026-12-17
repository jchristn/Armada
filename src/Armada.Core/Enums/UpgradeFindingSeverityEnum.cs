namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How much a finding of the upgrade matters.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum UpgradeFindingSeverityEnum
    {
        /// <summary>
        /// Something to know.
        /// </summary>
        Info,

        /// <summary>
        /// Something that could not be kept exactly, or that a person should look at.
        /// </summary>
        Warning,

        /// <summary>
        /// The upgrade does not start until this is fixed.
        /// </summary>
        Blocker
    }
}
