namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a request to scaffold a vessel does, or would do.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum VesselScaffoldOutcomeEnum
    {
        /// <summary>
        /// The repository is created, pushed and registered at once.
        /// </summary>
        Registered,

        /// <summary>
        /// A mission writes the repository first; it is created and registered when the mission completes.
        /// </summary>
        Scaffolding,

        /// <summary>
        /// The caller's authority does not cover it, so a person decides on a proposal that shows the name, the account and
        /// the visibility.
        /// </summary>
        Proposed,

        /// <summary>
        /// It cannot be done as asked; the problems say why.
        /// </summary>
        Refused
    }
}
