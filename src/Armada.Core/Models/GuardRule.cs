namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One row of the guard decision table.
    /// </summary>
    public class GuardRule
    {
        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; }

        /// <summary>
        /// What it counts and where.
        /// </summary>
        public string Counts { get; }

        /// <summary>
        /// What it does when it trips.
        /// </summary>
        public GuardActionEnum Action { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="guard">The guard.</param>
        /// <param name="counts">What it counts and where.</param>
        /// <param name="action">What it does when it trips.</param>
        public GuardRule(GuardEnum guard, string counts, GuardActionEnum action)
        {
            Guard = guard;
            Counts = counts;
            Action = action;
        }
    }
}
