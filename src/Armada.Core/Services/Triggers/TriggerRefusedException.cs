namespace Armada.Core.Services.Triggers
{
    using System;

    /// <summary>
    /// A change to a trigger that is refused, with the code from <see cref="Armada.Core.Errors.ErrorCodeRegistry"/> and the
    /// HTTP status the routes answer with.
    /// </summary>
    public class TriggerRefusedException : InvalidOperationException
    {
        /// <summary>
        /// The code.
        /// </summary>
        public string Code { get; }

        /// <summary>
        /// The HTTP status.
        /// </summary>
        public int StatusCode { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">The code.</param>
        /// <param name="statusCode">The HTTP status.</param>
        /// <param name="message">What to tell the caller.</param>
        /// <exception cref="ArgumentNullException">The code is null.</exception>
        public TriggerRefusedException(string code, int statusCode, string message) : base(message)
        {
            Code = code ?? throw new ArgumentNullException(nameof(code));
            StatusCode = statusCode;
        }
    }
}
