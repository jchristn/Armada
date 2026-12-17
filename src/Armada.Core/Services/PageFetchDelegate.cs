namespace Armada.Core.Services
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Read one page of a source that pages itself (a database enumeration). The result's <see cref="EnumerationResult{T}.TotalRecords"/> must be the source's exact total.
    /// </summary>
    /// <typeparam name="T">Item type.</typeparam>
    /// <param name="page">Records to pass over and to return.</param>
    /// <param name="token">Cancellation token.</param>
    /// <returns>The page.</returns>
    public delegate Task<EnumerationResult<T>> PageFetchDelegate<T>(PagedQuery page, CancellationToken token);
}
