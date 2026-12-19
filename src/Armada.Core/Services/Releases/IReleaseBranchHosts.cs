namespace Armada.Core.Services.Releases
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Tells the merge queue where the branch of a release is, when no dock made it (AG-8.22).
    /// </summary>
    public interface IReleaseBranchHosts
    {
        /// <summary>
        /// The place of a release branch.
        /// </summary>
        /// <param name="entry">The merge entry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A dock that is not stored and names the Harbor, its repository and a folder for the merge. Null for a branch that no Harbor release made.</returns>
        Task<Dock?> FindAsync(MergeEntry entry, CancellationToken token = default);
    }
}
