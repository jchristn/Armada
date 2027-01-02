namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Raised when a stop request could not be sent to the Harbor that runs the job: it is not linked, or the send failed. The
    /// agent works on, so the caller takes back whatever it noted for the stop.
    /// </summary>
    public class HarborStopNotSentException : InvalidOperationException
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">Human-readable message.</param>
        /// <param name="inner">The error of the send, or null when there was no link.</param>
        public HarborStopNotSentException(string message, Exception? inner = null)
            : base(message, inner)
        {
        }

        #endregion
    }
}
