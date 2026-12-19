namespace Armada.Core.Services.Releases
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A condition of a publish does not hold (AG-8.12), so no key is delivered and nothing is pushed. The message names the
    /// condition and what would make it hold.
    /// </summary>
    public class ReleaseBlockedException : OrganizationRefusedException
    {
        /// <summary>
        /// The code.
        /// </summary>
        public const string BlockedCode = "ReleaseBlocked";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="condition">Condition.</param>
        /// <param name="message">What is missing.</param>
        public ReleaseBlockedException(ReleaseConditionEnum condition, string message)
            : base(BlockedCode, message)
        {
            Condition = condition;
        }

        /// <summary>
        /// The condition.
        /// </summary>
        public ReleaseConditionEnum Condition { get; }
    }
}
