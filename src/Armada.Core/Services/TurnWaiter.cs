namespace Armada.Core.Services
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// A runner that waits for its turn to be admitted.
    /// </summary>
    internal sealed class TurnWaiter
    {
        private readonly TaskCompletionSource<TurnAdmission> _Answer = new TaskCompletionSource<TurnAdmission>(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Turn Turn { get; }

        internal Task<TurnAdmission> Answer => _Answer.Task;

        internal TurnWaiter(Turn turn)
        {
            Turn = turn ?? throw new ArgumentNullException(nameof(turn));
        }

        internal void Complete(TurnAdmission admission)
        {
            _Answer.TrySetResult(admission);
        }
    }
}
