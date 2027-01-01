namespace Armada.Core.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Makes a settings file readable whose captains for conversations (<see cref="ExecutiveSettings.CaptainPriorities"/>) hold
    /// a value this version does not know, so a typing error does not stop the Admiral. What cannot be read becomes an
    /// entry that matches nobody: the limit the administrator meant stays, and no other captain is used instead.
    /// </summary>
    public static class ExecutiveCaptainSettingsRepair
    {
        #region Public-Methods

        /// <summary>
        /// Replace the entries that cannot be read.
        /// </summary>
        /// <param name="json">Settings JSON.</param>
        /// <param name="options">The options the settings are read with.</param>
        /// <param name="repaired">The text that can be read, or the same text when nothing was replaced.</param>
        /// <param name="problems">What was replaced, one sentence each.</param>
        /// <returns>True when something was replaced.</returns>
        /// <exception cref="ArgumentNullException">Thrown when json or options is null.</exception>
        /// <exception cref="JsonException">The text is not valid JSON.</exception>
        public static bool TryRepair(string json, JsonSerializerOptions options, out string repaired, out List<string> problems)
        {
            ArgumentNullException.ThrowIfNull(json);
            ArgumentNullException.ThrowIfNull(options);
            repaired = json;
            problems = new List<string>();
            JsonNode? root = JsonNode.Parse(json, new JsonNodeOptions { PropertyNameCaseInsensitive = true });
            if (root is not JsonObject settings || settings["executives"] is not JsonObject executives) return false;

            JsonNode? exhaustion = executives["priorityExhaustion"];
            if (executives.ContainsKey("priorityExhaustion") && !CanRead<EmployeePriorityExhaustionEnum>(exhaustion, options))
            {
                problems.Add("executives.priorityExhaustion is not valid and is read as Wait: " + Shown(exhaustion));
                executives["priorityExhaustion"] = nameof(EmployeePriorityExhaustionEnum.Wait);
            }

            JsonNode? list = executives["captainPriorities"];
            if (list is JsonArray entries)
            {
                for (int index = 0; index < entries.Count; index++)
                {
                    if (CanRead<EmployeeCaptainPriority>(entries[index], options)) continue;
                    problems.Add("executives.captainPriorities[" + index + "] is not valid and matches no captain: " + Shown(entries[index]));
                    entries[index] = new JsonObject();
                }
            }
            else if (list != null)
            {
                problems.Add("executives.captainPriorities is not a list and matches no captain: " + Shown(list));
                executives["captainPriorities"] = new JsonArray(new JsonObject());
            }

            if (problems.Count == 0) return false;
            repaired = settings.ToJsonString();
            return true;
        }

        #endregion

        #region Private-Methods

        private static bool CanRead<T>(JsonNode? node, JsonSerializerOptions options)
        {
            try
            {
                JsonSerializer.Deserialize<T>(node, options);
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static string Shown(JsonNode? node)
        {
            string text = node?.ToJsonString() ?? "null";
            return text.Length <= 200 ? text : text.Substring(0, 200) + "...";
        }

        #endregion
    }
}
