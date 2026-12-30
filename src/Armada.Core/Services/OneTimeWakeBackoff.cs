namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// When the one-time wakes that an employee sets for itself in a conversation come later than it asks
    /// (<see cref="WakeBackoff.OnceDelay"/>), and which of them a person there asked for. Everything is read from what is stored,
    /// so a restart changes nothing, and only a reported outcome counts. Thread safe.
    /// </summary>
    internal sealed class OneTimeWakeBackoff
    {
        #region Private-Members

        private const int _MaxOpen = 1000;
        private const string _Moved = "Moved to ";
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        internal OneTimeWakeBackoff(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The message of the person a wake is set for when its employee does not say whose idea it is, or null when it is the
        /// employee's own. In doubt a person waits for the answer: every wake that the first turn after a message of a person sets.
        /// </summary>
        /// <param name="caller">The run that asks, in a conversation.</param>
        /// <param name="wake">The wake that is asked for.</param>
        /// <param name="ownThread">Whether the conversation is the employee's own thread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The message, or null.</returns>
        internal async Task<ConversationMessage?> UnansweredAsync(AuthContext caller, Wake wake, bool ownThread, CancellationToken token)
        {
            ConversationMessage? said = await _Database.ConversationMessages.ReadLastHumanAsync(wake.TenantId, caller.ConversationId!, token).ConfigureAwait(false);
            if (said == null) return null;
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false);
            DateTime before = turn == null ? wake.AskedUtc!.Value : turn.StartedUtc ?? turn.CreatedUtc;
            // A turn that already ran when the person wrote has not read the message, so the wakes it set do not answer it.
            Turn? reader = await ReaderAsync(said, token).ConfigureAwait(false);
            if (reader != null && String.Equals(reader.Id, caller.TurnId, StringComparison.Ordinal)) return said;
            DateTime from = reader?.StartedUtc ?? said.CreatedUtc;
            return await _Database.Wakes.WasAskedBetweenAsync(wake.EmployeeId, caller.ConversationId!, ownThread, from, before, token).ConfigureAwait(false) ? null : said;
        }

        /// <summary>
        /// Set the time of a wake that an employee asks for itself. While an earlier one still runs without an outcome the time
        /// stays, and the summary says where it goes should that one end Quiet (<see cref="AfterQuietAsync"/>).
        /// </summary>
        /// <param name="wake">The wake, not stored yet.</param>
        /// <param name="conversationId">The conversation it is asked for in.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task DelayAsync(Wake wake, string conversationId, CancellationToken token)
        {
            bool ownThread = wake.ConversationId == null;
            Wake? running = (await _Database.Wakes.EnumerateConversationOpenAsync(wake.EmployeeId, conversationId, ownThread, _MaxOpen, token).ConfigureAwait(false)).FirstOrDefault(w => w.State == WakeStateEnum.Running);
            List<Wake> quiet = await QuietInARowAsync(wake, conversationId, ownThread, token).ConfigureAwait(false);
            if (running != null && OneTimeWakeService.IsOwn(running)) quiet.Insert(0, running);
            DateTime asked = wake.DueUtc;
            DateTime due = Due(wake, quiet);
            if (due <= asked) return;
            if (running != null)
            {
                wake.Summary = "Due " + Stamp(asked) + ". Wake " + running.Id + " has not reported yet: if you end it Quiet, this one moves to " + Stamp(due) + ", because your last wakes in this conversation found nothing new.";
                return;
            }

            Move(wake, due);
        }

        /// <summary>
        /// After a one-time wake ended Quiet, move the ones its turn had asked for before it reported.
        /// </summary>
        /// <param name="ended">The wake that ended.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes that were moved.</returns>
        internal async Task<List<Wake>> AfterQuietAsync(Wake ended, DateTime now, CancellationToken token)
        {
            List<Wake> moved = new List<Wake>();
            if (ended.Source != WakeSourceEnum.Once || ended.Outcome != WakeOutcomeEnum.Quiet) return moved;
            string? thread = await _Database.AgentTasks.ReadThreadAsync(ended.EmployeeId, token).ConfigureAwait(false);
            string? conversationId = ended.ConversationId ?? thread;
            if (conversationId == null) return moved;
            bool ownThread = String.Equals(conversationId, thread, StringComparison.Ordinal);
            List<Wake> open = await _Database.Wakes.EnumerateConversationOpenAsync(ended.EmployeeId, conversationId, ownThread, _MaxOpen, token).ConfigureAwait(false);
            // Another one that this turn reads has yet to report. Its outcome decides.
            if (open.Any(w => w.State == WakeStateEnum.Running)) return moved;
            foreach (Wake wake in open.Where(w => OneTimeWakeService.IsOwn(w) && w.AskedUtc >= ended.StartedUtc && !(w.Summary ?? "").StartsWith(_Moved, StringComparison.Ordinal)))
            {
                DateTime asked = wake.DueUtc;
                DateTime due = Due(wake, await QuietInARowAsync(wake, conversationId, ownThread, token).ConfigureAwait(false));
                if (due <= asked) continue;
                Move(wake, due);
                wake.LastUpdateUtc = now;
                if (await _Database.Wakes.TryMoveWaitingAsync(wake, asked, token).ConfigureAwait(false)) moved.Add(wake);
            }

            return moved;
        }

        #endregion

        #region Private-Methods

        // The turn that read a message: the one it was delivered to last, or, when that is no longer known, the first to start after it.
        private async Task<Turn?> ReaderAsync(ConversationMessage said, CancellationToken token)
        {
            EmployeeInboxItem? item = await _Database.EmployeeInbox.ReadByMessageAsync(said.ConversationId, said.Id, token).ConfigureAwait(false);
            Turn? reader = String.IsNullOrEmpty(item?.TurnId) ? null : await _Database.Turns.ReadAsync(item.TurnId, token).ConfigureAwait(false);
            return reader?.StartedUtc != null ? reader : await _Database.Turns.ReadFirstStartedSinceAsync(said.TenantId, said.ConversationId, said.CreatedUtc, token).ConfigureAwait(false);
        }

        // The latest Quiet wakes since anything else happened, newest first: as many as decide, not all there are.
        private async Task<List<Wake>> QuietInARowAsync(Wake wake, string conversationId, bool ownThread, CancellationToken token)
        {
            List<Wake> quiet = (await _Database.Wakes.EnumerateConversationOutcomesAsync(wake.EmployeeId, conversationId, ownThread, WakeBackoff.OnceQuietBeforeDelay, token).ConfigureAwait(false))
                .TakeWhile(w => w.Outcome == WakeOutcomeEnum.Quiet).ToList();
            if (quiet.Count == 0) return quiet;
            DateTime? heard = await LastHeardAsync(wake.TenantId, conversationId, token).ConfigureAwait(false);
            return quiet.TakeWhile(w => !(heard >= w.EndedUtc)).ToList();
        }

        // When a person last wrote in the conversation, which is also how questions are answered, or a proposal of it was answered.
        private async Task<DateTime?> LastHeardAsync(string tenantId, string conversationId, CancellationToken token)
        {
            DateTime? wrote = (await _Database.ConversationMessages.ReadLastHumanAsync(tenantId, conversationId, token).ConfigureAwait(false))?.CreatedUtc;
            DateTime? decided = (await _Database.Proposals.EnumerateByConversationAsync(tenantId, conversationId, null, token).ConfigureAwait(false))
                .Where(p => p.DecidedByUserId != null || p.DecidedByEmployeeId != null).Max(p => p.DecidedUtc);
            return wrote == null || decided > wrote ? decided : wrote;
        }

        private static DateTime Due(Wake wake, List<Wake> quiet)
        {
            if (quiet.Count == 0) return wake.DueUtc;
            DateTime from = wake.AskedUtc ?? wake.CreatedUtc;
            double asked = (wake.DueUtc - from).TotalMinutes;
            double delay = WakeBackoff.OnceDelay(asked, quiet.Count, (quiet[0].DueUtc - (quiet[0].AskedUtc ?? quiet[0].CreatedUtc)).TotalMinutes);
            return delay <= asked ? wake.DueUtc : from.AddMinutes(delay);
        }

        private static void Move(Wake wake, DateTime due)
        {
            DateTime asked = wake.DueUtc;
            wake.DueUtc = due;
            wake.Summary = _Moved + Stamp(due) + ". You asked for " + Stamp(asked) + ", but your last wakes in this conversation found nothing new, so the next ones come later. Tell people only the new time.";
        }

        private static string Stamp(DateTime utc)
        {
            return utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
        }

        #endregion
    }
}
