namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Wakes the recipient of an urgent message (AG-7.5). The wake scheduler of AG-5.16 implements it and applies the wake rate
    /// guard. Without one, filing the message starts the recipient's next turn as it does for any message.
    /// </summary>
    public interface IMessageWakes
    {
        /// <summary>
        /// Wake an employee for a message that is filed in its inbox.
        /// </summary>
        /// <param name="recipient">The employee.</param>
        /// <param name="message">The message.</param>
        /// <param name="inboxItemId">Where it was filed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="Armada.Core.Services.GuardTrippedException">The wake rate is reached. The message stays in the inbox.</exception>
        Task WakeAsync(Employee recipient, AgentMessage message, string inboxItemId, CancellationToken token = default);
    }
}
