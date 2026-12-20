namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Where the wakes that an employee asks for itself run: in the conversation it asked from, so that the person there, and
    /// the chat thread that conversation came from, get the answers. Its own thread is where they go anyway, and nobody reads
    /// along there.
    /// </summary>
    internal static class WakeConversation
    {
        /// <summary>
        /// The conversation of a run that asks for itself, or null.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">The employee that is woken.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation id, or null when a person asks, another employee asks, or the run is in the employee's own thread.</returns>
        internal static async Task<string?> OfAsync(DatabaseDriver database, AuthContext caller, Employee employee, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.ConversationId) || !String.Equals(caller.EmployeeId, employee.Id, StringComparison.Ordinal)) return null;
            string? own = await database.AgentTasks.ReadThreadAsync(employee.Id, token).ConfigureAwait(false);
            return String.Equals(own, caller.ConversationId, StringComparison.Ordinal) ? null : caller.ConversationId;
        }
    }
}
