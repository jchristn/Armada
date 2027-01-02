namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// The Admiral's side of Harbor-hosted docks: asks a Harbor whether it can serve a vessel, and has it create and
    /// remove mission docks on its host.
    /// </summary>
    public class HarborDockClient
    {
        #region Public-Members

        /// <summary>
        /// How long to wait for a Harbor to say whether it can serve a vessel.
        /// </summary>
        public int ResolveTimeoutMs { get; set; } = 30000;

        /// <summary>
        /// How long to wait for a Harbor to create a dock (which may include a first clone).
        /// </summary>
        public int ProvisionTimeoutMs { get; set; } = 600000;

        /// <summary>
        /// How long to wait for a Harbor to remove a dock.
        /// </summary>
        public int ReclaimTimeoutMs { get; set; } = 120000;

        /// <summary>
        /// The Harbor connections.
        /// </summary>
        public HarborConnectionManager Harbors { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harbors">Harbor connections.</param>
        public HarborDockClient(HarborConnectionManager harbors)
        {
            Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask a Harbor where it would serve a vessel's repository from.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="vessel">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null when the Harbor did not answer in time.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected or does not host docks.</exception>
        public Task<HarborDockResult?> ResolveAsync(string harborId, Vessel vessel, CancellationToken token = default)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            HarborDockRequest request = NewRequest(HarborDockOperationEnum.Resolve, vessel);
            return Harbors.SendDockAsync(harborId, request, ResolveTimeoutMs, token);
        }

        /// <summary>
        /// Have a Harbor create a mission dock.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="vessel">Vessel.</param>
        /// <param name="branchName">Mission branch.</param>
        /// <param name="dockName">Dock folder name (the mission identifier).</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="baseBranch">Start point for a new branch, or null for the vessel default.</param>
        /// <returns>The result, or null when the Harbor did not answer in time.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected or does not host docks.</exception>
        public Task<HarborDockResult?> ProvisionAsync(string harborId, Vessel vessel, string branchName, string dockName, CancellationToken token = default, string? baseBranch = null)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            HarborDockRequest request = NewRequest(HarborDockOperationEnum.Provision, vessel);
            request.BranchName = branchName;
            // A new branch starts at DefaultBranch on the Harbor; a forking hierarchy child starts at its parent's branch.
            if (!String.IsNullOrWhiteSpace(baseBranch)) request.DefaultBranch = baseBranch!;
            request.DockName = dockName;
            return Harbors.SendDockAsync(harborId, request, ProvisionTimeoutMs, token);
        }

        /// <summary>
        /// Have a Harbor remove a mission dock.
        /// </summary>
        /// <param name="dock">The Harbor-hosted dock.</param>
        /// <param name="vessel">Its vessel, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null when the Harbor did not answer in time.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected or does not host docks.</exception>
        public Task<HarborDockResult?> ReclaimAsync(Dock dock, Vessel? vessel, CancellationToken token = default)
        {
            if (dock == null) throw new ArgumentNullException(nameof(dock));
            if (String.IsNullOrWhiteSpace(dock.HarborId)) throw new ArgumentException("The dock is not on a Harbor.", nameof(dock));
            HarborDockRequest request = new HarborDockRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                Operation = HarborDockOperationEnum.Reclaim,
                VesselId = dock.VesselId,
                VesselName = vessel?.Name ?? dock.VesselId,
                WorktreePath = dock.WorktreePath,
                RepositoryPath = dock.RepositoryPath
            };
            return Harbors.SendDockAsync(dock.HarborId!, request, ReclaimTimeoutMs, token);
        }

        /// <summary>
        /// Have a Harbor remove a mission dock, and say whether it is confirmed gone.
        /// </summary>
        /// <param name="dock">The Harbor-hosted dock.</param>
        /// <param name="vessel">Its vessel, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What came of it; only Removed means that the worktree is gone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when dock is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the dock is not on a Harbor.</exception>
        public async Task<DockRemovalResult> RemoveAsync(Dock dock, Vessel? vessel, CancellationToken token = default)
        {
            if (dock == null) throw new ArgumentNullException(nameof(dock));
            if (String.IsNullOrWhiteSpace(dock.HarborId)) throw new ArgumentException("The dock is not on a Harbor.", nameof(dock));
            string harbor = "Harbor " + Harbors.Describe(dock.HarborId!);
            if (!Harbors.IsConnected(dock.HarborId!)) return new DockRemovalResult(DockRemovalOutcomeEnum.NotConnected, harbor + " is not connected.");
            if (!Harbors.HostsDocks(dock.HarborId!)) return new DockRemovalResult(DockRemovalOutcomeEnum.Refused, harbor + " does not host docks; update it.");

            HarborDockResult? result;
            try
            {
                result = await ReclaimAsync(dock, vessel, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                // The link closed after the check above. The Harbor may have read the request, so nothing is known.
                return new DockRemovalResult(DockRemovalOutcomeEnum.NoAnswer, harbor + " did not answer: " + ex.Message);
            }

            if (result == null) return new DockRemovalResult(DockRemovalOutcomeEnum.NoAnswer, harbor + " did not answer within " + (ReclaimTimeoutMs / 1000) + " seconds.");
            if (result.Success) return new DockRemovalResult(DockRemovalOutcomeEnum.Removed);
            // A Harbor that tried names the worktree it could not remove; one that declined, or never got to it, does not.
            return new DockRemovalResult(String.IsNullOrEmpty(result.WorktreePath) ? DockRemovalOutcomeEnum.Refused : DockRemovalOutcomeEnum.Failed,
                harbor + " did not remove the worktree: " + (result.Message ?? "it did not say why"));
        }

        /// <summary>
        /// Ask a Harbor to create a scratch workspace directory under its own docks folder (AG-6.8).
        /// </summary>
        /// <param name="harborId">Harbor.</param>
        /// <param name="scratchId">Scratch workspace id (swk_), the directory's name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null when the Harbor did not answer in time.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected or does not host docks.</exception>
        public Task<HarborDockResult?> ProvisionScratchAsync(string harborId, string scratchId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (String.IsNullOrWhiteSpace(scratchId)) throw new ArgumentNullException(nameof(scratchId));
            return Harbors.SendDockAsync(harborId, ScratchRequest(HarborDockOperationEnum.ProvisionScratch, scratchId, null), ResolveTimeoutMs, token);
        }

        /// <summary>
        /// Ask a Harbor to remove, or to measure, a scratch workspace directory it made (AG-6.8, AG-6.28).
        /// </summary>
        /// <param name="harborId">Harbor.</param>
        /// <param name="operation">ReclaimScratch or MeasureScratch.</param>
        /// <param name="path">The directory the Harbor reported when it made it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, or null when the Harbor did not answer in time.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the Harbor is not connected or does not host docks.</exception>
        public Task<HarborDockResult?> ScratchAsync(string harborId, HarborDockOperationEnum operation, string path, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (String.IsNullOrWhiteSpace(path)) throw new ArgumentNullException(nameof(path));
            return Harbors.SendDockAsync(harborId, ScratchRequest(operation, null, path), ReclaimTimeoutMs, token);
        }

        /// <summary>
        /// Ask links from one of a tenant's connected Harbors (AG-6.17).
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="links">Links.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What is wrong with each link that did not answer, or one line that says why none was asked.</returns>
        /// <exception cref="ArgumentNullException">Thrown when links is null.</exception>
        public async Task<List<string>> CheckLinksAsync(string? tenantId, IReadOnlyCollection<string> links, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(links);
            List<Harbor> candidates = await Harbors.ListCandidatesAsync(tenantId, false, null, token).ConfigureAwait(false);
            Harbor? chosen = candidates.FirstOrDefault(h => Harbors.Supports(h.Id, HarborProtocol.LinkCheckCapability));
            if (chosen == null) return new List<string> { _LinksNotAsked + "no connected Harbor can ask them. Connect a Harbor, or update it" };
            HarborDockRequest request = new HarborDockRequest { RequestId = Guid.NewGuid().ToString("N"), Operation = HarborDockOperationEnum.CheckLinks, VesselName = "link check", Links = links.ToList() };
            try
            {
                HarborDockResult? result = await Harbors.SendDockAsync(chosen.Id, request, ReclaimTimeoutMs, token).ConfigureAwait(false);
                if (result?.LinkProblems != null) return result.LinkProblems;
                return new List<string> { _LinksNotAsked + "Harbor " + chosen.Name + (result == null ? " did not answer" : " answered: " + (result.Message ?? "nothing")) };
            }
            catch (InvalidOperationException ex)
            {
                return new List<string> { _LinksNotAsked + ex.Message };
            }
        }

        #endregion

        #region Private-Methods

        private const string _LinksNotAsked = "the links could not be checked: ";

        private static HarborDockRequest ScratchRequest(HarborDockOperationEnum operation, string? scratchId, string? path)
        {
            return new HarborDockRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                Operation = operation,
                VesselId = String.Empty,
                VesselName = "scratch workspace",
                DockName = scratchId,
                WorktreePath = path
            };
        }

        private static HarborDockRequest NewRequest(HarborDockOperationEnum operation, Vessel vessel)
        {
            return new HarborDockRequest
            {
                RequestId = Guid.NewGuid().ToString("N"),
                Operation = operation,
                VesselId = vessel.Id,
                VesselName = vessel.Name,
                RepoUrl = String.IsNullOrWhiteSpace(vessel.RepoUrl) ? null : vessel.RepoUrl,
                DefaultBranch = String.IsNullOrWhiteSpace(vessel.DefaultBranch) ? "main" : vessel.DefaultBranch
            };
        }

        #endregion
    }
}
