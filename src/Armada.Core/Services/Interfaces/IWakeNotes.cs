namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The pinned notes of an employee for a wake turn (AG-5.1). Memory owns them; a wake only reads them.
    /// </summary>
    public interface IWakeNotes
    {
        /// <summary>
        /// The pinned notes, bounded, as the prompt shows them.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The text, or null when it has none.</returns>
        Task<string?> ReadPinnedAsync(Employee employee, CancellationToken token = default);
    }
}
