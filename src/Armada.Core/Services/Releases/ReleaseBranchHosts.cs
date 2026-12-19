namespace Armada.Core.Services.Releases
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Finds the branch of a release on the Harbor that built it. The branch was never on the Admiral, so it is merged there.
    /// </summary>
    public sealed class ReleaseBranchHosts : IReleaseBranchHosts
    {
        private readonly DatabaseDriver _Database;
        private readonly ReleaseGit _Git;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="git">Git of releases.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ReleaseBranchHosts(DatabaseDriver database, ReleaseGit git)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Git = git ?? throw new ArgumentNullException(nameof(git));
        }

        /// <inheritdoc />
        public async Task<Dock?> FindAsync(MergeEntry entry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(entry);
            if (entry.BranchName?.StartsWith(ReleaseBuilder.BranchPrefix, StringComparison.Ordinal) != true) return null;
            ReleaseRun? run = await _Database.ReleaseRuns.ReadAsync(entry.BranchName.Substring(ReleaseBuilder.BranchPrefix.Length), token).ConfigureAwait(false);
            if (run?.HarborId == null || run.TenantId != entry.TenantId || run.VesselId != entry.VesselId || run.BranchName != entry.BranchName) return null;
            Vessel? vessel = await _Database.Vessels.ReadAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false);
            if (vessel == null) return null;
            Dock dock = new Dock(vessel.Id) { TenantId = run.TenantId, BranchName = entry.BranchName, HarborId = run.HarborId };
            try
            {
                ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
                dock.RepositoryPath = repository.Path;
                // The queue works next to the dock, so this names a folder that a release may have.
                dock.WorktreePath = await repository.Host.CreateDirectoryAsync(run.ReleaseId, "merge", token).ConfigureAwait(false);
            }
            catch (ReleaseHostAwayException)
            {
                // The entry waits for the Harbor. Its repository is asked for again then.
                dock.RepositoryPath = "(on that Harbor)";
            }

            return dock;
        }
    }
}
