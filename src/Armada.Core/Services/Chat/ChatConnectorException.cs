namespace Armada.Core.Services.Chat
{
    using System;

    /// <summary>
    /// A chat service refused something, or could not be reached. The code says what, and callers decide by it and never by the
    /// message.
    /// </summary>
    public sealed class ChatConnectorException : Exception
    {
        /// <summary>
        /// The provider's code, or one of Armada's: <see cref="Unreachable"/>, <see cref="Limited"/>.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// Whether trying again cannot help until a person changes something.
        /// </summary>
        public bool IsPermanent { get; }

        /// <summary>
        /// How long the provider asks to wait, or null.
        /// </summary>
        public TimeSpan? RetryAfter { get; }

        /// <summary>
        /// The code of a service that did not answer.
        /// </summary>
        public const string Unreachable = "unreachable";

        /// <summary>
        /// The code of a service that asks for a pause.
        /// </summary>
        public const string Limited = "rate_limited";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">The code.</param>
        /// <param name="message">What is wrong and what to do, for a person.</param>
        /// <param name="isPermanent">Whether trying again cannot help.</param>
        /// <param name="retryAfter">How long to wait, or null.</param>
        /// <param name="inner">What caused it, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when the code is null.</exception>
        public ChatConnectorException(string code, string message, bool isPermanent, TimeSpan? retryAfter = null, Exception? inner = null) : base(message, inner)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            IsPermanent = isPermanent;
            RetryAfter = retryAfter;
        }
    }
}
