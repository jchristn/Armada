namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Runtime.CompilerServices;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A dock service that stores docks without git: each provision makes a folder under a temporary root and a dock row,
    /// and each reclaim deactivates the row and removes the folder. It records what was asked of it.
    /// </summary>
    public sealed class RecordingDockService : IDockService, IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Branch names provisioned, in order.
        /// </summary>
        public List<string> Provisioned { get; } = new List<string>();

        /// <summary>
        /// Dock ids reclaimed, in order.
        /// </summary>
        public List<string> Reclaimed { get; } = new List<string>();

        /// <summary>
        /// When true, a provision on the Admiral fails the way a failed checkout does (null).
        /// </summary>
        public bool Fail { get; set; } = false;

        /// <summary>
        /// Folder the docks are made under.
        /// </summary>
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "armada-reading-" + Guid.NewGuid().ToString("N"));

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database the dock rows go to.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public RecordingDockService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId = null, CancellationToken token = default)
        {
            lock (Provisioned) Provisioned.Add(branchName);
            if (Fail) return null;
            string path = Path.Combine(Root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            Dock dock = new Dock(vessel.Id) { TenantId = vessel.TenantId, UserId = vessel.UserId, CaptainId = captain.Id, BranchName = branchName, WorktreePath = path };
            return await _Database.Docks.CreateAsync(dock, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, CancellationToken token = default)
        {
            lock (Provisioned) Provisioned.Add(branchName);
            Dock dock = new Dock(vessel.Id) { TenantId = vessel.TenantId, UserId = vessel.UserId, CaptainId = captain.Id, BranchName = branchName, WorktreePath = "/harbor/" + branchName, HarborId = harborId };
            return await _Database.Docks.CreateAsync(dock, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ReclaimAsync(string dockId, string? tenantId = null, CancellationToken token = default, string? forceReason = null, [CallerMemberName] string caller = "")
        {
            lock (Reclaimed) Reclaimed.Add(dockId);
            Dock? dock = await _Database.Docks.ReadAsync(dockId, token).ConfigureAwait(false);
            if (dock == null) return false;
            dock.Active = false;
            await _Database.Docks.UpdateAsync(dock, token).ConfigureAwait(false);
            if (dock.WorktreePath != null && Directory.Exists(dock.WorktreePath)) Directory.Delete(dock.WorktreePath, true);
            return true;
        }

        /// <inheritdoc />
        public Task RepairAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<DockRemovalResult> UnstickAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            return Task.FromResult(new DockRemovalResult(Armada.Core.Enums.DockRemovalOutcomeEnum.Removed));
        }

        /// <inheritdoc />
        public Task<bool> DeleteAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            return Task.FromResult(false);
        }

        /// <inheritdoc />
        public Task PurgeAsync(string dockId, string? tenantId = null, CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            try
            {
                if (Directory.Exists(Root)) Directory.Delete(Root, true);
            }
            catch (IOException)
            {
            }
        }

        #endregion
    }
}
