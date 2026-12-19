namespace Armada.Tui.Screens.Guards
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// One limit of one guard, as a row. Thread-safe (immutable).
    /// </summary>
    public class GuardLimitRow
    {
        #region Public-Members

        /// <summary>
        /// The guard.
        /// </summary>
        public GuardExplanation Guard { get; }

        /// <summary>
        /// The limit.
        /// </summary>
        public GuardLimitInForce Limit { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="guard">Guard.</param>
        /// <param name="limit">Limit.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public GuardLimitRow(GuardExplanation guard, GuardLimitInForce limit)
        {
            Guard = guard ?? throw new ArgumentNullException(nameof(guard));
            Limit = limit ?? throw new ArgumentNullException(nameof(limit));
        }

        #endregion
    }
}
