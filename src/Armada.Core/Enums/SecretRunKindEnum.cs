namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The kind of process a secret could be delivered to.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretRunKindEnum
    {
        /// <summary>
        /// A captain that runs a mission.
        /// </summary>
        Mission,

        /// <summary>
        /// A command of a workflow profile.
        /// </summary>
        CheckRun,

        /// <summary>
        /// A turn of a conversation. It receives a secret only when a signed-in person asked, and one at a time.
        /// </summary>
        Turn
    }
}
