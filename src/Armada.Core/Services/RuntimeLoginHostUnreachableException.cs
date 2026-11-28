namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// The host of a runtime login (a Harbor) is not connected or did not answer in time, so a login operation could not
    /// run there. Surfaces map it to "service unavailable"; verification records the login as Unreachable.
    /// </summary>
    public class RuntimeLoginHostUnreachableException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// The Harbor that could not be reached.
        /// </summary>
        public string HarborId { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="message">Operator-facing message.</param>
        /// <param name="inner">The underlying exception, or null.</param>
        public RuntimeLoginHostUnreachableException(string harborId, string message, Exception? inner = null)
            : base(message, inner)
        {
            HarborId = harborId ?? "";
        }

        #endregion
    }
}
