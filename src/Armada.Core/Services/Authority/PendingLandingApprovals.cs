namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The landing proposals (<c>retry_landing</c>) that wait for a person, for one run of a mission. Whoever files one enters
    /// first, looks for one that waits already, and leaves after filing, so that one landing is asked about once. Thread safe
    /// within one Admiral.
    /// </summary>
    public static class PendingLandingApprovals
    {
        #region Private-Members

        private const int _PageSize = 1000;

        // Two missions that share a gate only wait for each other's filing, and the number of gates never grows.
        private static readonly SemaphoreSlim[] _Gates = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Wait until nobody else files a landing proposal of a mission. Do not enter again before leaving.
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Dispose it to leave.</returns>
        /// <exception cref="ArgumentNullException">Thrown when missionId is null or empty.</exception>
        public static async Task<IDisposable> EnterAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            SemaphoreSlim gate = _Gates[(missionId.GetHashCode(StringComparison.Ordinal) & Int32.MaxValue) % _Gates.Length];
            await gate.WaitAsync(token).ConfigureAwait(false);
            return new AmbientScope(() => gate.Release());
        }

        /// <summary>
        /// The proposals to land the work of a mission's current run that wait for an answer, from Armada or from a call of a
        /// run, the oldest first. One that lapsed, was answered, or asks about an earlier run is left out, and so is a card that a
        /// person made for themselves.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="mission">Stored mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The proposals, without their diffs.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or mission is null.</exception>
        public static async Task<List<Proposal>> FindAsync(DatabaseDriver database, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(mission);
            // A proposal of a run names the mission of its caller, so the mission to land is read from the basis.
            ProposalQuery query = new ProposalQuery
            {
                TenantId = String.IsNullOrEmpty(mission.TenantId) ? Constants.DefaultTenantId : mission.TenantId,
                ToolName = HeldLandingDenials.LandingToolName,
                Status = ProposalStatusEnum.Pending,
                OpenAtUtc = DateTime.UtcNow,
                Order = EnumerationOrderEnum.CreatedAscending,
                MaxResults = _PageSize
            };
            List<Proposal> found = new List<Proposal>();
            int read = 0;
            while (true)
            {
                query.Skip = read;
                EnumerationResult<Proposal> page = await database.Proposals.EnumerateAsync(query, token).ConfigureAwait(false);
                found.AddRange(page.Objects.Where(p => IsOfCurrentRun(p, mission)));
                read += page.Objects.Count;
                if (page.Objects.Count == 0 || read >= page.TotalRecords) return found;
            }
        }

        #endregion

        #region Private-Methods

        private static bool IsOfCurrentRun(Proposal proposal, Mission mission)
        {
            if (proposal.Source != ProposalSourceEnum.Captain || proposal.BasisKind != ProposalBasisEnum.BranchHead) return false;
            if (!String.Equals(proposal.BasisReference, mission.Id, StringComparison.Ordinal)) return false;
            if (mission.StartedUtc.HasValue) return proposal.CreatedUtc >= mission.StartedUtc.Value;
            // A mission that waits for its next run has no start; its last run is told apart by the commit it left.
            return String.Equals(proposal.BasisValue, mission.CommitHash, StringComparison.Ordinal);
        }

        #endregion
    }
}
