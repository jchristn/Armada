namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a vessel scaffold stands.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum VesselScaffoldStateEnum
    {
        /// <summary>
        /// A mission is writing the first version of the repository.
        /// </summary>
        Scaffolding,

        /// <summary>
        /// The Admiral is creating the remote, pushing the first commit and registering the vessel.
        /// </summary>
        Publishing,

        /// <summary>
        /// The repository exists and is registered as a vessel.
        /// </summary>
        Registered,

        /// <summary>
        /// It stopped; the error says where.
        /// </summary>
        Failed
    }
}
