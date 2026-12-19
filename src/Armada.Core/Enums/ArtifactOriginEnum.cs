namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What produced an artifact (AG-6.9). It is the <c>origin</c> label of the artifact metrics.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ArtifactOriginEnum
    {
        /// <summary>
        /// A mission's run, through put_artifact or the artifact routes with its run token.
        /// </summary>
        Mission,

        /// <summary>
        /// A turn of an employee, through put_artifact.
        /// </summary>
        Turn,

        /// <summary>
        /// A file part of an A2A task.
        /// </summary>
        A2A,

        /// <summary>
        /// A person, through the REST API, the CLI or a client.
        /// </summary>
        Person
    }
}
