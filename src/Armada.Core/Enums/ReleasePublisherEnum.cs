namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who publishes a vessel's releases (AG-8.20).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReleasePublisherEnum
    {
        /// <summary>The Publish stage of the Release pipeline pushes to the registry with a granted key.</summary>
        Agent,

        /// <summary>A workflow of the repository publishes, and Armada starts it.</summary>
        WorkflowDispatch,

        /// <summary>A workflow of the repository publishes when a tag is pushed, so pushing the tag is the publish.</summary>
        WorkflowOnTag
    }
}
