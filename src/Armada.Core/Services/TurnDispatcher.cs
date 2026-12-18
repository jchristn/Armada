namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The turns whose runners wait for the Admiral's dispatcher. Each dispatch pass admits what fits, oldest first
    /// (<see cref="TurnAdmissionPass"/>). A queued turn without a waiting runner is never admitted, because nothing would
    /// run it. Thread safe.
    /// </summary>
    public sealed class TurnDispatcher : ITurnDispatcher
    {
        #region Public-Members

        /// <summary>
        /// Freeze gate. A held turn is refused.
        /// </summary>
        public IFreezeGate Freezes
        {
            get => _Freezes;
            set => _Freezes = value ?? new OpenFreezeGate();
        }

        /// <summary>
        /// Says when the host of a turn is full, or null when every host has room.
        /// </summary>
        public ITurnPlacement? Placement { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly Action _RequestDispatch;
        private readonly ConcurrentDictionary<string, TurnWaiter> _Waiters = new ConcurrentDictionary<string, TurnWaiter>(StringComparer.Ordinal);
        private IFreezeGate _Freezes = new OpenFreezeGate();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="requestDispatch">Wakes the dispatcher. Must return at once.</param>
        /// <exception cref="ArgumentNullException">Thrown when requestDispatch is null.</exception>
        public TurnDispatcher(Action requestDispatch)
        {
            _RequestDispatch = requestDispatch ?? throw new ArgumentNullException(nameof(requestDispatch));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<TurnAdmission> WaitForAdmissionAsync(Turn turn, CancellationToken token = default)
        {
            if (turn == null) throw new ArgumentNullException(nameof(turn));
            TurnWaiter waiter = new TurnWaiter(turn);
            if (!_Waiters.TryAdd(turn.Id, waiter)) throw new InvalidOperationException("Turn " + turn.Id + " is already waiting.");
            try
            {
                _RequestDispatch();
                return await waiter.Answer.WaitAsync(token).ConfigureAwait(false);
            }
            finally
            {
                _Waiters.TryRemove(turn.Id, out TurnWaiter? _);
            }
        }

        /// <inheritdoc />
        public void SlotFreed()
        {
            _RequestDispatch();
        }

        #endregion

        #region Internal-Methods

        internal bool HasWaiting => !_Waiters.IsEmpty;

        internal List<TurnWaiter> Waiting()
        {
            return _Waiters.Values.OrderBy(w => w.Turn.CreatedUtc).ThenBy(w => w.Turn.Id, StringComparer.Ordinal).ToList();
        }

        #endregion
    }
}
