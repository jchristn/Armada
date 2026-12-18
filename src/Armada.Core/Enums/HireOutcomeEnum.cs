namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What became of a hire.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HireOutcomeEnum
    {
        /// <summary>
        /// The employee was created.
        /// </summary>
        Hired,

        /// <summary>
        /// The hire waits for a person as a hire request.
        /// </summary>
        Requested,

        /// <summary>
        /// The hire was refused.
        /// </summary>
        Refused
    }
}
