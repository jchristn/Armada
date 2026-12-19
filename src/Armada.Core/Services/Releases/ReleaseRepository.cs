namespace Armada.Core.Services.Releases
{
    using System;

    /// <summary>
    /// The repository a release is made from, on the release's host.
    /// </summary>
    public sealed class ReleaseRepository
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="path">Path on the host.</param>
        /// <param name="host">The host.</param>
        /// <param name="commands">Runs git there.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ReleaseRepository(string path, IReleaseHost host, IHostCommandExecutor commands)
        {
            Path = String.IsNullOrWhiteSpace(path) ? throw new ArgumentNullException(nameof(path)) : path;
            Host = host ?? throw new ArgumentNullException(nameof(host));
            Commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        /// <summary>
        /// Path on the host.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// The host.
        /// </summary>
        public IReleaseHost Host { get; }

        /// <summary>
        /// Runs git there.
        /// </summary>
        public IHostCommandExecutor Commands { get; }

        /// <summary>
        /// Where the tags of the remote are. A Harbor keeps them apart from those of a person's checkout.
        /// </summary>
        public string TagPrefix => Host.HarborId == null ? "refs/tags/" : HarborDockManager.ReleaseTagPrefix;

        /// <summary>
        /// Name of the repository for the lock of everything that writes its refs.
        /// </summary>
        public string LockKey => Host.HarborId == null ? Path : "/harbor/" + Host.HarborId + "/" + Path.Replace(':', '_');
    }
}
