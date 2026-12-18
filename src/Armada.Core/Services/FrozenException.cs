namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A freeze holds what the caller asked to start. REST answers 409 with the code in Data.Code.
    /// </summary>
    public class FrozenException : InvalidOperationException
    {
        /// <summary>
        /// Code of the refusal.
        /// </summary>
        public const string ErrorCode = "Frozen";

        /// <summary>
        /// The freeze.
        /// </summary>
        public FreezeHold Hold { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="hold">The freeze.</param>
        /// <exception cref="ArgumentNullException">hold is null.</exception>
        public FrozenException(FreezeHold hold) : base("Freeze " + (hold ?? throw new ArgumentNullException(nameof(hold))).FreezeId + " holds this work"
            + (String.IsNullOrWhiteSpace(hold.Reason) ? "." : ": " + hold.Reason.Trim().TrimEnd('.') + ".") + " It cannot start until the freeze is released.")
        {
            Hold = hold;
        }
    }
}
