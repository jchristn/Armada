namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A guard refused the act. REST answers 409 with the code, the guard, its limit and how much is used in Data.
    /// </summary>
    public class GuardTrippedException : InvalidOperationException
    {
        /// <summary>
        /// Code of the refusal.
        /// </summary>
        public const string ErrorCode = "GuardTripped";

        /// <summary>
        /// The guard.
        /// </summary>
        public GuardEnum Guard { get; }

        /// <summary>
        /// The limit in force.
        /// </summary>
        public long Limit { get; }

        /// <summary>
        /// How much is used.
        /// </summary>
        public long Used { get; }

        /// <summary>
        /// Instantiate from a trip.
        /// </summary>
        /// <param name="trip">The trip.</param>
        /// <exception cref="ArgumentNullException">trip is null.</exception>
        public GuardTrippedException(GuardEvent trip) : base((trip ?? throw new ArgumentNullException(nameof(trip))).Detail)
        {
            Guard = trip.Guard;
            Limit = trip.Limit;
            Used = trip.Used;
        }
    }
}
