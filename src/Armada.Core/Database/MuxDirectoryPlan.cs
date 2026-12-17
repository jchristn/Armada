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
    /// The captains that still name a Mux config directory in their runtime options, which 2.0 does not read, and the
    /// runtime login each gets instead (AG-1.5). It groups them as migration 145 did, by tenant, host and directory.
    /// <see cref="MuxDirectoryStep"/> carries it out and the upgrade check shows it. Building it only reads. Read-only after
    /// it is built.
    /// </summary>
    internal sealed class MuxDirectoryPlan
    {
        private const string _Option = "configDirectory";
        private const int _LongestDirectory = 1024;

        /// <summary>
        /// The captains to change.
        /// </summary>
        internal List<MuxDirectoryBinding> Captains { get; } = new List<MuxDirectoryBinding>();

        /// <summary>
        /// What a person should know.
        /// </summary>
        internal List<UpgradeFinding> Findings { get; } = new List<UpgradeFinding>();

        private MuxDirectoryPlan()
        {
        }

        /// <summary>
        /// Build the plan.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan; empty when no captain carries the option.</returns>
        internal static async Task<MuxDirectoryPlan> ReadAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            MuxDirectoryPlan plan = new MuxDirectoryPlan();
            await context.QueryAsync("SELECT c.id, c.tenant_id, c.name, c.runtime, c.usage_capture_harbor_id, c.login_id, c.runtime_options_json, l.id, l.mode, l.harbor_id, l.config_directory, l.name "
                + "FROM captains c LEFT JOIN runtime_logins l ON l.id = c.login_id WHERE LOWER(c.runtime_options_json) LIKE '%" + _Option.ToLowerInvariant() + "%' ORDER BY c.id", reader =>
            {
                Dictionary<string, JsonElement>? options = Parse(reader.GetString(6));
                List<string> keys = options == null ? new List<string>() : options.Keys.Where(k => String.Equals(k, _Option, StringComparison.OrdinalIgnoreCase)).ToList();
                if (keys.Count == 0) return false;
                string? directory = keys.OrderBy(k => k == _Option ? 0 : 1).Select(k => Text(options![k])).FirstOrDefault(d => d != null);
                foreach (string key in keys) options!.Remove(key);

                bool isMux = reader.GetString(3) == AgentRuntimeEnum.Mux.ToString();
                bool hasLogin = !reader.IsDBNull(7);
                bool hostDefault = hasLogin && reader.GetString(8) == RuntimeLoginModeEnum.HostDefault.ToString();
                bool needsLogin = isMux && directory != null && (!hasLogin || hostDefault);
                string captain = reader.GetString(2);
                if (needsLogin && directory!.Length > _LongestDirectory)
                {
                    // Without the option the captain would quietly run on the host's default account. With it, its launch is refused.
                    plan.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.MuxDirectory, UpgradeFindingSeverityEnum.Warning, captain,
                        "Its Mux config directory is longer than " + _LongestDirectory + " characters, so it could not become a runtime login. The captain does not run until you move the directory and bind it to a login."));
                    return false;
                }

                plan.Captains.Add(new MuxDirectoryBinding
                {
                    CaptainId = reader.GetString(0),
                    TenantId = reader.IsDBNull(1) ? null : reader.GetString(1),
                    HarborId = hasLogin ? (reader.IsDBNull(9) ? null : reader.GetString(9)) : (reader.IsDBNull(4) ? null : reader.GetString(4)),
                    Directory = needsLogin ? directory : null,
                    OptionsJson = JsonSerializer.Serialize(options)
                });
                if (needsLogin && hostDefault)
                {
                    plan.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.MuxDirectory, UpgradeFindingSeverityEnum.Info, captain,
                        "It was bound to the host default login " + reader.GetString(11) + " but ran in the Mux directory " + directory + ". It is now bound to a runtime login of that directory."));
                }
                else if (isMux && directory != null && hasLogin && (reader.IsDBNull(10) || reader.GetString(10) != directory))
                {
                    plan.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.MuxDirectory, UpgradeFindingSeverityEnum.Info, captain,
                        "It is bound to the login " + reader.GetString(11) + " and its options named another Mux directory, " + directory + ". The login is kept and the option is gone."));
                }

                return true;
            }, token).ConfigureAwait(false);
            return plan;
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

        private static string? Text(JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.String) return null;
            string? text = JsonSerializer.Deserialize<string>(value);
            return String.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
    }
}
