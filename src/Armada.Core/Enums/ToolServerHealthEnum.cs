namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the last probe of a tool server found (AG-6.10).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ToolServerHealthEnum
    {
        /// <summary>
        /// Not probed yet.
        /// </summary>
        Unknown,

        /// <summary>
        /// It answered and listed its tools.
        /// </summary>
        Healthy,

        /// <summary>
        /// It did not answer, or answered with an error.
        /// </summary>
        Unhealthy,

        /// <summary>
        /// It cannot be probed from the Admiral: it runs only on Harbors, or it needs a secret that is not delivered yet.
        /// </summary>
        NotProbed
    }
}
