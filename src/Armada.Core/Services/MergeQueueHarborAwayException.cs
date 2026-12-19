namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// The Harbor that holds a merge entry's branch is not connected. The entry waits for it instead of failing.
    /// </summary>
    internal sealed class MergeQueueHarborAwayException : InvalidOperationException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">The wait reason, naming the Harbor.</param>
        internal MergeQueueHarborAwayException(string message) : base(message)
        {
        }
    }
}
