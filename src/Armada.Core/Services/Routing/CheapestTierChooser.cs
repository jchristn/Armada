namespace Armada.Core.Services.Routing
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Cheapest first (AG-6.4): a slice that names no employee tier is given the lowest tier whose envelope fits, for the employee
    /// <see cref="StageEmployeeResolver"/> chose. The tier becomes the mission's tier floor, so the router takes the cheapest
    /// captain at or above it and the ladder tiers up on failure as it always has. Nothing is chosen when no tier is known to fit:
    /// the fit check reports that slice, and routing stays as it was.
    /// </summary>
    public static class CheapestTierChooser
    {
        /// <summary>
        /// The lowest tier whose envelope fits.
        /// </summary>
        /// <param name="fit">Fit source.</param>
        /// <param name="query">Employee, duty and estimate; the tier is ignored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tier, or null when no tier is known to fit.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<CaptainTierEnum?> ChooseAsync(ISliceFitSource fit, SliceTierQuery query, CancellationToken token = default)
        {
            if (fit == null) throw new ArgumentNullException(nameof(fit));
            if (query == null) throw new ArgumentNullException(nameof(query));
            if (!query.Files.HasValue && !query.Steps.HasValue && !query.ContextTokens.HasValue) return null;
            foreach (CaptainTierEnum tier in new[] { CaptainTierEnum.Economy, CaptainTierEnum.Standard, CaptainTierEnum.Premium })
            {
                SliceTierQuery asked = new SliceTierQuery
                {
                    TenantId = query.TenantId, EmployeeId = query.EmployeeId, Duty = query.Duty, Tier = tier,
                    Files = query.Files, Steps = query.Steps, ContextTokens = query.ContextTokens
                };
                if (await fit.FitsAsync(asked, token).ConfigureAwait(false) == true) return tier;
            }

            return null;
        }

        /// <summary>
        /// Give a mission the lowest tier that fits when nothing chose its tier or captain.
        /// </summary>
        /// <param name="fit">Fit source.</param>
        /// <param name="mission">Mission, before it is stored.</param>
        /// <param name="estimate">The slice's estimate.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tier set, or null when the mission was left as it was.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<CaptainTierEnum?> ApplyAsync(ISliceFitSource fit, Mission mission, SliceFitFacts? estimate, CancellationToken token = default)
        {
            if (fit == null) throw new ArgumentNullException(nameof(fit));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (estimate == null || mission.Tier.HasValue || mission.CaptainTarget != null || !String.IsNullOrEmpty(mission.RequestedCaptainId)) return null;
            CaptainTierEnum? tier = await ChooseAsync(fit, new SliceTierQuery
            {
                TenantId = mission.TenantId, EmployeeId = mission.EmployeeId, Duty = DutyResolver.OfOrBuild(mission),
                Files = estimate.Files, Steps = estimate.Steps, ContextTokens = estimate.ContextTokens
            }, token).ConfigureAwait(false);
            if (tier.HasValue) mission.Tier = tier;
            return tier;
        }
    }
}
