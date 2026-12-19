namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an artifact is attached to (AG-6.9).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ArtifactAttachmentKindEnum
    {
        /// <summary>
        /// A mission. A later stage of the same voyage receives it by reference.
        /// </summary>
        Mission,

        /// <summary>
        /// A turn of a conversation or a wake.
        /// </summary>
        Turn,

        /// <summary>
        /// A report an employee filed.
        /// </summary>
        Report,

        /// <summary>
        /// A finding.
        /// </summary>
        Finding,

        /// <summary>
        /// A file part of an A2A task.
        /// </summary>
        A2AFilePart
    }
}
