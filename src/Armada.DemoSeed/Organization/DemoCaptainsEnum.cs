namespace Armada.DemoSeed.Organization
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who does new work in the seeded Admiral.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DemoCaptainsEnum
    {
        /// <summary>
        /// Nobody. Repositories do not exist and standing orders are paused, so the demo stays as seeded.
        /// </summary>
        None,

        /// <summary>
        /// Stand-ins that play each role without a model. Repositories are on disk, so work really lands.
        /// </summary>
        Scripted,

        /// <summary>
        /// The agent CLIs of this computer, on the accounts they are signed in to. This spends tokens.
        /// </summary>
        Real
    }
}
