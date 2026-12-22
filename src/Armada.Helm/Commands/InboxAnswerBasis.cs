namespace Armada.Helm.Commands
{
    using System;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// What one answer of <c>armada inbox answer</c> is based on.
    /// </summary>
    internal sealed class InboxAnswerBasis
    {
        /// <summary>
        /// The item as it waits now, or null when it no longer waits or was not read.
        /// </summary>
        internal InboxItem? Current { get; set; } = null;

        /// <summary>
        /// How it compares with what armada inbox listed.
        /// </summary>
        internal InboxListingCheckEnum Check { get; set; } = InboxListingCheckEnum.Same;

        /// <summary>
        /// The asked time the answer is for, sent as SeenUtc, or null.
        /// </summary>
        internal DateTime? SeenUtc { get; set; } = null;

        /// <summary>
        /// For a proposal: the ArgumentsBasis of what it asks for as it was read, sent with an approval, or null.
        /// </summary>
        internal string? ArgumentsBasis => Current?.ArgumentsBasis;

        /// <summary>
        /// Why it is not answered without asking, or null.
        /// </summary>
        internal string? Refusal { get; set; } = null;
    }
}
