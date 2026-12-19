namespace Armada.Core.Services.Untrusted
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Records that a run was given untrusted input (AG-6.11): wrapped blocks in its prompt or instructions, or a tool server
    /// whose output reaches the harness without passing through Armada. Later rules (AG-8.18) read the event.
    /// </summary>
    public static class UntrustedInputRecorder
    {
        /// <summary>
        /// Event type of a run that read untrusted input.
        /// </summary>
        public const string EventType = "mission.untrusted_input";

        /// <summary>
        /// Event type of a conversation that read untrusted input (AG-8.18).
        /// </summary>
        public const string ConversationEventType = "conversation.untrusted_input";

        /// <summary>
        /// Entity type of those events. It holds nothing else, so one read by entity answers whether a conversation has any.
        /// </summary>
        public const string ConversationEntity = "conversation_untrusted_input";

        private const string _Header = "[UntrustedInputRecorder] ";
        private static readonly Regex _Label = new Regex(@"\[UNTRUSTED [^|\]]+\| (?<label>[^:\]]+)", RegexOptions.Compiled);

        /// <summary>
        /// The distinct labels of the blocks in a text, in order.
        /// </summary>
        /// <param name="text">Text, or null.</param>
        /// <returns>Labels.</returns>
        public static List<string> SourcesOf(string? text)
        {
            if (String.IsNullOrEmpty(text)) return new List<string>();
            return _Label.Matches(text).Select(m => m.Groups["label"].Value.Trim()).Where(l => l.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Record once that a conversation was given untrusted input: in the prompt of a turn or in what a tool answered.
        /// Never fails the turn.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="conversationId">Conversation.</param>
        /// <param name="where">Where it was given: <c>prompt</c> or the tool.</param>
        /// <param name="sources">What it is.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public static async Task RecordConversationAsync(DatabaseDriver database, LoggingModule logging, string? tenantId, string conversationId, string where, IReadOnlyCollection<string> sources, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(logging);
            if (sources == null || sources.Count == 0 || String.IsNullOrEmpty(conversationId)) return;
            string tenant = String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
            try
            {
                if ((await database.Events.EnumerateByEntityAsync(tenant, ConversationEntity, conversationId, 1, token).ConfigureAwait(false)).Count > 0) return;
                await database.Events.CreateAsync(new ArmadaEvent(ConversationEventType, "Read untrusted input (" + where + "): " + String.Join(", ", sources.Take(20)))
                {
                    TenantId = tenant,
                    EntityType = ConversationEntity,
                    EntityId = conversationId,
                    Payload = JsonSerializer.Serialize(new UntrustedInputPayload { Where = where, Sources = sources.Take(100).ToList() })
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                logging.Warn(_Header + "could not record untrusted input of conversation " + conversationId + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Record the sources a mission's run was given. Records nothing when there are none, and never fails the launch.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="where">Where they were given: <c>instructions</c>, <c>prompt</c> or <c>tool_servers</c>.</param>
        /// <param name="sources">What they are.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database, logging or mission is null.</exception>
        public static async Task RecordAsync(DatabaseDriver database, LoggingModule logging, Mission mission, string where, IReadOnlyCollection<string> sources, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(logging);
            ArgumentNullException.ThrowIfNull(mission);
            if (sources == null || sources.Count == 0) return;
            try
            {
                ArmadaEvent evt = new ArmadaEvent(EventType, "Read untrusted input (" + where + "): " + String.Join(", ", sources.Take(20)));
                evt.TenantId = mission.TenantId;
                evt.UserId = mission.UserId;
                evt.EntityType = "mission";
                evt.EntityId = mission.Id;
                evt.CaptainId = mission.CaptainId;
                evt.MissionId = mission.Id;
                evt.VesselId = mission.VesselId;
                evt.VoyageId = mission.VoyageId;
                evt.EmployeeId = mission.EmployeeId;
                evt.Payload = JsonSerializer.Serialize(new UntrustedInputPayload { Where = where, Sources = sources.Take(100).ToList() });
                await database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                logging.Warn(_Header + "could not record untrusted input of mission " + mission.Id + ": " + ex.Message);
            }
        }
    }
}
