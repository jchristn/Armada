namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;

    /// <summary>
    /// Admits a turn as soon as its captain has room, for suites that run no Admiral.
    /// </summary>
    public sealed class StubTurnDispatcher : ITurnDispatcher
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        public StubTurnDispatcher(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<TurnAdmission> WaitForAdmissionAsync(Turn turn, CancellationToken token = default)
        {
            if (turn.CaptainId == null)
            {
                List<Captain> candidates = await ExecutiveCaptainRouter.ReadCandidatesAsync(_Database, new ArmadaSettings(), turn, token).ConfigureAwait(false);
                if (candidates.Count == 0) return TurnAdmission.Refuse("No active captain may answer for this executive.");
                turn.CaptainId = candidates[0].Id;
            }

            while (!await _Database.Turns.TryClaimAsync(turn.Id, turn.CaptainId!, 32, 64, token).ConfigureAwait(false))
            {
                Captain? captain = await _Database.Captains.ReadAsync(turn.CaptainId!, token).ConfigureAwait(false);
                if (captain == null) return TurnAdmission.Refuse("The conversation's captain no longer exists.");
                await Task.Delay(20, token).ConfigureAwait(false);
            }

            turn.State = TurnStateEnum.Running;
            return TurnAdmission.Admit();
        }

        /// <inheritdoc />
        public async Task<bool> TryReassignAsync(Turn turn, string? captainId, Func<CancellationToken, Task<bool>> store, CancellationToken token = default)
        {
            if (!await store(token).ConfigureAwait(false)) return false;
            if (captainId != null) turn.CaptainId = captainId;
            return true;
        }

        /// <inheritdoc />
        public void SlotFreed()
        {
        }

        #endregion
    }
}
