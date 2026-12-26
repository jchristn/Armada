namespace Test.Smoke
{
    using System.Threading.Tasks;
    using global::Xunit;
    using global::Xunit.Abstractions;

    /// <summary>
    /// xUnit host for the Armada smoke subset. Runs the suites listed in <see cref="SmokeSuites"/> through
    /// <c>dotnet test</c> for a fast pre-landing check; Test.Xunit remains the full run.
    /// </summary>
    public sealed class SmokeXunitTests
    {
        private readonly ITestOutputHelper _Output;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="output">Takes the summary of the run.</param>
        public SmokeXunitTests(ITestOutputHelper output)
        {
            _Output = output;
        }

        /// <summary>
        /// Execute the smoke suites as a single aggregated fact, in several worker processes (ARMADA_SMOKE_WORKERS sets how many).
        /// </summary>
        /// <returns>Task.</returns>
        [Fact]
        public async Task RunAll()
        {
            _Output.WriteLine(await new SmokeRun(SmokeSuites.All).RunAsync());
        }
    }
}
