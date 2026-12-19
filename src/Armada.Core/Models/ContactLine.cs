namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Whether one employee may contact another, and by which line.
    /// </summary>
    public class ContactLine
    {
        /// <summary>
        /// Whether it may.
        /// </summary>
        public bool Open { get; set; } = false;

        /// <summary>
        /// The line that allows it.
        /// </summary>
        public ContactLineEnum Kind { get; set; } = ContactLineEnum.None;

        /// <summary>
        /// In a sentence. Without a line it names the common manager to go through.
        /// </summary>
        public string Text { get; set; } = String.Empty;
    }
}
