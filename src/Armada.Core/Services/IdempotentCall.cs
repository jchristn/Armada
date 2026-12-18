namespace Armada.Core.Services
{
    using System;
    using System.Threading;

    /// <summary>
    /// The call that holds an idempotency key on this flow. A route whose answers can carry a credential says here that this
    /// one carries none, so that it may be stored.
    /// </summary>
    public sealed class IdempotentCall
    {
        private static readonly AsyncLocal<IdempotentCall?> _Current = new AsyncLocal<IdempotentCall?>();

        /// <summary>
        /// The call, or null when the request presented no key.
        /// </summary>
        public static IdempotentCall? Current
        {
            get { return _Current.Value; }
        }

        /// <summary>
        /// Whether the answer is known to carry no credential. Default false.
        /// </summary>
        public bool AnswerCarriesNoCredential { get; set; } = false;

        /// <summary>
        /// Make a new call current until the returned scope is disposed.
        /// </summary>
        /// <param name="call">The call.</param>
        /// <returns>The scope.</returns>
        public static IDisposable Begin(out IdempotentCall call)
        {
            IdempotentCall? previous = _Current.Value;
            call = new IdempotentCall();
            _Current.Value = call;
            return new AmbientScope(() => _Current.Value = previous);
        }
    }
}
