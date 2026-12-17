namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// How many of one thing an upgrade moves or moved.
    /// </summary>
    public class UpgradeCount
    {
        /// <summary>
        /// What was counted.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// How many.
        /// </summary>
        public long Count { get; set; } = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public UpgradeCount()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">What was counted.</param>
        /// <param name="count">How many.</param>
        /// <exception cref="ArgumentNullException">The name is missing.</exception>
        public UpgradeCount(string name, long count)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Count = count;
        }
    }
}
