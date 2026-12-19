namespace Test.Shared.Infrastructure
{
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// <c>armada token update</c> with a person at the terminal.
    /// </summary>
    public sealed class PromptedTokenUpdateCommand : TokenUpdateCommand
    {
        /// <summary>
        /// The person.
        /// </summary>
        public static FakeElevationPrompt Person { get; } = new FakeElevationPrompt();

        /// <inheritdoc />
        protected override IElevationPrompt ElevationPrompt
        {
            get { return Person; }
        }
    }
}
