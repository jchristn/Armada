namespace Armada.Helm.Infrastructure
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Outcome of waiting for an Admiral that was just started.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ServerStartResultEnum
    {
        /// <summary>
        /// The Admiral answers.
        /// </summary>
        Ready,

        /// <summary>
        /// The process ended before it answered.
        /// </summary>
        Exited,

        /// <summary>
        /// The process runs and did not answer yet.
        /// </summary>
        StillStarting
    }
}
