namespace Armada.Core.Services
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
    /// Finds the reviews that stopped over an open dispute. They wait for its decision (reviews before 2.0.0 were stored as
    /// failed), and their work goes on when the dispute is decided, so a person is not told that they failed.
    /// </summary>
    internal sealed class StoppedReviewReader
    {
        private const int _MaxDisputes = 200;
        private readonly DatabaseDriver _Database;

        internal StoppedReviewReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Read the open disputes that stopped a review.
        /// </summary>
        /// <param name="filter">The disputes to look at.</param>
        /// <param name="voyageId">One voyage, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The id of the stopped review by dispute id.</returns>
        internal async Task<Dictionary<string, string>> ReadAsync(ScopedEnumerationFilter filter, string? voyageId, CancellationToken token)
        {
            Dictionary<string, string> stopped = new Dictionary<string, string>(StringComparer.Ordinal);
            DisputeCriteria criteria = new DisputeCriteria { State = DisputeStateEnum.Open, VoyageId = voyageId };
            EnumerationResult<Dispute> open = await _Database.Disputes.EnumeratePageAsync(new EnumerationQuery(_MaxDisputes), filter, criteria, token).ConfigureAwait(false);
            foreach (IGrouping<string, Dispute> voyage in open.Objects.Where(d => !String.IsNullOrEmpty(d.VoyageId)).GroupBy(d => d.VoyageId!, StringComparer.Ordinal))
            {
                List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Key, token).ConfigureAwait(false);
                HashSet<string> waiting = await DisputeWaits.ReadAsync(_Database, missions, token).ConfigureAwait(false);
                foreach (Dispute dispute in voyage)
                {
                    Finding? finding = await _Database.Findings.ReadAsync(dispute.Id, token).ConfigureAwait(false);
                    Mission? review = finding == null ? null : FindingContract.StoppedReview(finding, missions, waiting);
                    if (review != null) stopped[dispute.Id] = review.Id;
                }
            }

            return stopped;
        }
    }
}
