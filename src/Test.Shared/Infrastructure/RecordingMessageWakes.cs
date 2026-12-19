namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Records whom an urgent message wakes, or refuses as the wake rate guard does.
    /// </summary>
    public sealed class RecordingMessageWakes : IMessageWakes
    {
        /// <summary>
        /// IDs of the employees woken.
        /// </summary>
        public List<string> Woken { get; } = new List<string>();

        /// <summary>
        /// Whether to refuse every wake.
        /// </summary>
        public bool Refuse { get; set; } = false;

        /// <inheritdoc />
        public Task WakeAsync(Employee employee, AgentMessage message, string inboxItemId, CancellationToken token = default)
        {
            if (Refuse) throw new GuardTrippedException(new GuardEvent { Guard = GuardEnum.SendRate, Detail = "Too many wakes." });
            Woken.Add(employee.Id);
            return Task.CompletedTask;
        }
    }
}
