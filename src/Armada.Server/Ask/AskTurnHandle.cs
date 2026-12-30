namespace Armada.Server.Ask
{
    using System;
    using System.Threading;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A captain turn running in a conversation (at most one per conversation).
    /// </summary>
    public class AskTurnHandle
    {
        #region Public-Members

        /// <summary>
        /// Turn identifier stamped on the conversation and turn events.
        /// </summary>
        public string TurnId => Turn.Id;

        /// <summary>
        /// The turn as it is stored. A turn without a captain (a deterministic summary) is not.
        /// </summary>
        public Turn Turn { get; }

        /// <summary>
        /// Conversation identifier.
        /// </summary>
        public string ConversationId => Turn.ConversationId!;

        /// <summary>
        /// Captain running the turn, or null for a captain-less turn (deterministic summary).
        /// </summary>
        public string? CaptainId => Turn.CaptainId;

        /// <summary>
        /// Whether the turn has a row. A summary that is written without a model has none.
        /// </summary>
        public bool Stored { get; set; } = false;

        /// <summary>
        /// Tool whose permission prompt a person has to answer first, when the turn was stopped for that; else null.
        /// </summary>
        public string? ParkedOn { get; set; } = null;

        /// <summary>
        /// How often the turn was moved to another captain while it waited. Its wait is told again after each move, also when it
        /// reads the same.
        /// </summary>
        public int Moves => Volatile.Read(ref _Moves);

        /// <summary>
        /// Whether what the turn writes is kept from the clients until it ends: it reads nothing but wakes its employee set for
        /// itself, and one that ends Quiet posts no reply.
        /// </summary>
        public bool HeldBack
        {
            get => Volatile.Read(ref _HeldBack);
            set => Volatile.Write(ref _HeldBack, value);
        }

        /// <summary>
        /// Cancellation source; cancelling stops the captain's process.
        /// </summary>
        public CancellationTokenSource Cancellation { get; } = new CancellationTokenSource();

        /// <summary>
        /// UTC start time.
        /// </summary>
        public DateTime StartedUtc { get; } = DateTime.UtcNow;

        /// <summary>
        /// What the turn has streamed so far (reply text, thinking, tool calls).
        /// </summary>
        public AskTurnLiveState Live { get; } = new AskTurnLiveState();

        #endregion

        #region Private-Members

        private int _Moves = 0;
        private bool _HeldBack = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="kind">Why the turn runs.</param>
        /// <exception cref="ArgumentNullException">Thrown when conversation is null.</exception>
        public AskTurnHandle(Conversation conversation, TurnKindEnum kind)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            Turn = new Turn
            {
                TenantId = conversation.TenantId ?? Constants.DefaultTenantId,
                UserId = conversation.UserId ?? Constants.DefaultUserId,
                ConversationId = conversation.Id,
                EmployeeId = conversation.EmployeeId,
                CaptainId = String.IsNullOrEmpty(conversation.CaptainId) ? null : conversation.CaptainId,
                Kind = kind
            };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Note that the turn was moved to another captain.
        /// </summary>
        public void Moved()
        {
            Interlocked.Increment(ref _Moves);
        }

        #endregion
    }
}
