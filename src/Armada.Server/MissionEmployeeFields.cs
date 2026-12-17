namespace Armada.Server
{
    using System;
    using System.Text.Json;
    using Armada.Core.Models;

    /// <summary>
    /// The employee a mission body names. A mission record has EmployeeId and EmployeeName; requests elsewhere, MCP tools
    /// and the notice for the removed persona say employee, which a mission body takes too.
    /// </summary>
    internal sealed class MissionEmployeeFields
    {
        /// <summary>
        /// Employee id or name, null when the body has none. Empty names no one.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Read the fields of a mission body.
        /// </summary>
        /// <param name="json">Request body.</param>
        /// <param name="options">Serializer options used for the mission.</param>
        /// <returns>The fields.</returns>
        internal static MissionEmployeeFields FromJson(string json, JsonSerializerOptions options)
        {
            return JsonSerializer.Deserialize<MissionEmployeeFields>(json, options) ?? new MissionEmployeeFields();
        }

        /// <summary>
        /// The employee a new mission is for, or null when the body names no one.
        /// </summary>
        /// <param name="incoming">Mission of the body.</param>
        /// <returns>Employee id or name, or null.</returns>
        internal string? ForCreate(Mission incoming)
        {
            return Employee ?? incoming.EmployeeId ?? incoming.EmployeeName;
        }

        /// <summary>
        /// The employee an update asks for, or null to leave the employee and the duty alone. A body that sends back what is
        /// stored asks for nothing, so a mission of an employee retired since can still be edited.
        /// </summary>
        /// <param name="existing">Stored mission.</param>
        /// <param name="incoming">Mission of the body.</param>
        /// <param name="changed">Whether the body asks for another employee or duty.</param>
        /// <returns>Employee id or name, or null.</returns>
        internal string? ForUpdate(Mission existing, Mission incoming, out bool changed)
        {
            bool id = !String.IsNullOrWhiteSpace(incoming.EmployeeId) && !String.Equals(incoming.EmployeeId, existing.EmployeeId, StringComparison.Ordinal);
            bool name = !String.IsNullOrWhiteSpace(incoming.EmployeeName) && !String.Equals(incoming.EmployeeName, existing.EmployeeName, StringComparison.Ordinal);
            changed = Employee != null || id || name || (incoming.Duty.HasValue && incoming.Duty != existing.Duty);
            if (!changed) return null;
            string? recorded = name && !id ? incoming.EmployeeName : incoming.EmployeeId ?? incoming.EmployeeName;
            return Employee ?? (String.IsNullOrWhiteSpace(recorded) ? null : recorded);
        }
    }
}
