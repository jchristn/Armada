namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// What to place a dock for: the captain that will work in it, its vessel, who the work is for, and, for work that
    /// continues an existing branch, the Harbor whose repository holds that branch. Used for mission docks and for the
    /// reading docks of conversations and Model Context builds, so all of them are placed on a Harbor the same way.
    /// </summary>
    public class DockPlacementRequest
    {
        #region Public-Members

        /// <summary>
        /// What the dock is for, for logs (for example "mission msn_..." or "reading dock of conversation cnv_...").
        /// </summary>
        public string Purpose { get; set; } = "dock";

        /// <summary>
        /// The captain that will work in the dock.
        /// </summary>
        public Captain Captain { get; }

        /// <summary>
        /// The vessel.
        /// </summary>
        public Vessel Vessel { get; }

        /// <summary>
        /// Tenant the work belongs to, or null.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// User the work is for (with requireHarborForLaunch only that user's Harbors count), or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// The branch the dock checks out, or null.
        /// </summary>
        public string? BranchName { get; set; } = null;

        /// <summary>
        /// The Harbor whose repository already holds the branch (the dock must go there), or null.
        /// </summary>
        public string? BranchHarborId { get; set; } = null;

        /// <summary>
        /// True when the branch already lives in the Admiral host's repository (its most recent dock was created on the
        /// Admiral). The dock then stays on the Admiral, so a later stage never starts on a Harbor that lacks the commits.
        /// </summary>
        public bool BranchOnAdmiral { get; set; } = false;

        /// <summary>
        /// The Harbor the user chose for this work (a conversation pinned to a Harbor), or null to let the
        /// normal routing choose. The dock goes there or the work waits; it never falls back to another host.
        /// </summary>
        public string? RequestedHarborId { get; set; } = null;

        /// <summary>
        /// Hosts that cannot do this work, by host id, with the reason (AG-8.17). "admiral" is the Admiral's own host. Work that
        /// only such a host could take waits.
        /// </summary>
        public System.Collections.Generic.Dictionary<string, string> UnfitHosts { get; set; } = new System.Collections.Generic.Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Credential host whose verified usage authorized this admission. Null keeps existing placement.</summary>
        public string? RequiredCredentialHostId { get; set; }

        /// <summary>True when RequiredCredentialHostId is the Admiral's protected local usage identity.</summary>
        public bool CredentialHostIsAdmiral { get; set; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="vessel">Vessel.</param>
        public DockPlacementRequest(Captain captain, Vessel vessel)
        {
            Captain = captain ?? throw new ArgumentNullException(nameof(captain));
            Vessel = vessel ?? throw new ArgumentNullException(nameof(vessel));
        }

        #endregion
    }
}
