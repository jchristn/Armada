namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a release pipeline moves (AG-8.10).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleaseRunStateEnum
    {
        /// <summary>
        /// It moves by itself.
        /// </summary>
        Running,

        /// <summary>
        /// It waits for a person: an approval, or an answer about what stopped it.
        /// </summary>
        WaitingForPerson,

        /// <summary>
        /// Every stage passed, or a dry run reached the push.
        /// </summary>
        Completed,

        /// <summary>
        /// A stage failed. It can be retried.
        /// </summary>
        Failed,

        /// <summary>
        /// A person or the Release employee cancelled it.
        /// </summary>
        Cancelled
    }
}
