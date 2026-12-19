namespace Armada.Core.Services.Releases
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// The key of a registry for one act: its value where the Admiral holds it, or only its name where a Harbor does (AG-8.22).
    /// </summary>
    public sealed class ReleaseKey
    {
        /// <summary>
        /// Instantiate with a value that the Admiral read.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <exception cref="ArgumentNullException">value is null.</exception>
        public ReleaseKey(string value)
        {
            Value = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Instantiate with the name of a key that a Harbor reads.
        /// </summary>
        /// <param name="held">Reference.</param>
        /// <exception cref="ArgumentNullException">held is null.</exception>
        public ReleaseKey(SecretReference held)
        {
            Held = held ?? throw new ArgumentNullException(nameof(held));
        }

        /// <summary>
        /// The value, or null when a Harbor holds it.
        /// </summary>
        public string? Value { get; }

        /// <summary>
        /// The key by name, or null when the Admiral read it.
        /// </summary>
        public SecretReference? Held { get; }
    }
}
