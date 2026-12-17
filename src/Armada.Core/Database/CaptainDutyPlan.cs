namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a captain's allowed_personas become in 2.0 (AG-1.5): the duties it may take, and where that says something
    /// else than the names did. Read-only after it is built.
    /// </summary>
    internal sealed class CaptainDutyPlan
    {
        /// <summary>
        /// Id of the captain.
        /// </summary>
        internal string CaptainId { get; private init; } = "";

        /// <summary>
        /// Tenant of the captain, or null.
        /// </summary>
        internal string? TenantId { get; private init; } = null;

        /// <summary>
        /// The duties, never empty: a captain with no duty row takes any duty.
        /// </summary>
        internal List<DutyEnum> Duties { get; private init; } = new List<DutyEnum>();

        /// <summary>
        /// What could not be kept exactly, or null.
        /// </summary>
        internal UpgradeFinding? Finding { get; private init; } = null;

        /// <summary>
        /// Plan every captain that has a restriction.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="personas">The personas.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One plan for each captain with allowed personas; empty when the column is gone.</returns>
        internal static async Task<List<CaptainDutyPlan>> ReadAsync(SchemaStepContext context, LegacyPersonaIndex personas, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(personas);
            if (!await context.ColumnExistsAsync("captains", "allowed_personas", token).ConfigureAwait(false)) return new List<CaptainDutyPlan>();

            // The router and the ladder selector restrict on any text, so a value of blanks refuses every persona as well.
            return await context.QueryAsync("SELECT id, tenant_id, name, allowed_personas FROM captains WHERE allowed_personas IS NOT NULL AND allowed_personas <> '' ORDER BY id", reader =>
            {
                string? tenant = reader.IsDBNull(1) ? null : reader.GetString(1);
                return Create(reader.GetString(0), tenant, reader.GetString(2), reader.GetString(3), personas.OfTenant(tenant).Select(p => p.Name).ToList());
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Plan one captain.
        /// </summary>
        /// <param name="captainId">Captain id.</param>
        /// <param name="tenantId">Tenant, or null.</param>
        /// <param name="captainName">Captain name, for the finding.</param>
        /// <param name="allowedPersonas">Stored value: a JSON array of persona names.</param>
        /// <param name="personaNames">Names of the personas of the captain's tenant.</param>
        /// <returns>The plan.</returns>
        internal static CaptainDutyPlan Create(string captainId, string? tenantId, string captainName, string allowedPersonas, IReadOnlyList<string> personaNames)
        {
            List<string> allowed = Parse(allowedPersonas, out bool readable);
            List<DutyEnum> duties = allowed.Select(name => LegacyPersonaDuties.DutyFor(name)).Distinct().OrderBy(d => d).ToList();
            UpgradeFinding? finding = null;
            if (allowed.Count == 0)
            {
                // 1.x gave such a captain no stage at all. No duty row would lift the restriction, so it gets the narrowest.
                duties.Add(DutyEnum.General);
                finding = Found(captainName, (readable ? "Its allowed personas were an empty list" : "Its allowed personas could not be read")
                    + ", so it took no stage. It may now take the duty General only. Set its allowed duties, or deactivate it.");
            }
            else
            {
                List<string> added = personaNames.Where(name => duties.Contains(LegacyPersonaDuties.DutyFor(name)) && !allowed.Any(a => LegacyPersonaDuties.Matches(a, name)))
                    .Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToList();
                List<string> unknown = allowed.Where(a => LegacyPersonaDuties.DutyFor(a) == DutyEnum.General && !personaNames.Any(name => LegacyPersonaDuties.Matches(a, name))).ToList();
                List<string> parts = new List<string>();
                if (added.Count > 0)
                    parts.Add("It was allowed " + String.Join(", ", allowed) + ". By duty it may now also run " + String.Join(", ", added) + ". Name it in the captain priorities of the employees it should serve, or change its allowed duties.");
                if (unknown.Count > 0)
                    parts.Add("It was allowed " + String.Join(", ", unknown) + ", which no persona is called. It is allowed the duty General instead.");
                if (parts.Count > 0) finding = Found(captainName, String.Join(" ", parts));
            }

            return new CaptainDutyPlan { CaptainId = captainId, TenantId = tenantId, Duties = duties, Finding = finding };
        }

        private static UpgradeFinding Found(string captainName, string message)
        {
            return new UpgradeFinding(UpgradeFindingKindEnum.CaptainRestriction, UpgradeFindingSeverityEnum.Warning, captainName, message);
        }

        private static List<string> Parse(string json, out bool readable)
        {
            readable = true;
            try
            {
                List<string?>? names = JsonSerializer.Deserialize<List<string?>>(json);
                readable = names != null;
                return (names ?? new List<string?>()).Where(name => !String.IsNullOrWhiteSpace(name)).Select(name => name!.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch (JsonException)
            {
                readable = false;
                return new List<string>();
            }
        }
    }
}
