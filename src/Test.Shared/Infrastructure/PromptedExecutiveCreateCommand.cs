namespace Test.Shared.Infrastructure
{
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// <c>armada executive create</c> with a person at the terminal.
    /// </summary>
    public sealed class PromptedExecutiveCreateCommand : ExecutiveCreateCommand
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
