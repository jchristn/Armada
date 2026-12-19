namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What the remote of a vessel stops, as Armada read it (AG-8.19). Nothing is changed on the remote.
    /// </summary>
    public class RemoteProtection
    {
        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Owner and name of the repository, or null when the remote is not one Armada can ask.
        /// </summary>
        public string? Repository { get; set; } = null;

        /// <summary>
        /// The branch releases are made from.
        /// </summary>
        public string Branch { get; set; } = "";

        /// <summary>
        /// Whether a person with push access can move that branch.
        /// </summary>
        public RemoteProtectionStateEnum BranchState { get; set; } = RemoteProtectionStateEnum.Unknown;

        /// <summary>
        /// The tags of releases, such as v*.
        /// </summary>
        public string TagPattern { get; set; } = "";

        /// <summary>
        /// Whether a person with push access can move or delete such a tag.
        /// </summary>
        public RemoteProtectionStateEnum TagState { get; set; } = RemoteProtectionStateEnum.Unknown;

        /// <summary>
        /// Whether a person with push access is stopped from pushing a new such tag. It matters where a workflow publishes on a tag.
        /// </summary>
        public RemoteProtectionStateEnum TagCreationState { get; set; } = RemoteProtectionStateEnum.Unknown;

        /// <summary>
        /// Who publishes this vessel's releases.
        /// </summary>
        public ReleasePublisherEnum Publisher { get; set; } = ReleasePublisherEnum.Agent;

        /// <summary>
        /// Whether the remote protects what the vessel's way of publishing relies on.
        /// </summary>
        public bool ReadyToPublish { get; set; } = false;

        /// <summary>
        /// What is open or could not be read, one sentence each, with what to do.
        /// </summary>
        [CollectionBound(16, Reason = "One line for each thing that is read")]
        public List<string> Findings { get; set; } = new List<string>();

        /// <summary>
        /// When it was read.
        /// </summary>
        public DateTime CheckedUtc { get; set; } = DateTime.UtcNow;
    }
}
