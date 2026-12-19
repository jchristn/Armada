namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Where the turns of an employee read what is filed for them: an assignment, a completion notice, a request of its team.
    /// The Admiral implements it over its conversation turns, so that one turn at a time runs per employee and reads
    /// everything that waits together.
    /// </summary>
    public interface IManagementTurns
    {
        /// <summary>
        /// File a note for an employee in the conversation of its management turns, creating that conversation the first time,
        /// and start a turn when none runs there.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="note">The item. Its conversation is set here; its body, sender, lineage and dedupe key are kept.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation, or null when the note was filed before under its dedupe key.</returns>
        Task<string?> FileAsync(Employee employee, EmployeeInboxItem note, CancellationToken token = default);

        /// <summary>
        /// File a note in a conversation that exists, and start a turn when none runs there.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="note">The item. Its conversation is set here.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the conversation is gone or the note was filed before under its dedupe key.</returns>
        Task<bool> TellAsync(string conversationId, EmployeeInboxItem note, CancellationToken token = default);

        /// <summary>
        /// Stop a turn that has not ended, with the captain that runs it. A turn that ended, or is gone, is left alone.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="reason">Why, for the record.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task StopAsync(string turnId, string reason, CancellationToken token = default);
    }
}
