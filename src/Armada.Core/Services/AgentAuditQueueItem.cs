namespace Armada.Core.Services
{
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// One entry of the agent audit's write queue: a read to write, or a request to be told when all before it is written.
    /// </summary>
    internal sealed class AgentAuditQueueItem
    {
        internal AgentAct? Act { get; init; } = null;

        internal TaskCompletionSource? Written { get; init; } = null;
    }
}
