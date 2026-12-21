namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Proof that <c>captains.allowed_personas</c> may go (AG-1.5, AG-1.6): every captain that had a restriction has the
    /// duties it stands for, and at least one, because a captain without a duty row takes any duty. It reads the personas, so
    /// the column is dropped in the same run as their table. Stateless and thread safe.
    /// </summary>
    internal sealed class CaptainDutiesVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance.
        /// </summary>
        internal static readonly CaptainDutiesVerification Instance = new CaptainDutiesVerification();

        /// <inheritdoc />
        public string Name => "allowed personas against allowed duties";

        private CaptainDutiesVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.TableExistsAsync("personas", token).ConfigureAwait(false)) return new List<string>();
            LegacyPersonaIndex personas = await LegacyPersonaIndex.ReadAsync(context, token).ConfigureAwait(false);
            HashSet<string> stored = new HashSet<string>(await context.ReadColumnAsync("SELECT captain_id || ' ' || duty FROM captain_allowed_duties", token).ConfigureAwait(false), StringComparer.Ordinal);
            List<CaptainDutyPlan> plans = await CaptainDutyPlan.ReadAsync(context, personas, null, token).ConfigureAwait(false);
            // SystemTenantMoveStep has moved the captains of ten_system to default by now, but not the personas they were
            // planned from, so a captain of default may owe its duties to the personas of either tenant.
            List<CaptainDutyPlan> system = await CaptainDutyPlan.ReadAsync(context, personas, Constants.SystemTenantId, token).ConfigureAwait(false);
            HashSet<string> moved = new HashSet<string>(system.Where(plan => (plan.TenantId ?? Constants.DefaultTenantId) == Constants.DefaultTenantId && Rows(plan).All(stored.Contains)).Select(plan => plan.CaptainId), StringComparer.Ordinal);
            return plans.Where(plan => !moved.Contains(plan.CaptainId))
                .SelectMany(Rows)
                .Where(row => !stored.Contains(row))
                .Select(row => "captain and duty " + row + " are missing").ToList();
        }

        private static IEnumerable<string> Rows(CaptainDutyPlan plan)
        {
            return plan.Duties.Select(duty => plan.CaptainId + " " + duty);
        }
    }
}
