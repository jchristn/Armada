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
    using Armada.Core.Services.Localization;

    /// <summary>
    /// The persona overrides of one project profile, keyed by employee and duty for 2.0 (AG-1.5). Each override keeps every
    /// member it had, the persona name included, and gains <c>EmployeeId</c>, <c>EmployeeName</c> and <c>Duty</c>.
    /// Read-only after it is built.
    /// </summary>
    internal sealed class ProfileOverridePlan
    {
        private const string _Table = "project_profiles";
        private static readonly string[] _Columns = new[] { "persona_overrides_json", "employee_overrides_json" };

        /// <summary>
        /// Id of the profile.
        /// </summary>
        internal string ProfileId { get; private init; } = "";

        /// <summary>
        /// Column the value is stored in.
        /// </summary>
        internal string Column { get; private init; } = "";

        /// <summary>
        /// New value, or null when nothing changes.
        /// </summary>
        internal string? Json { get; private set; } = null;

        /// <summary>
        /// How many overrides gained a key.
        /// </summary>
        internal int Keyed { get; private set; } = 0;

        /// <summary>
        /// What a person should know.
        /// </summary>
        internal List<UpgradeFinding> Findings { get; } = new List<UpgradeFinding>();

        /// <summary>
        /// Plan every profile that has overrides.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="personas">The personas.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One plan for each profile with overrides.</returns>
        internal static async Task<List<ProfileOverridePlan>> ReadAsync(SchemaStepContext context, LegacyPersonaIndex personas, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(personas);
            List<ProfileOverridePlan> plans = new List<ProfileOverridePlan>();
            foreach (string column in _Columns)
            {
                if (!await context.ColumnExistsAsync(_Table, column, token).ConfigureAwait(false)) continue;
                plans.AddRange(await context.QueryAsync("SELECT id, tenant_id, name, " + column + " FROM " + _Table + " WHERE " + column + " IS NOT NULL AND " + column + " NOT IN ('', '[]', 'null') ORDER BY id", reader =>
                {
                    ProfileOverridePlan plan = new ProfileOverridePlan { ProfileId = reader.GetString(0), Column = column };
                    plan.Key(reader.IsDBNull(1) ? null : reader.GetString(1), reader.GetString(2), reader.GetString(3), personas);
                    return plan;
                }, token).ConfigureAwait(false));
            }

            return plans;
        }

        /// <summary>
        /// Write the new value.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task ApplyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            if (Json == null) return;
            await context.ExecuteAsync("UPDATE " + _Table + " SET " + Column + " = @json WHERE id = @id", command =>
            {
                SchemaStepContext.Add(command, "@json", Json);
                SchemaStepContext.Add(command, "@id", ProfileId);
            }, token).ConfigureAwait(false);
        }

        private void Key(string? tenantId, string profileName, string json, LegacyPersonaIndex personas)
        {
            List<Dictionary<string, JsonElement>>? overrides;
            try
            {
                overrides = JsonSerializer.Deserialize<List<Dictionary<string, JsonElement>>>(json);
            }
            catch (JsonException)
            {
                overrides = null;
            }

            if (overrides == null)
            {
                Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.ProjectProfile, UpgradeFindingSeverityEnum.Warning, profileName, new ServerMessage(UpgradeMessages.OverridesUnreadable)));
                return;
            }

            List<string> unresolved = new List<string>();
            foreach (Dictionary<string, JsonElement> entry in overrides.Where(e => e != null))
            {
                string? key = entry.Keys.FirstOrDefault(k => String.Equals(k, "PersonaName", StringComparison.OrdinalIgnoreCase));
                if (key == null || entry.ContainsKey("EmployeeId") || entry[key].ValueKind != JsonValueKind.String) continue;
                string name = JsonSerializer.Deserialize<string>(entry[key]) ?? "";
                LegacyPersona? persona = personas.Resolve(tenantId, name, out bool ambiguous);
                entry["EmployeeId"] = JsonSerializer.SerializeToElement(persona?.Employee.Id);
                entry["EmployeeName"] = JsonSerializer.SerializeToElement(persona?.Employee.Name ?? name);
                entry["Duty"] = JsonSerializer.SerializeToElement(persona != null ? persona.Employee.Duties[0] : LegacyPersonaDuties.DutyFor(name));
                if (persona == null) unresolved.Add(name + (ambiguous ? " (more than one persona fits)" : ""));
                Keyed++;
            }

            if (Keyed > 0) Json = JsonSerializer.Serialize(overrides);
            if (unresolved.Count > 0)
            {
                Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.ProjectProfile, UpgradeFindingSeverityEnum.Warning, profileName,
                    new ServerMessage(UpgradeMessages.OverridesUnresolved, "names", String.Join(", ", unresolved)), unresolved.Count));
            }
        }
    }
}
