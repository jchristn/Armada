namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an employee may be allowed to do without asking. AuthorityKindCatalog holds one row for each kind.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityKindEnum
    {
        /// <summary>Start voyages and missions.</summary>
        Dispatch,

        /// <summary>Pick among pipelines, or compose a stage list.</summary>
        ChoosePipeline,

        /// <summary>Target captains, logins, runtimes, models and tiers.</summary>
        ChooseCaptain,

        /// <summary>Create direct reports.</summary>
        Hire,

        /// <summary>Change the definition of an employee below it.</summary>
        Retune,

        /// <summary>Retire an employee below it.</summary>
        Retire,

        /// <summary>Merge finished work.</summary>
        Land,

        /// <summary>Open and update pull requests.</summary>
        OpenPullRequest,

        /// <summary>Publish a release with a granted secret.</summary>
        Publish,

        /// <summary>Post where outsiders read.</summary>
        PostOutward,

        /// <summary>Create a repository and register it as a vessel.</summary>
        CreateVessel,

        /// <summary>Call a registered tool server.</summary>
        UseToolServer,

        /// <summary>Send work and questions to remote employees.</summary>
        ConsultOutside,

        /// <summary>Take on a request from an employee below it and perform the act under its own authority.</summary>
        ActForTeam,

        /// <summary>Read work and numbers outside its own subtree.</summary>
        ReadAcross,

        /// <summary>Create and change its own standing orders.</summary>
        SetStandingOrders,

        /// <summary>
        /// Write first in a linked channel of Slack or Teams (AG-16.6).
        /// </summary>
        UseChat
    }
}
