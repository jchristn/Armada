namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Stops an executive's turn that waits for a person to answer a permission prompt, which frees its captain, and wakes the
    /// executive with the answer.
    /// </summary>
    public sealed class TurnCliPermissionParking : ICliPermissionParking
    {
        #region Private-Members

        // An older answer whose wake was missed is stale: the conversation has moved on.
        private static readonly TimeSpan _ReconcileWindow = TimeSpan.FromDays(1);

        private readonly DatabaseDriver _Database;
        private readonly AskTurnCoordinator _Turns;
        private readonly ExecutiveWaker _Waker;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="turns">Turns of conversations.</param>
        /// <param name="waker">Wakes executives.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public TurnCliPermissionParking(DatabaseDriver database, AskTurnCoordinator turns, ExecutiveWaker waker)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
            _Waker = waker ?? throw new ArgumentNullException(nameof(waker));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<bool> ParkAsync(CliPermissionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return Task.FromResult(!String.IsNullOrEmpty(request.ConversationId) && _Turns.Park(request.ConversationId, request.ToolName));
        }

        /// <inheritdoc />
        public async Task<bool> ResumeAsync(CliPermissionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return IsAnswered(request) && await _Waker.WakeAsync(request.ConversationId!, Note(request), CliPermissionService.AnswerNoteKey + request.Id, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> ReconcileAsync(CancellationToken token = default)
        {
            int woken = 0;
            DateTime since = DateTime.UtcNow - _ReconcileWindow;
            foreach (CliPermissionRequestStatusEnum status in new[] { CliPermissionRequestStatusEnum.Allowed, CliPermissionRequestStatusEnum.Denied })
            {
                List<CliPermissionRequest> answered = await _Database.CliPermissionRequests.EnumerateAsync(new CliPermissionRequestQuery { Status = status, MaxResults = 200 }, token).ConfigureAwait(false);
                foreach (CliPermissionRequest request in answered.Where(r => r.DecidedUtc > since).OrderBy(r => r.DecidedUtc))
                    if (await ResumeAsync(request, token).ConfigureAwait(false)) woken++;
            }

            return woken;
        }

        #endregion

        #region Private-Methods

        private static bool IsAnswered(CliPermissionRequest request)
        {
            return !String.IsNullOrEmpty(request.ConversationId) && String.IsNullOrEmpty(request.MissionId) && request.ParkedUtc.HasValue && request.AppliedUtc == null
                && request.DecisionSource == CliPermissionDecisionSourceEnum.Approver && request.Status != CliPermissionRequestStatusEnum.Pending;
        }

        private static string Note(CliPermissionRequest answer)
        {
            return "Your earlier turn was stopped while it waited for a person to answer a permission prompt. The answer to " + answer.ToolName + " (" + answer.SummaryText + ") is here. "
                + (answer.Status == CliPermissionRequestStatusEnum.Allowed ? "Allowed. Make the same call again and it runs." : "Denied. Do not make this call; continue without it or explain what you need.")
                + (String.IsNullOrWhiteSpace(answer.DecisionMessage) ? String.Empty : " The approver wrote: " + answer.DecisionMessage);
        }

        #endregion
    }
}
