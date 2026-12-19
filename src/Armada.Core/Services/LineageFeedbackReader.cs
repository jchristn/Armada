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
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads findings, disputes and escalations for the retrospective of a lineage (AG-7.13).
    /// </summary>
    public sealed class LineageFeedbackReader : ILineageFeedback
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public LineageFeedbackReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<LineageFeedback> ReadAsync(string? tenantId, IReadOnlyList<string> lineageIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineageIds);
            List<Finding> findings = await _Database.Findings.EnumerateByLineagesAsync(lineageIds, token).ConfigureAwait(false);
            return new LineageFeedback
            {
                Findings = findings.Where(f => f.TenantId == tenantId).Select(OutcomeOf).ToList(),
                Disputes = await _Database.Disputes.CountByLineagesAsync(lineageIds, token).ConfigureAwait(false),
                Escalations = await _Database.Escalations.CountByLineagesAsync(lineageIds, token).ConfigureAwait(false)
            };
        }

        /// <summary>
        /// What became of one finding. One that is not closed yet is open, whatever its addressee answered.
        /// </summary>
        /// <param name="finding">Finding.</param>
        /// <returns>The outcome.</returns>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public static FindingOutcome OutcomeOf(Finding finding)
        {
            ArgumentNullException.ThrowIfNull(finding);
            bool closed = finding.State == FindingStateEnum.Closed;
            return new FindingOutcome
            {
                Id = finding.Id,
                LineageId = finding.LineageId ?? "",
                AuthorEmployeeId = finding.AuthorEmployeeId,
                AddresseeEmployeeId = finding.AddresseeEmployeeId,
                Outcome = !closed ? FindingOutcomeKindEnum.Open : finding.Disposition switch
                {
                    FindingDispositionEnum.Fixed => FindingOutcomeKindEnum.Fixed,
                    FindingDispositionEnum.Deferred => finding.Upheld == false ? FindingOutcomeKindEnum.Rejected : FindingOutcomeKindEnum.Deferred,
                    FindingDispositionEnum.Duplicate => FindingOutcomeKindEnum.Duplicate,
                    // Overruled before its addressee answered, when the review rounds ran out.
                    _ => FindingOutcomeKindEnum.Rejected
                },
                Upheld = closed && finding.Upheld == true,
                Subject = "a " + finding.SubjectKind.ToString().ToLowerInvariant() + (String.IsNullOrEmpty(finding.File) ? "" : " at " + finding.File + (finding.Line == null ? "" : ":" + finding.Line))
            };
        }
    }
}
