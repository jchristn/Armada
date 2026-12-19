namespace Armada.Server.References
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The kind of record that a field of a request names.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    internal enum ReferenceKindEnum
    {
        /// <summary>A captain.</summary>
        Captain,
        /// <summary>A deployment.</summary>
        Deployment,
        /// <summary>A dock.</summary>
        Dock,
        /// <summary>An employee.</summary>
        Employee,
        /// <summary>A deployment environment.</summary>
        Environment,
        /// <summary>A fleet.</summary>
        Fleet,
        /// <summary>A Harbor.</summary>
        Harbor,
        /// <summary>An incident.</summary>
        Incident,
        /// <summary>A runtime login.</summary>
        Login,
        /// <summary>A mission.</summary>
        Mission,
        /// <summary>A model endpoint.</summary>
        ModelEndpoint,
        /// <summary>A model profile.</summary>
        ModelProfile,
        /// <summary>A pipeline.</summary>
        Pipeline,
        /// <summary>A playbook.</summary>
        Playbook,
        /// <summary>A release.</summary>
        Release,
        /// <summary>A vessel.</summary>
        Vessel,
        /// <summary>A voyage.</summary>
        Voyage,
        /// <summary>A workflow profile.</summary>
        WorkflowProfile
    }
}
