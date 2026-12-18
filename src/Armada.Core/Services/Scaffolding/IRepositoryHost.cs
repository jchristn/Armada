namespace Armada.Core.Services.Scaffolding
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Where the Admiral creates a new repository, with its own credential (AG-6.16).
    /// </summary>
    public interface IRepositoryHost
    {
        /// <summary>
        /// Name shown to people: GitHub, or Local.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// The remote a repository of this account and name has, or would have.
        /// </summary>
        /// <param name="account">Owning account.</param>
        /// <param name="name">Repository name.</param>
        /// <returns>The remote.</returns>
        string RemoteOf(string account, string name);

        /// <summary>
        /// Whether the repository exists already.
        /// </summary>
        /// <param name="account">Owning account.</param>
        /// <param name="name">Repository name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it exists.</returns>
        Task<bool> ExistsAsync(string account, string name, CancellationToken token = default);

        /// <summary>
        /// Create the empty repository.
        /// </summary>
        /// <param name="account">Owning account.</param>
        /// <param name="name">Repository name.</param>
        /// <param name="visibility">Visibility.</param>
        /// <param name="description">Description, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The repository.</returns>
        /// <exception cref="System.InvalidOperationException">The host refused.</exception>
        Task<RepositoryHostRepository> CreateAsync(string account, string name, RepositoryVisibilityEnum visibility, string? description, CancellationToken token = default);

        /// <summary>
        /// Environment for the git process that pushes the first commit: the Admiral's credential, never written to a file or
        /// a command line.
        /// </summary>
        /// <returns>Variables, possibly none.</returns>
        Dictionary<string, string> PushEnvironment();
    }
}
