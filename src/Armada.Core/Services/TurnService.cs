namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The life of stored turns: creating one, ending it, and what a restart does with the ones that were open. Only the
    /// dispatcher starts a turn (<see cref="ITurnDispatcher"/>).
    /// </summary>
    public sealed class TurnService
    {
        #region Public-Members

        /// <summary>
        /// Most interrupted turns one later turn is told about.
        /// </summary>
        public const int MaxToldTurns = 5;

        /// <summary>
        /// Most acts of one interrupted turn that are listed.
        /// </summary>
        public const int MaxToldActs = 25;

        /// <summary>
        /// Where the acts of a turn are read from.
        /// </summary>
        public ITurnActReader Acts { get; set; }

        /// <summary>
        /// Lineages that new turns join, or null for turns without one.
        /// </summary>
        public LineageContext? Lineages { get; set; } = null;

        #endregion

        #region Internal-Members

        /// <summary>
        /// How long <see cref="EndLater"/> waits before its first try.
        /// </summary>
        internal TimeSpan EndRetryDelay { get; set; } = TimeSpan.FromSeconds(5);

        #endregion

        #region Private-Members

        private readonly string _Header = "[TurnService] ";
        private readonly DatabaseDriver _Database;
        private readonly OfficeService _Offices;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="acts">Where the acts of a turn are read from, or null for the conversation's proposals.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public TurnService(DatabaseDriver database, LoggingModule logging, ITurnActReader? acts = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Offices = new OfficeService(database);
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            Acts = acts ?? new ProposalTurnActReader(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store a new turn, queued. A turn without an employee runs as the tenant's built-in executive.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored turn.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task<Turn> CreateAsync(Turn turn, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            turn.State = TurnStateEnum.Queued;
            if (String.IsNullOrEmpty(turn.EmployeeId))
            {
                Employee? executive = await _Offices.ReadBuiltInAsync(turn.TenantId, token).ConfigureAwait(false);
                turn.EmployeeId = executive?.Id;
                turn.RevisionId = executive?.CurrentRevisionId;
            }
            else if (String.IsNullOrEmpty(turn.RevisionId))
            {
                turn.RevisionId = (await _Database.Employees.ReadAsync(turn.EmployeeId, token).ConfigureAwait(false))?.CurrentRevisionId;
            }

            if (Lineages != null) await Lineages.PlaceTurnAsync(turn, token).ConfigureAwait(false);
            Turn created = await _Database.Turns.CreateAsync(turn, token).ConfigureAwait(false);
            if (Lineages != null) await Lineages.CountTurnAsync(created, token).ConfigureAwait(false);
            CrashPoints.Hit(CrashPointNames.TurnQueued);
            return created;
        }

        /// <summary>
        /// End a turn, whether it is queued or running, and revoke its run token. A turn that is already over stays as it is.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="state">Finished, Failed, Cancelled or Interrupted.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this call ended the turn.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the state is not an end.</exception>
        public async Task<bool> EndAsync(string id, TurnStateEnum state, string? reason, CancellationToken token = default)
        {
            if (!TurnStateMachine.IsEnd(state)) throw new ArgumentOutOfRangeException(nameof(state), state, "A turn ends in Finished, Failed, Cancelled or Interrupted.");
            bool ended = false;
            // The dispatcher may admit the turn between the read and the write, at most once.
            for (int attempt = 0; attempt < 3 && !ended; attempt++)
            {
                Turn? current = await _Database.Turns.ReadAsync(id, token).ConfigureAwait(false);
                if (current == null || !TurnStateMachine.IsAllowed(current.State, state)) break;
                ended = await _Database.Turns.TryTransitionAsync(id, current.State, state, reason, token).ConfigureAwait(false);
                if (ended) TurnTelemetry.Ended(current, state, DateTime.UtcNow);
            }

            await _Database.RunTokens.RevokeForTurnAsync(id, "the turn ended", token).ConfigureAwait(false);
            return ended;
        }

        /// <summary>
        /// Keep trying to end a turn whose end could not be stored, such as while the database is away. Until it is stored the
        /// turn counts as running and holds its captain's slot. Returns at once.
        /// </summary>
        /// <param name="id">Turn id.</param>
        /// <param name="state">Finished, Failed, Cancelled or Interrupted.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="stored">Called once the end is stored.</param>
        /// <exception cref="ArgumentNullException">Thrown when id or stored is null.</exception>
        public void EndLater(string id, TurnStateEnum state, string? reason, Action stored)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            ArgumentNullException.ThrowIfNull(stored);
            _ = Task.Run(async () =>
            {
                TimeSpan wait = EndRetryDelay;
                while (true)
                {
                    await Task.Delay(wait).ConfigureAwait(false);
                    try
                    {
                        await EndAsync(id, state, reason).ConfigureAwait(false);
                        stored();
                        return;
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "still could not store the end of turn " + id + ": " + ex.Message);
                        if (wait < TimeSpan.FromMinutes(1)) wait *= 2;
                    }
                }
            });
        }

        /// <summary>
        /// Settle every turn the previous process left open, by <see cref="TurnRecoveryTable"/>. Call once at startup,
        /// before the dispatcher starts. Runs again without harm when a crash cut it short.
        /// </summary>
        /// <param name="explain">
        /// Called for each turn before it is settled, for example to say so in its conversation. It runs again when a crash
        /// came between it and the write, so it must be safe to run twice. A failure is logged and does not keep the turn open. Null does nothing.
        /// </param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The turns that were settled, in the state they were found in.</returns>
        public async Task<List<Turn>> RecoverAsync(Func<Turn, TurnRecoveryRule, Task>? explain = null, CancellationToken token = default)
        {
            List<Turn> settled = new List<Turn>();
            foreach (TurnRecoveryRule rule in TurnRecoveryTable.Rules.Where(r => r.MoveTo.HasValue))
            {
                while (true)
                {
                    List<Turn> found = await _Database.Turns.EnumerateByStateAsync(rule.State, 200, token).ConfigureAwait(false);
                    int moved = 0;
                    foreach (Turn turn in found)
                    {
                        if (explain != null)
                        {
                            try
                            {
                                await explain(turn, rule).ConfigureAwait(false);
                            }
                            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                            {
                                _Logging.Warn(_Header + "could not explain the interruption of turn " + turn.Id + ": " + ex.Message);
                            }
                        }

                        if (!await EndAsync(turn.Id, rule.MoveTo!.Value, "the Admiral restarted", token).ConfigureAwait(false)) continue;
                        moved++;
                        settled.Add(turn);
                    }

                    if (moved == 0) break;
                }
            }

            if (settled.Count > 0) _Logging.Info(_Header + settled.Count + " turn(s) were open when the Admiral stopped and are now Interrupted");
            return settled;
        }

        /// <summary>
        /// What a turn that is about to run is told about the interrupted turns of the same employee in the same
        /// conversation, or null when there are none.
        /// </summary>
        /// <param name="turn">The turn about to run.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The note, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task<InterruptedTurnNote?> DescribeInterruptedAsync(Turn turn, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            List<Turn> interrupted = await _Database.Turns.EnumerateUntoldInterruptedAsync(turn.TenantId, turn.EmployeeId, turn.ConversationId, MaxToldTurns, token).ConfigureAwait(false);
            if (interrupted.Count == 0) return null;

            InterruptedTurnNote note = new InterruptedTurnNote();
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("Armada restarted while you were working, and an earlier turn of yours in this conversation was cut off. It is not run again.");
            foreach (Turn cut in interrupted)
            {
                note.TurnIds.Add(cut.Id);
                List<TurnAct> acts = await Acts.ReadAsync(cut, MaxToldActs, token).ConfigureAwait(false);
                if (acts.Count == 0)
                {
                    builder.AppendLine("Turn " + cut.Id + " had made no changes.");
                    continue;
                }

                builder.AppendLine("Turn " + cut.Id + " had already made these, which still stand:");
                foreach (TurnAct act in acts)
                    builder.AppendLine("- " + act.Name + ": " + OneLine(act.Summary) + " (" + act.Outcome + ")");
            }

            builder.Append("Do not repeat them. Check their current state before you build on them.");
            note.Text = builder.ToString();
            return note;
        }

        /// <summary>
        /// Record that a turn was told about interrupted ones. Call when the telling turn has finished, so that a turn cut
        /// off itself does not count as one that was told.
        /// </summary>
        /// <param name="note">The note the turn was given, or null.</param>
        /// <param name="turnId">The turn that was told.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task MarkToldAsync(InterruptedTurnNote? note, string turnId, CancellationToken token = default)
        {
            if (note == null) return;
            foreach (string id in note.TurnIds) await _Database.Turns.MarkToldAsync(id, turnId, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static string OneLine(string? text)
        {
            string line = (text ?? String.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            return line.Length <= 300 ? line : line.Substring(0, 300) + "...";
        }

        #endregion
    }
}
