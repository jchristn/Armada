namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// An answer came second: somebody, or the same person on another device, answered first (code AlreadyAnswered).
    /// </summary>
    public sealed class AlreadyAnsweredException : OrganizationRefusedException
    {
        /// <summary>
        /// Who answered what, and when.
        /// </summary>
        public AlreadyAnsweredDetail Answered { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="answered">Who answered what, and when.</param>
        /// <param name="callerUserId">Who came second.</param>
        /// <exception cref="ArgumentNullException">Thrown when answered is null.</exception>
        public AlreadyAnsweredException(AlreadyAnsweredDetail answered, string? callerUserId)
            : base((answered ?? throw new ArgumentNullException(nameof(answered))).Code, answered.ToMessage(callerUserId) + " Your answer was not saved.")
        {
            Answered = answered;
        }
    }
}
