namespace Test.Shared.Infrastructure
{
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// armada authority grant with a person at the terminal, who types the password the test sets.
    /// </summary>
    public sealed class PromptedAuthorityGrantCommand : AuthorityGrantCommand
    {
        /// <summary>
        /// The person at the terminal.
        /// </summary>
        public static FakeElevationPrompt Person { get; } = new FakeElevationPrompt();

        /// <inheritdoc />
        protected override IElevationPrompt ElevationPrompt
        {
            get { return Person; }
        }
    }
}
