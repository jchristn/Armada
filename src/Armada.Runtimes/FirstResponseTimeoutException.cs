namespace Armada.Runtimes
{
    using System;

    /// <summary>
    /// The model did not begin responding within the run's first-response timeout (R17-4.5). Distinguished from an idle
    /// timeout so the Admiral can count first-response timeouts per captain from a structured fact.
    /// </summary>
    public sealed class FirstResponseTimeoutException : TimeoutException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">The message.</param>
        public FirstResponseTimeoutException(string message) : base(message)
        {
        }
    }
}
