namespace Armada.Core.Database
{
    using System;

    /// <summary>
    /// Raised at startup when the database server did not answer in time, or refused the connection for good.
    /// </summary>
    public class DatabaseUnreachableException : InvalidOperationException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="inner">What the last attempt failed with.</param>
        /// <exception cref="ArgumentNullException">The cause is missing.</exception>
        public DatabaseUnreachableException(Exception inner)
            : base("The database cannot be used: " + (inner ?? throw new ArgumentNullException(nameof(inner))).Message, inner)
        {
        }
    }
}
