namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The declaration of one inbox kind.
    /// </summary>
    public sealed class InboxKind
    {
        private readonly bool _Dismissible = false;

        /// <summary>
        /// Kind, one of <see cref="InboxItemKinds"/>.
        /// </summary>
        public string Name { get; init; } = "";

        /// <summary>
        /// How it stands to the work behind it.
        /// </summary>
        public InboxTierEnum Tier { get; init; } = InboxTierEnum.Problem;

        /// <summary>
        /// How it reaches a person who set nothing.
        /// </summary>
        public InboxDeliveryEnum Delivery { get; init; } = InboxDeliveryEnum.List;

        /// <summary>
        /// Prefix of the ids of its items.
        /// </summary>
        public string IdPrefix { get; init; } = "";

        /// <summary>
        /// Whether the items of one group can be answered together with the same option: only for an answer that means the same
        /// for each of them.
        /// </summary>
        public bool GroupAnswer { get; init; } = false;

        /// <summary>
        /// Whether a person may take its items off their own list without settling them. Always so for a notice. A kind that is no
        /// notice is dismissed only by naming the item, and only the failure that was seen: a later failure of the same item comes back.
        /// </summary>
        public bool Dismissible { get => _Dismissible || Tier == InboxTierEnum.Notice; init => _Dismissible = value; }

        /// <summary>
        /// Clients in which it can be answered.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The clients of Armada")]
        public IReadOnlyList<AttentionClientEnum> AnsweredIn { get; init; } = Array.Empty<AttentionClientEnum>();

        /// <summary>
        /// The answers it takes. Empty for a kind that a person settles where the problem is.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The options of one kind")]
        public IReadOnlyList<InboxOption> Options { get; init; } = Array.Empty<InboxOption>();

        /// <summary>
        /// Find an option.
        /// </summary>
        /// <param name="name">Option name, ignoring case.</param>
        /// <returns>The option, or null.</returns>
        public InboxOption? Find(string? name)
        {
            return Options.FirstOrDefault(o => String.Equals(o.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
