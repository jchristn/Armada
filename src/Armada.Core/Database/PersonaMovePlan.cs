namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Everything the upgrade to 2.0 does with the personas of a 1.x database (AG-1.5), decided before anything is written.
    /// <see cref="PersonaMoveStep"/> carries it out and the upgrade check (AG-1.7) shows it, so both say the same. Building
    /// it only reads, and works on the schema of 1.7.0 and later. Read-only after it is built.
    /// </summary>
    internal sealed class PersonaMovePlan
    {
        /// <summary>
        /// The personas and their employees.
        /// </summary>
        internal LegacyPersonaIndex Personas { get; private init; } = null!;

        /// <summary>
        /// The names in use per table, on rows without an employee id.
        /// </summary>
        internal Dictionary<LegacyPersonaReference, List<LegacyNameUse>> Uses { get; } = new Dictionary<LegacyPersonaReference, List<LegacyNameUse>>();

        /// <summary>
        /// Captains with allowed personas.
        /// </summary>
        internal List<CaptainDutyPlan> Captains { get; private init; } = new List<CaptainDutyPlan>();

        /// <summary>
        /// Project profiles with persona overrides.
        /// </summary>
        internal List<ProfileOverridePlan> Profiles { get; private init; } = new List<ProfileOverridePlan>();

        /// <summary>
        /// What cannot be kept exactly.
        /// </summary>
        internal List<UpgradeFinding> Findings { get; } = new List<UpgradeFinding>();

        private PersonaMovePlan()
        {
        }

        /// <summary>
        /// Build the plan.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan, or null when the persona table is gone.</returns>
        internal static async Task<PersonaMovePlan?> ReadAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.TableExistsAsync("personas", token).ConfigureAwait(false)) return null;
            LegacyPersonaIndex personas = await LegacyPersonaIndex.ReadAsync(context, token).ConfigureAwait(false);
            PersonaMovePlan plan = new PersonaMovePlan
            {
                Personas = personas,
                Captains = await CaptainDutyPlan.ReadAsync(context, personas, token).ConfigureAwait(false),
                Profiles = await ProfileOverridePlan.ReadAsync(context, personas, token).ConfigureAwait(false)
            };
            foreach (LegacyPersonaReference reference in LegacyPersonaReference.All)
                plan.Uses[reference] = await reference.ReadUsesAsync(context, token).ConfigureAwait(false);

            plan.FindPersonas();
            plan.FindNames();
            plan.Findings.AddRange(plan.Captains.Where(c => c.Finding != null).Select(c => c.Finding!));
            plan.Findings.AddRange(await ReadPreferencesAsync(context, token).ConfigureAwait(false));
            plan.Findings.AddRange(plan.Profiles.SelectMany(p => p.Findings));
            return plan;
        }

        private void FindPersonas()
        {
            foreach (LegacyPersona persona in Personas.Personas.Where(p => p.TenantId == null && !p.Stored))
            {
                Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.PersonaTenantAssigned, UpgradeFindingSeverityEnum.Info, persona.PersonaId,
                    "Persona " + persona.Name + " had no tenant. Its employee belongs to the default tenant."));
                if (persona.Employee.Name != persona.Name)
                    Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.PersonaRenamed, UpgradeFindingSeverityEnum.Warning, persona.PersonaId,
                        "The default tenant has a persona called " + persona.Name + " of its own, so this one became the employee " + persona.Employee.Name + ". Retire it if it is not used."));
            }
        }

        private void FindNames()
        {
            foreach (KeyValuePair<LegacyPersonaReference, List<LegacyNameUse>> table in Uses)
            {
                foreach (LegacyNameUse use in table.Value)
                {
                    if (Personas.Resolve(use.TenantId, use.Name, out bool ambiguous) != null) continue;
                    string subject = table.Key.Table + ": " + use.Name + " (tenant " + (use.TenantId ?? "none") + ")";
                    string rows = use.Rows.ToString(CultureInfo.InvariantCulture) + (use.Rows == 1 ? " row names " : " rows name ") + use.Name;
                    Findings.Add(ambiguous
                        ? new UpgradeFinding(UpgradeFindingKindEnum.NameAmbiguous, UpgradeFindingSeverityEnum.Warning, subject, rows + ", and more than one persona answers to it. They keep the name and have no employee.", use.Rows)
                        : new UpgradeFinding(UpgradeFindingKindEnum.NameNotResolved, UpgradeFindingSeverityEnum.Warning, subject, rows + ", which no persona of the tenant is called. They keep the name and have no employee.", use.Rows));
                }
            }
        }

        private static async Task<List<UpgradeFinding>> ReadPreferencesAsync(SchemaStepContext context, CancellationToken token)
        {
            if (!await context.ColumnExistsAsync("captains", "preferred_persona", token).ConfigureAwait(false)) return new List<UpgradeFinding>();
            // One finding for each employee: what a person does about it is done once, in the employee's captain priorities.
            List<KeyValuePair<string, string>> rows = await context.QueryAsync("SELECT name, preferred_persona FROM captains WHERE preferred_persona IS NOT NULL AND preferred_persona <> '' ORDER BY name, id", reader =>
                new KeyValuePair<string, string>(reader.GetString(1), reader.GetString(0)), token).ConfigureAwait(false);
            return rows.GroupBy(row => row.Key, row => row.Value, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group =>
                new UpgradeFinding(UpgradeFindingKindEnum.CaptainPreference, UpgradeFindingSeverityEnum.Warning, "captains of " + group.Key,
                    "These captains preferred the work of " + group.Key + ": " + String.Join(", ", group) + ". 2.0 does not carry that over: the employee names the captains it prefers. To keep it, add them to the captain priorities of " + group.Key + ".", group.Count())).ToList();
        }
    }
}
