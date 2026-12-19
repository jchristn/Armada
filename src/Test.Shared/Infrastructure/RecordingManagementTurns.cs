namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Management turns that store what is filed in a conversation of the employee's, as the Admiral does, and start no turn.
    /// </summary>
    public sealed class RecordingManagementTurns : IManagementTurns
    {
        private readonly DatabaseDriver _Database;
        private readonly Dictionary<string, string> _Threads = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Every note that was stored, in order.
        /// </summary>
        public List<EmployeeInboxItem> Filed { get; } = new List<EmployeeInboxItem>();

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public RecordingManagementTurns(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<string?> FileAsync(Employee employee, EmployeeInboxItem note, CancellationToken token = default)
        {
            if (!_Threads.TryGetValue(employee.Id, out string? conversationId))
            {
                Conversation conversation = await _Database.Conversations.CreateAsync(new Conversation { TenantId = employee.TenantId, UserId = note.SenderUserId ?? employee.OwnerUserId ?? "usr_recording_turns", EmployeeId = employee.Id, Title = employee.Name }, token).ConfigureAwait(false);
                conversationId = conversation.Id;
                _Threads[employee.Id] = conversationId;
                await _Database.AgentTasks.SetThreadAsync(employee.Id, employee.TenantId, conversationId, token).ConfigureAwait(false);
            }

            return await TellAsync(conversationId, note, token).ConfigureAwait(false) ? conversationId : null;
        }

        /// <inheritdoc />
        public async Task<bool> TellAsync(string conversationId, EmployeeInboxItem note, CancellationToken token = default)
        {
            Conversation? conversation = await _Database.Conversations.ReadByIdAsync(conversationId, token).ConfigureAwait(false);
            if (conversation == null) return false;
            // Kept as filed when it is one of the inbox's own kinds (AG-5.3), as the Admiral's queue keeps it.
            if (!Armada.Core.Services.EmployeeInboxKinds.IsNoteLike(note.Kind)) note.Kind = Armada.Core.Enums.InboxItemKindEnum.Note;
            note.ConversationId = conversation.Id;
            note.EmployeeId = conversation.EmployeeId;
            if (!await _Database.EmployeeInbox.TryCreateAsync(note, token).ConfigureAwait(false)) return false;
            Filed.Add(note);
            return true;
        }

        /// <summary>
        /// The turns it was asked to stop.
        /// </summary>
        public List<string> Stopped { get; } = new List<string>();

        /// <inheritdoc />
        public Task StopAsync(string turnId, string reason, CancellationToken token = default)
        {
            Stopped.Add(turnId);
            return Task.CompletedTask;
        }
    }
}
