namespace Armada.Core.Services.Interfaces
{
    /// <summary>
    /// Git operations for repository and worktree management: the four parts together (R17-3.3). Depend on the part a
    /// consumer uses (<see cref="IDockGitOperations"/>, <see cref="ILandingGitOperations"/>,
    /// <see cref="IRemoteGitOperations"/>, <see cref="IRepositoryInspector"/>) when it needs only one.
    /// </summary>
    public interface IGitService : IDockGitOperations, ILandingGitOperations, IRemoteGitOperations, IRepositoryInspector
    {
    }
}
