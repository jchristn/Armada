namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Runs no consult turns, for tests of consults that an agent outside Armada answers.
    /// </summary>
    public sealed class NoConsultTurns : IConsultTurns
    {
        /// <inheritdoc />
        public Task<string?> FindRefusalAsync(Consult consult, CancellationToken token = default)
        {
            return Task.FromResult<string?>("this test runs no turns");
        }

        /// <inheritdoc />
        public Task<ConsultTurnResult> RunAsync(Consult consult, Func<Turn?, Task> onTurn, CancellationToken token = default)
        {
            throw new InvalidOperationException("This test runs no turns.");
        }
    }
}
