namespace Armada.Core.Services.Routing
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The slice estimates and fit results stored with a plan (AG-6.2), and the employees' envelopes (AG-6.1).
    /// </summary>
    public sealed class PlanSliceFitSource : ISliceFitSource
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public PlanSliceFitSource(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<SliceFitFacts?> ReadMissionAsync(Mission mission, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            PlanSlice? slice = await _Database.PlanSlices.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            // During fan-out the slice is stored but does not know its mission yet; the mission knows its plan and number.
            if (slice == null && !String.IsNullOrEmpty(mission.ArchitectSourceMissionId) && mission.ArchitectPlanIndex.HasValue)
                slice = await _Database.PlanSlices.ReadAsync(mission.ArchitectSourceMissionId, mission.ArchitectPlanIndex.Value + 1, token).ConfigureAwait(false);
            if (slice == null) return null;
            return new SliceFitFacts
            {
                FitResult = slice.FitResult?.ToString(),
                Files = slice.Estimate?.Files,
                Steps = slice.Estimate?.Steps,
                ContextTokens = slice.Estimate?.ContextTokens
            };
        }

        /// <inheritdoc />
        public async Task<bool?> FitsAsync(SliceTierQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (String.IsNullOrEmpty(query.EmployeeId)) return null;
            EmployeeEnvelope? envelope = EnvelopeScopes.Choose(
                await _Database.EmployeeEnvelopes.EnumerateByEmployeeAsync(query.TenantId ?? Constants.DefaultTenantId, query.EmployeeId, token).ConfigureAwait(false),
                query.Duty, query.Tier, null);
            if (envelope == null) return null;
            SliceFit fit = new SliceFit();
            SliceFitChecker.Check(new SliceFitInput
            {
                Estimate = new SliceEstimate { Files = query.Files, Steps = query.Steps, ContextTokens = query.ContextTokens },
                EmployeeEnvelope = envelope
            }, fit);
            return fit.Result == SliceFitResultEnum.Fits ? true : SliceFitChecker.Blocks(fit.Result) ? false : null;
        }
    }
}
