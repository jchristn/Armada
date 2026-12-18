namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The auto-approve switches of captains and vessels that were set, and the command policy or rule each becomes
    /// (AG-2.24). <see cref="AutoApproveStep"/> carries it out and the upgrade check shows it. Building it only reads.
    /// Read-only after it is built.
    /// </summary>
    internal sealed class AutoApprovePlan
    {
        private const string _Option = "autoApprove";

        /// <summary>
        /// The captains to change.
        /// </summary>
        internal List<AutoApproveCaptain> Captains { get; } = new List<AutoApproveCaptain>();

        /// <summary>
        /// The vessels that get a rule.
        /// </summary>
        internal List<AutoApproveVessel> Vessels { get; } = new List<AutoApproveVessel>();

        /// <summary>
        /// One line for each switch that was set.
        /// </summary>
        internal List<UpgradeFinding> Findings { get; } = new List<UpgradeFinding>();

        private AutoApprovePlan()
        {
        }

        /// <summary>
        /// Build the plan.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan; empty when no switch was set.</returns>
        /// <exception cref="ArgumentNullException">The context is missing.</exception>
        internal static async Task<AutoApprovePlan> ReadAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            AutoApprovePlan plan = new AutoApprovePlan();
            string policy = await context.ColumnExistsAsync("captains", "cli_permission_policy", token).ConfigureAwait(false) ? "cli_permission_policy" : "NULL";
            await context.QueryAsync("SELECT id, name, runtime_options_json, " + policy + " FROM captains WHERE LOWER(runtime_options_json) LIKE '%" + _Option.ToLowerInvariant() + "%' ORDER BY name, id", reader =>
            {
                plan.AddCaptain(reader.GetString(0), reader.GetString(1), reader.GetString(2), !reader.IsDBNull(3));
                return true;
            }, token).ConfigureAwait(false);

            if (!await context.ColumnExistsAsync("vessels", "auto_approve", token).ConfigureAwait(false)) return plan;
            await context.QueryAsync("SELECT id, tenant_id, name, auto_approve FROM vessels WHERE auto_approve IS NOT NULL ORDER BY name, id", reader =>
            {
                bool allow = BlackBoxSqlDialect.ReadBool(reader.GetValue(3), false);
                plan.Vessels.Add(new AutoApproveVessel { VesselId = reader.GetString(0), TenantId = reader.IsDBNull(1) ? null : reader.GetString(1), Allow = allow });
                plan.Findings.Add(allow
                    ? Finding(UpgradeFindingSeverityEnum.Warning, "vessel " + reader.GetString(2), "Auto-approve was on. A rule that allows every command on this vessel replaces it, so nobody is asked there. "
                        + "It no longer lifts a policy of Refuse. Delete the rule to be asked again.")
                    : Finding(UpgradeFindingSeverityEnum.Info, "vessel " + reader.GetString(2), "Auto-approve was off. A rule that denies every command on this vessel replaces it: a captain that bypassed runs as Refuse there, as before, "
                        + "and one that asked is now denied without asking. Delete the rule to be asked instead."));
                return true;
            }, token).ConfigureAwait(false);
            return plan;
        }

        private void AddCaptain(string id, string name, string json, bool hasPolicy)
        {
            Dictionary<string, JsonElement>? options = Parse(json);
            List<string> keys = options == null ? new List<string>() : options.Keys.Where(k => String.Equals(k, _Option, StringComparison.OrdinalIgnoreCase)).ToList();
            if (keys.Count == 0) return;
            JsonValueKind kind = options![keys.OrderBy(k => k == _Option ? 0 : 1).First()].ValueKind;
            foreach (string key in keys) options.Remove(key);
            CliPermissionPolicyEnum? policy = hasPolicy ? null : kind == JsonValueKind.True ? CliPermissionPolicyEnum.Bypass : kind == JsonValueKind.False ? CliPermissionPolicyEnum.Refuse : null;
            Captains.Add(new AutoApproveCaptain { CaptainId = id, Policy = policy, OptionsJson = options.Count == 0 ? null : JsonSerializer.Serialize(options) });
            if (policy == CliPermissionPolicyEnum.Bypass)
                Findings.Add(Finding(UpgradeFindingSeverityEnum.Warning, "captain " + name, "Auto-approve was on. Its command policy is now Bypass, so its missions run every command unasked."));
            else if (policy == CliPermissionPolicyEnum.Refuse)
                Findings.Add(Finding(UpgradeFindingSeverityEnum.Info, "captain " + name, "Auto-approve was off. Its command policy is now Refuse, which also holds for its turns in a conversation."));
        }

        private static UpgradeFinding Finding(UpgradeFindingSeverityEnum severity, string subject, string text)
        {
            return new UpgradeFinding(UpgradeFindingKindEnum.AutoApprove, severity, subject, text);
        }

        private static Dictionary<string, JsonElement>? Parse(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
