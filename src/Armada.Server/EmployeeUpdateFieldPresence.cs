namespace Armada.Server
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Models;

    /// <summary>
    /// Records which nullable fields an employee update carries. Read the same JSON into this class: a setter runs only
    /// when the property is there, an explicit null included, so a client that leaves a field out keeps it and one that
    /// sends null clears it.
    /// </summary>
    public class EmployeeUpdateFieldPresence
    {
        #region Public-Members

        /// <summary>Manager (presence only).</summary>
        public object? ParentEmployeeId { get => null; set => HasParentEmployeeId = true; }

        /// <summary>Default captain (presence only).</summary>
        public object? DefaultCaptainId { get => null; set => HasDefaultCaptainId = true; }

        /// <summary>Selection strategy (presence only).</summary>
        public object? SelectionStrategy { get => null; set => HasSelectionStrategy = true; }

        /// <summary>First-response timeout (presence only).</summary>
        public object? FirstResponseTimeoutMs { get => null; set => HasFirstResponseTimeoutMs = true; }

        /// <summary>Stage budget (presence only).</summary>
        public object? StageBudgetMinutes { get => null; set => HasStageBudgetMinutes = true; }

        /// <summary>Overrun action (presence only).</summary>
        public object? OverrunAction { get => null; set => HasOverrunAction = true; }

        /// <summary>Turn settings (presence only).</summary>
        public object? TurnSettings { get => null; set => HasTurnSettings = true; }

        /// <summary>Whether ParentEmployeeId was there.</summary>
        [JsonIgnore]
        public bool HasParentEmployeeId { get; private set; } = false;

        /// <summary>Whether DefaultCaptainId was there.</summary>
        [JsonIgnore]
        public bool HasDefaultCaptainId { get; private set; } = false;

        /// <summary>Whether SelectionStrategy was there.</summary>
        [JsonIgnore]
        public bool HasSelectionStrategy { get; private set; } = false;

        /// <summary>Whether FirstResponseTimeoutMs was there.</summary>
        [JsonIgnore]
        public bool HasFirstResponseTimeoutMs { get; private set; } = false;

        /// <summary>Whether StageBudgetMinutes was there.</summary>
        [JsonIgnore]
        public bool HasStageBudgetMinutes { get; private set; } = false;

        /// <summary>Whether OverrunAction was there.</summary>
        [JsonIgnore]
        public bool HasOverrunAction { get; private set; } = false;

        /// <summary>Whether TurnSettings was there.</summary>
        [JsonIgnore]
        public bool HasTurnSettings { get; private set; } = false;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read an update with its Present flags set.
        /// </summary>
        /// <param name="json">JSON object.</param>
        /// <param name="options">Serializer options.</param>
        /// <returns>The update.</returns>
        /// <exception cref="ArgumentNullException">Thrown when options is null.</exception>
        /// <exception cref="ArgumentException">Thrown when there is no object.</exception>
        /// <exception cref="JsonException">Thrown when the JSON is malformed or a value does not fit its field.</exception>
        public static EmployeeUpdateRequest Read(string? json, JsonSerializerOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            EmployeeUpdateRequest? update = String.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<EmployeeUpdateRequest>(json, options);
            if (update == null) throw new ArgumentException("A JSON body with the fields to change is required.");
            EmployeeUpdateFieldPresence presence = JsonSerializer.Deserialize<EmployeeUpdateFieldPresence>(json!, options)!;
            update.ParentEmployeeIdPresent = presence.HasParentEmployeeId;
            update.DefaultCaptainIdPresent = presence.HasDefaultCaptainId;
            update.SelectionStrategyPresent = presence.HasSelectionStrategy;
            update.FirstResponseTimeoutMsPresent = presence.HasFirstResponseTimeoutMs;
            update.StageBudgetMinutesPresent = presence.HasStageBudgetMinutes;
            update.OverrunActionPresent = presence.HasOverrunAction;
            update.TurnSettingsPresent = presence.HasTurnSettings;
            return update;
        }

        #endregion
    }
}
