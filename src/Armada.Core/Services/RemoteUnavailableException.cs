namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Thrown when git could not reach the remote of a repository, so nothing is known about the work itself.
    /// </summary>
    public sealed class RemoteUnavailableException : Exception
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What git said.</param>
        /// <param name="inner">The failure of the git command, or null.</param>
        public RemoteUnavailableException(string message, Exception? inner = null) : base(message, inner)
        {
        }
    }
}
