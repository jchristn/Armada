namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Writes the lesson of a settled finding to the memory of an employee (AG-7.13).
    /// </summary>
    public interface IFindingLessons
    {
        /// <summary>
        /// Write a lesson. One with the same key is replaced.
        /// </summary>
        /// <param name="lineage">The lineage that closed.</param>
        /// <param name="lesson">The lesson.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task WriteAsync(Lineage lineage, FindingLesson lesson, CancellationToken token = default);
    }
}
