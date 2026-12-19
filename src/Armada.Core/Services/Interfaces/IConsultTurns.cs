namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Runs the turn that answers a consult (AG-7.4). The Admiral implements it: the turn reads and never writes, whatever the
    /// answerer's own policy says.
    /// </summary>
    public interface IConsultTurns
    {
        /// <summary>
        /// Why an employee cannot be consulted: no captain that may run it can hold itself to reading.
        /// </summary>
        /// <param name="consult">The consult, with its answerer and the person it works for.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reason, or null when it can be consulted.</returns>
        Task<string?> FindRefusalAsync(Consult consult, CancellationToken token = default);

        /// <summary>
        /// Run the turn and wait for its end.
        /// </summary>
        /// <param name="consult">The consult.</param>
        /// <param name="onTurn">Called with the turn when it is stored, and again when it starts. Called with null when an agent outside Armada, which has no turn, began to answer.</param>
        /// <param name="token">Stops the turn.</param>
        /// <returns>The answer, or why there is none.</returns>
        /// <exception cref="OperationCanceledException">The token stopped the turn.</exception>
        Task<ConsultTurnResult> RunAsync(Consult consult, Func<Turn?, Task> onTurn, CancellationToken token = default);
    }
}
