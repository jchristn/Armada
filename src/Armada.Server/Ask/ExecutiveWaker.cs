namespace Armada.Server.Ask
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Wakes an executive in a conversation and tells it something: the answer to a proposal, to a permission prompt or to an
    /// escalation. The note is stored, so a stop of the Admiral does not lose it, and the turn that reads it starts when the
    /// conversation is free.
    /// </summary>
    public sealed class ExecutiveWaker : IExecutiveWake
    {
        #region Private-Members

        private readonly AskTurnCoordinator _Turns;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="turns">Turns of conversations.</param>
        /// <exception cref="ArgumentNullException">Thrown when turns is null.</exception>
        public ExecutiveWaker(AskTurnCoordinator turns)
        {
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Tell the executive of a conversation something and have it continue.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="note">What it is told.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the conversation is gone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when note is null or empty.</exception>
        public Task<bool> WakeAsync(string conversationId, string note, CancellationToken token = default)
        {
            return WakeAsync(conversationId, note, null, token);
        }

        /// <summary>
        /// Tell the executive of a conversation something once and have it continue.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="note">What it is told.</param>
        /// <param name="dedupeKey">Key of what is told; a second note with the same key is dropped. Null tells it every time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the conversation is gone or the key was used before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when note is null or empty.</exception>
        public Task<bool> WakeAsync(string conversationId, string note, string? dedupeKey, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(note)) throw new ArgumentNullException(nameof(note));
            return _Turns.WakeAsync(conversationId, note, dedupeKey, token);
        }

        /// <inheritdoc />
        Task IExecutiveWake.WakeAsync(string conversationId, string note, CancellationToken token)
        {
            return WakeAsync(conversationId, note, null, token);
        }

        #endregion
    }
}
