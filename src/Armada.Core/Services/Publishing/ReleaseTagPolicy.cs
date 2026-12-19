namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Enforces RequireMergeQueueForReleaseBranches for a tag, as <see cref="ProtectedBranchPolicy"/> does for a landing (AG-8.19).
    /// The Tag stage and the start of a release workflow ask it.
    /// </summary>
    public static class ReleaseTagPolicy
    {
        private const int _PageSize = 200;
        private const int _MaxPages = 25;

        /// <summary>
        /// Why a tag may not be made from a branch, or null when the vessel's settings allow it.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="vessel">Vessel.</param>
        /// <param name="branch">The branch whose commit is tagged.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null.</returns>
        /// <exception cref="ArgumentNullException">database or vessel is null.</exception>
        public static async Task<string?> RefusalAsync(DatabaseDriver database, Vessel vessel, string? branch, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(vessel);
            if (!vessel.RequireMergeQueueForReleaseBranches || !ProtectedBranchPolicy.IsReleaseBranch(vessel, branch)) return null;
            string name = branch!.Trim();
            if (name.StartsWith("refs/heads/", StringComparison.Ordinal)) name = name.Substring("refs/heads/".Length);
            EnumerationQuery query = new EnumerationQuery(_PageSize) { VesselId = vessel.Id, Status = MergeStatusEnum.Landed.ToString() };
            for (int page = 0; page < _MaxPages; page++)
            {
                EnumerationResult<MergeEntry> landed = await database.MergeEntries.EnumerateAsync(vessel.TenantId ?? Constants.DefaultTenantId, query, token).ConfigureAwait(false);
                if (landed.Objects.Any(e => String.Equals(e.BranchName, name, StringComparison.OrdinalIgnoreCase))) return null;
                if (landed.ContinuationToken == null) break;
                query.ContinuationToken = landed.ContinuationToken;
            }

            return "Branch " + name + " is a release branch, and this vessel lands release branches only through the merge queue. It has not landed there, so no tag is made from it. Land it through the merge queue and tag the branch it landed on.";
        }
    }
}
