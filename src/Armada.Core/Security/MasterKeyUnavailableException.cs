namespace Armada.Core.Security
{
    using System;

    /// <summary>
    /// The installation's master key exists but cannot be read, or cannot be stored. Never carries the key.
    /// </summary>
    public class MasterKeyUnavailableException : Exception
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What went wrong and what to do.</param>
        /// <param name="inner">Cause, or null.</param>
        public MasterKeyUnavailableException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}
