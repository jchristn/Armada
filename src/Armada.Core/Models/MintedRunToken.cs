namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A run token at the moment it is minted, the only time its value exists outside the run.
    /// </summary>
    public sealed class MintedRunToken
    {
        /// <summary>The stored row.</summary>
        public RunToken Token { get; }

        /// <summary>The value the run presents. Not stored, and never to be logged.</summary>
        public string Value { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="token">The stored row.</param>
        /// <param name="value">The value.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public MintedRunToken(RunToken token, string value)
        {
            Token = token ?? throw new ArgumentNullException(nameof(token));
            Value = !String.IsNullOrEmpty(value) ? value : throw new ArgumentNullException(nameof(value));
        }
    }
}
