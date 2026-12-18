namespace Armada.Core.Services.Containment
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Everything the containment level is decided from.
    /// </summary>
    public sealed class ContainmentFacts
    {
        /// <summary>
        /// Where the Admiral runs.
        /// </summary>
        public HostIdentity Admiral { get; set; } = new HostIdentity();

        /// <summary>
        /// Whether the Admiral hosts tenants, whose Harbors are never on its computer.
        /// </summary>
        public bool Hosted { get; set; } = false;

        /// <summary>
        /// Whether captains run on a Harbor or not at all.
        /// </summary>
        public bool HarborRequired { get; set; } = false;

        /// <summary>
        /// Name of an active captain that runs inside the Admiral, or null.
        /// </summary>
        public string? CaptainInAdmiral { get; set; } = null;

        /// <summary>
        /// Name of an active vessel with a checkout on the Admiral's computer, where its commands run, or null.
        /// </summary>
        public string? VesselOnAdmiral { get; set; } = null;

        /// <summary>
        /// Whether the permissions of the Admiral's data could be checked.
        /// </summary>
        public bool DataChecked { get; set; } = false;

        /// <summary>
        /// Paths of the Admiral's data that another account can read.
        /// </summary>
        public List<string> OpenPaths { get; set; } = new List<string>();

        /// <summary>
        /// The connected Harbors.
        /// </summary>
        public List<ContainmentHarbor> Harbors { get; set; } = new List<ContainmentHarbor>();
    }
}
