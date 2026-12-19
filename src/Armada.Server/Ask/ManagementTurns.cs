namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The management turns of an employee (AG-3.5) over the turns of conversations: each employee that is filed for gets one
    /// conversation of its own, its management thread, and the turn queue of that conversation runs one turn at a time and
    /// hands each turn everything that waits. An executive's assignments and requests go to the same thread, apart from the
    /// conversations people have with it. Thread safe.
    /// </summary>
    public sealed class ManagementTurns : IManagementTurns
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly AskTurnCoordinator _Turns;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _Creating = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="turns">Turns of conversations.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ManagementTurns(DatabaseDriver database, AskTurnCoordinator turns)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The title of an employee's management thread.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>Title.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public static string TitleOf(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            string title = employee.Name + ": assignments and requests";
            return title.Length > 200 ? title.Substring(0, 200) : title;
        }

        /// <inheritdoc />
        public async Task<string?> FileAsync(Employee employee, EmployeeInboxItem note, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(note);
            string conversationId = await ThreadOfAsync(employee, note.SenderUserId, token).ConfigureAwait(false);
            return await _Turns.TellAsync(conversationId, note, token).ConfigureAwait(false) ? conversationId : null;
        }

        /// <inheritdoc />
        public Task<bool> TellAsync(string conversationId, EmployeeInboxItem note, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(note);
            return _Turns.TellAsync(conversationId, note, token);
        }

        /// <inheritdoc />
        public async Task StopAsync(string turnId, string reason, CancellationToken token = default)
        {
            Turn? turn = String.IsNullOrEmpty(turnId) ? null : await _Database.Turns.ReadAsync(turnId, token).ConfigureAwait(false);
            if (turn == null || (turn.State != TurnStateEnum.Queued && turn.State != TurnStateEnum.Running)) return;
            await _Turns.StopAsync(turn, reason, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<string> ThreadOfAsync(Employee employee, string? userId, CancellationToken token)
        {
            SemaphoreSlim gate = _Creating.GetOrAdd(employee.Id, _ => new SemaphoreSlim(1, 1));
            await gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                string? existing = await _Database.AgentTasks.ReadThreadAsync(employee.Id, token).ConfigureAwait(false);
                Conversation? thread = existing == null ? null : await _Database.Conversations.ReadByIdAsync(existing, token).ConfigureAwait(false);
                if (thread != null && !thread.Archived) return thread.Id;

                Conversation conversation = new Conversation
                {
                    TenantId = employee.TenantId,
                    UserId = userId ?? employee.OwnerUserId ?? employee.CreatedByUserId,
                    EmployeeId = employee.Id,
                    Title = TitleOf(employee)
                };
                conversation = await _Database.Conversations.CreateAsync(conversation, token).ConfigureAwait(false);
                await _Database.AgentTasks.SetThreadAsync(employee.Id, employee.TenantId, conversation.Id, token).ConfigureAwait(false);
                return conversation.Id;
            }
            finally
            {
                gate.Release();
            }
        }

        #endregion
    }
}
