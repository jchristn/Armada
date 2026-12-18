namespace Armada.Core.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Moves the settings keys and values that 2.0 renamed: persona became employee, escalation to a more capable captain
    /// became tier-up, and Ask Armada became executives and conversations. A key that is already there under its new name wins. Stateless and thread safe.
    /// </summary>
    public static class SettingsNameMove
    {
        #region Private-Members

        private static readonly IReadOnlyDictionary<string, string> _Keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["maxEscalations"] = "maxTierUps",
            ["escalateOnOpenEndpointBreaker"] = "tierUpOnOpenEndpointBreaker",
            ["ask"] = "executives"
        };

        private static readonly IReadOnlyDictionary<string, string> _RetentionKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["askThreadArchiveAfterDays"] = "conversationArchiveAfterDays",
            ["askThreadDeleteAfterDays"] = "conversationDeleteAfterDays"
        };

        private static readonly IReadOnlyDictionary<string, string> _PushCategories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["MissionEscalated"] = "MissionTieredUp",
            ["AskProposal"] = "Proposal"
        };

        private static readonly IReadOnlyDictionary<string, string> _ThresholdKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["persona"] = "employee",
            ["escalationsInARow"] = "tierUpsInARow"
        };

        private static readonly IReadOnlyDictionary<string, string> _PermissionKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["askDefaultPolicy"] = "turnDefaultPolicy",
            ["promptTimeoutSeconds"] = "promptParkSeconds"
        };

        private const string _CaptainAutoApprove = "captainAutoApprove";

        // A proposal waits until a person answers it (AG-2.21).
        private const string _ProposalExpiry = "proposalExpiryMinutes";

        private static readonly string[] _OldWords = new[] { "escalat", "persona", "askDefaultPolicy", "promptTimeoutSeconds", "timeoutDecision", _CaptainAutoApprove, _ProposalExpiry, "\"ask" };
        private static readonly JsonSerializerOptions _Indented = new JsonSerializerOptions { WriteIndented = true };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Rename what is old in a settings text.
        /// </summary>
        /// <param name="json">Settings JSON.</param>
        /// <param name="moved">The text with the new names, or the same text when nothing is old.</param>
        /// <returns>True when something was renamed.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        public static bool TryMove(string json, out string moved)
        {
            ArgumentNullException.ThrowIfNull(json);
            moved = json;
            if (!_OldWords.Any(word => json.Contains(word, StringComparison.OrdinalIgnoreCase))) return false;
            if (JsonNode.Parse(json, null, default) is not JsonObject root) return false;
            bool changed = Rename(root, _Keys);
            changed |= Replace(root, "stageOverrunAction", "RerouteThenEscalate", "RerouteThenTierUp");
            if (Find(root, "retention") is JsonObject retention) changed |= Rename(retention, _RetentionKeys);
            if (Find(root, "push") is JsonObject push && Find(push, "categories") is JsonArray categories)
            {
                for (int i = 0; i < categories.Count; i++)
                {
                    if (categories[i] is not JsonValue value || !value.TryGetValue(out string? before) || before == null || !_PushCategories.TryGetValue(before, out string? after)) continue;
                    categories[i] = after;
                    changed = true;
                }
            }

            if (Find(root, "modelAlerts") is JsonObject alerts && Find(alerts, "thresholds") is JsonObject thresholds)
            {
                if (Find(thresholds, "defaults") is JsonObject defaults) changed |= Rename(defaults, _ThresholdKeys);
                if (Find(thresholds, "overrides") is JsonArray overrides)
                {
                    foreach (JsonObject item in overrides.OfType<JsonObject>()) changed |= Rename(item, _ThresholdKeys);
                }
            }

            changed |= MovePermissions(root);
            if (changed) moved = root.ToJsonString(_Indented);
            return changed;
        }

        /// <summary>
        /// Rename what is old in a settings file, and keep the old file beside it under
        /// <see cref="ClearTextCopies.SettingsCopyMarker"/>. A file that cannot be written is left alone and only the text
        /// returned has the new names.
        /// </summary>
        /// <param name="path">Settings file.</param>
        /// <param name="json">Its text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The text with the new names.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        public static async Task<string> MoveFileAsync(string path, string json, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(path)) throw new ArgumentNullException(nameof(path));
            if (!TryMove(json, out string moved)) return json;
            string temporary = path + ".moving-" + Guid.NewGuid().ToString("N");
            try
            {
                File.Copy(path, path + ClearTextCopies.SettingsCopyMarker + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture), true);

                // A copy of the old file first, so the new one keeps its permissions.
                File.Copy(path, temporary, true);
                await File.WriteAllTextAsync(temporary, moved, token).ConfigureAwait(false);
                File.Move(temporary, path, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Console.Error.WriteLine("[Settings] " + path + " has names of 1.x and could not be rewritten: " + ex.Message);
                try { File.Delete(temporary); }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException) { }
            }

            return moved;
        }

        #endregion

        #region Private-Methods

        private static bool MovePermissions(JsonObject root)
        {
            bool changed = false;
            if (Find(root, "permissions") is JsonObject permissions)
            {
                changed |= Rename(permissions, _PermissionKeys);
                string? decision = permissions.Select(p => p.Key).FirstOrDefault(k => String.Equals(k, "timeoutDecision", StringComparison.OrdinalIgnoreCase));
                if (decision != null) changed |= permissions.Remove(decision);
            }

            // On, it let a captain without a policy of its own run every command of a turn unasked, and honored a captain's
            // Bypass: that is what Bypass as the default of a turn does. Off, it did nothing.
            // The group has its new name here: the keys of the root are renamed first.
            if (Find(root, "executives") is not JsonObject executives) return changed;
            string? expiry = executives.Select(p => p.Key).FirstOrDefault(k => String.Equals(k, _ProposalExpiry, StringComparison.OrdinalIgnoreCase));
            if (expiry != null) changed |= executives.Remove(expiry);
            string? key = executives.Select(p => p.Key).FirstOrDefault(k => String.Equals(k, _CaptainAutoApprove, StringComparison.OrdinalIgnoreCase));
            if (key == null) return changed;
            bool enabled = executives[key] is JsonValue on && on.TryGetValue(out bool value) && value;
            executives.Remove(key);
            if (!enabled) return true;
            if (Find(root, "permissions") is not JsonObject target)
            {
                target = new JsonObject();
                root["permissions"] = target;
            }

            string policy = target.Select(p => p.Key).FirstOrDefault(k => String.Equals(k, "turnDefaultPolicy", StringComparison.OrdinalIgnoreCase)) ?? "turnDefaultPolicy";
            target[policy] = "Bypass";
            return true;
        }

        private static bool Rename(JsonObject target, IReadOnlyDictionary<string, string> names)
        {
            bool changed = false;
            foreach (KeyValuePair<string, string> name in names)
            {
                string? before = target.Select(p => p.Key).FirstOrDefault(k => String.Equals(k, name.Key, StringComparison.OrdinalIgnoreCase));
                if (before == null) continue;
                JsonNode? value = target[before]?.DeepClone();
                target.Remove(before);
                if (!target.Any(p => String.Equals(p.Key, name.Value, StringComparison.OrdinalIgnoreCase))) target[name.Value] = value;
                changed = true;
            }

            return changed;
        }

        private static bool Replace(JsonObject target, string key, string before, string after)
        {
            string? found = target.Select(p => p.Key).FirstOrDefault(k => String.Equals(k, key, StringComparison.OrdinalIgnoreCase));
            if (found == null || !Is(target[found], before)) return false;
            target[found] = after;
            return true;
        }

        private static JsonNode? Find(JsonObject target, string key)
        {
            return target.FirstOrDefault(p => String.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
        }

        private static bool Is(JsonNode? node, string text)
        {
            return node is JsonValue value && value.TryGetValue(out string? found) && String.Equals(found, text, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
