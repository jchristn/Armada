namespace Test.Shared.Infrastructure
{
    using System;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// A person at a terminal, or a script without one.
    /// </summary>
    public sealed class FakeElevationPrompt : IElevationPrompt
    {
        /// <summary>
        /// What is typed; null for a script.
        /// </summary>
        public string? Password { get; set; } = null;

        /// <summary>
        /// How often it was asked.
        /// </summary>
        public int Asked { get; private set; } = 0;

        /// <inheritdoc />
        public bool CanAsk
        {
            get { return Password != null; }
        }

        /// <inheritdoc />
        public string? Ask(string message)
        {
            Asked++;
            return Password;
        }
    }
}
