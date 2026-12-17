namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.Json.Serialization.Metadata;
    using Armada.Core.Enums;

    /// <summary>
    /// The names 2.0 gave to members and values that also sit inside stored JSON (AG-1.9). Records of 1.x are not rewritten:
    /// event payloads, black box bundles and reports are read with both names and written with the new one. Thread safe.
    /// </summary>
    internal static class StoredNames
    {
        #region Private-Members

        private static readonly IReadOnlyDictionary<string, string> _Members = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Employee"] = "Persona",
            ["EmployeeName"] = "Persona",
            ["Employees"] = "Personas",
            ["EmployeeOutcomes"] = "PersonaOutcomes",
            ["MissingEmployees"] = "MissingPersonas",
            ["TierUpCount"] = "EscalationCount",
            ["TierUps"] = "Escalations",
            ["ReworkTieredUp"] = "ReworkEscalated",
            ["TieredUpFromCaptainId"] = "EscalatedFromCaptainId",
            ["TieredUpFromModel"] = "EscalatedFromModel",
            ["TieredUpFromLoginId"] = "EscalatedFromLoginId"
        };

        private static readonly IReadOnlyDictionary<string, string> _Values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Persona"] = "Employee",
            ["ReviewPersona"] = "ReviewEmployee",
            ["Escalated"] = "TieredUp",
            ["Escalate"] = "TierUp",
            ["RerouteThenEscalate"] = "RerouteThenTierUp"
        };

        private static readonly IReadOnlyDictionary<string, string> _EventTypes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["mission.tiered_up"] = "mission.escalated",
            ["mission.stage_tiered_up_for_time"] = "mission.stage_escalated_for_time"
        };

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Make options read the names and values of 1.x as well. Call it before the options are first used.
        /// </summary>
        /// <param name="options">Options.</param>
        /// <returns>The same options.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        internal static JsonSerializerOptions Accept(JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            AcceptMembers(options);
            options.Converters.Insert(0, new RenamedEnumConverter<BlackBoxConfigSourceEnum>());
            options.Converters.Insert(0, new RenamedEnumConverter<CaptainTargetSourceEnum>());
            options.Converters.Insert(0, new RenamedEnumConverter<StageTimeSourceEnum>());
            options.Converters.Insert(0, new RenamedEnumConverter<StageCheckReasonEnum>());
            options.Converters.Insert(0, new RenamedEnumConverter<StageDispositionEnum>());
            options.Converters.Insert(0, new RenamedEnumConverter<StageOverrunActionEnum>());
            options.Converters.Insert(0, new RenamedEnumConverter<RecoveryActionEnum>());
            options.Converters.Insert(0, new RenamedEnumConverter<WorkRecoveryActionEnum>());
            return options;
        }

        /// <summary>
        /// Make options read the member names of 1.x as well, with enum converters of their own.
        /// </summary>
        /// <param name="options">Options.</param>
        /// <returns>The same options.</returns>
        /// <exception cref="ArgumentNullException">The options are null.</exception>
        internal static JsonSerializerOptions AcceptMembers(JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            options.TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { AddMembers } };
            return options;
        }

        /// <summary>
        /// Parse a stored enum value by its present name or the one 1.x wrote.
        /// </summary>
        /// <typeparam name="T">Enum type.</typeparam>
        /// <param name="text">Stored text, or null.</param>
        /// <param name="value">The value.</param>
        /// <returns>False when the enum has neither name.</returns>
        internal static bool TryParse<T>(string? text, out T value) where T : struct, Enum
        {
            value = default;
            if (String.IsNullOrEmpty(text)) return false;
            if (Enum.TryParse(text, true, out value) && Enum.IsDefined(value)) return true;
            return _Values.TryGetValue(text, out string? present) && Enum.TryParse(present, true, out value) && Enum.IsDefined(value);
        }

        /// <summary>
        /// The name 1.x stored for an event, so a filter on the present name also finds the old rows.
        /// </summary>
        /// <param name="eventType">Event type.</param>
        /// <returns>The old name, or the same name when the event was not renamed.</returns>
        internal static string EventTypeBefore(string eventType)
        {
            return _EventTypes.TryGetValue(eventType, out string? before) ? before : eventType;
        }

        #endregion

        #region Private-Methods

        private static void AddMembers(JsonTypeInfo type)
        {
            if (type.Kind != JsonTypeInfoKind.Object) return;
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JsonPropertyInfo property in type.Properties) names.Add(property.Name);
            foreach (JsonPropertyInfo property in new List<JsonPropertyInfo>(type.Properties))
            {
                if (property.Set == null || !TryFindBefore(property.Name, out string before) || !names.Add(before)) continue;
                JsonPropertyInfo alias = type.CreateJsonPropertyInfo(property.PropertyType, type.Options.PropertyNamingPolicy?.ConvertName(before) ?? before);
                alias.Set = property.Set;
                type.Properties.Add(alias);
            }
        }

        private static bool TryFindBefore(string name, out string before)
        {
            foreach (KeyValuePair<string, string> member in _Members)
            {
                if (!String.Equals(member.Key, name, StringComparison.OrdinalIgnoreCase)) continue;
                before = member.Value;
                return true;
            }

            before = "";
            return false;
        }

        #endregion
    }
}
