namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Settings;

    /// <summary>
    /// Plans: seeded from settings, read by name, turned into Admiral entitlements.
    /// </summary>
    public class PlanService
    {
        private readonly string _Header = "[PlanService] ";
        private readonly OnboardingContext _Context;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <exception cref="ArgumentNullException">The context is null.</exception>
        public PlanService(OnboardingContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Seed the free plan, and the paid plans when billing is enabled.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task SeedAsync(CancellationToken token = default)
        {
            await _Context.Database.Plans.UpsertAsync(ToPlan(_Context.Settings.FreePlan), token).ConfigureAwait(false);
            if (_Context.Payments.Enabled)
            {
                foreach (PlanDefinition definition in _Context.Settings.Payments.PaidPlans)
                {
                    if (definition.MonthlyPriceCents > 0 && String.IsNullOrWhiteSpace(definition.ProviderPriceId))
                    {
                        _Context.Logging.Warn(_Header + "paid plan " + definition.Name + " has no ProviderPriceId and cannot be subscribed to");
                    }

                    await _Context.Database.Plans.UpsertAsync(ToPlan(definition), token).ConfigureAwait(false);
                }
            }

            Plan? defaultPlan = await _Context.Database.Plans.ReadAsync(_Context.Settings.DefaultPlan, token).ConfigureAwait(false);
            if (defaultPlan == null) _Context.Logging.Warn(_Header + "the default plan " + _Context.Settings.DefaultPlan + " does not exist; sign-ups will fail");
        }

        /// <summary>
        /// Plans for the plans page.
        /// </summary>
        /// <param name="includeNonPublic">Include plans that are not public (staff).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Plans.</returns>
        public async Task<List<Plan>> ListAsync(bool includeNonPublic, CancellationToken token = default)
        {
            List<Plan> plans = await _Context.Database.Plans.ListAsync(token).ConfigureAwait(false);
            return includeNonPublic ? plans : plans.Where(p => p.Public).ToList();
        }

        /// <summary>
        /// Read a plan.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Plan.</returns>
        /// <exception cref="OnboardingException">400 when there is no such plan.</exception>
        public async Task<Plan> GetAsync(string? name, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(name)) throw OnboardingException.BadRequest("PlanName is required.");
            Plan? plan = await _Context.Database.Plans.ReadAsync(name.Trim(), token).ConfigureAwait(false);
            if (plan == null) throw OnboardingException.BadRequest("There is no plan named " + name.Trim() + ".");
            return plan;
        }

        /// <summary>
        /// Read a plan, or null.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Plan or null.</returns>
        public Task<Plan?> FindAsync(string? name, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(name)) return Task.FromResult<Plan?>(null);
            return _Context.Database.Plans.ReadAsync(name.Trim(), token);
        }

        /// <summary>
        /// The plan with a provider price id, or null.
        /// </summary>
        /// <param name="priceId">Provider price id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Plan or null.</returns>
        public async Task<Plan?> FindByPriceAsync(string? priceId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(priceId)) return null;
            List<Plan> plans = await _Context.Database.Plans.ListAsync(token).ConfigureAwait(false);
            return plans.FirstOrDefault(p => String.Equals(p.ProviderPriceId, priceId, StringComparison.Ordinal));
        }

        /// <summary>
        /// The Admiral entitlements a plan grants.
        /// </summary>
        /// <param name="plan">Plan.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <returns>Entitlements.</returns>
        /// <exception cref="ArgumentNullException">The plan is null.</exception>
        public static TenantEntitlements ToEntitlements(Plan plan, string tenantId)
        {
            ArgumentNullException.ThrowIfNull(plan);
            return new TenantEntitlements
            {
                TenantId = tenantId,
                PlanName = plan.Name,
                MaxUsers = plan.Entitlements.MaxUsers,
                MaxCaptains = plan.Entitlements.MaxCaptains,
                MaxHarbors = plan.Entitlements.MaxHarbors,
                MaxVessels = plan.Entitlements.MaxVessels,
                MaxEmployees = plan.Entitlements.MaxEmployees,
                MaxExecutives = plan.Entitlements.MaxExecutives,
                MaxConcurrentMissions = plan.Entitlements.MaxConcurrentMissions,
                RetentionDays = plan.Entitlements.RetentionDays,
                MaxArtifactStorageBytes = plan.Entitlements.MaxArtifactStorageBytes,
                MaxScratchStorageBytes = plan.Entitlements.MaxScratchStorageBytes,
                MaxToolServers = plan.Entitlements.MaxToolServers,
                MaxSecrets = plan.Entitlements.MaxSecrets,
                MaxRegistries = plan.Entitlements.MaxRegistries,
                MaxStandingOrders = plan.Entitlements.MaxStandingOrders,
                MaxWakesPerDay = plan.Entitlements.MaxWakesPerDay,
                MaxTriggers = plan.Entitlements.MaxTriggers
            };
        }

        private static Plan ToPlan(PlanDefinition definition)
        {
            return new Plan
            {
                Name = definition.Name,
                DisplayName = definition.DisplayName ?? definition.Name,
                Description = definition.Description,
                MonthlyPriceCents = definition.MonthlyPriceCents,
                Currency = definition.Currency,
                ProviderPriceId = definition.ProviderPriceId,
                Public = definition.Public,
                Entitlements = definition.Entitlements.Clone()
            };
        }
    }
}
