namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A button of a card.
    /// </summary>
    public class ChatCardOption
    {
        /// <summary>
        /// The option of the item's kind.
        /// </summary>
        public string Name { get; set; } = String.Empty;

        /// <summary>
        /// What the button says.
        /// </summary>
        public string Label { get; set; } = String.Empty;
    }
}
