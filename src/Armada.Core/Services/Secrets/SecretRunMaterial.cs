namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// The values one process is handed (AG-8.5): variables, files in a directory private to the run, and the variables and
    /// headers of its tool servers. It holds values, so it is never logged, stored or serialized. Disposing it removes the
    /// files and gives leases back; a second call does nothing. Thread safe.
    /// </summary>
    public sealed class SecretRunMaterial : IAsyncDisposable
    {
        #region Public-Members

        /// <summary>
        /// Variables of the process, files included: their variable holds the path.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public IReadOnlyDictionary<string, string> Environment { get; }

        /// <summary>
        /// What tool servers are given.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public IReadOnlyList<ToolServerSecret> ToolServers { get; }

        /// <summary>
        /// What a launch on a Harbor carries over the link. Empty for a process of this host.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public IReadOnlyList<HarborSecret> ForHarbor { get; init; } = Array.Empty<HarborSecret>();

        /// <summary>
        /// What was handed over, by name.
        /// </summary>
        public IReadOnlyList<SecretDelivery> Delivered { get; }

        /// <summary>
        /// What could not be read where it lives.
        /// </summary>
        public IReadOnlyList<SecretWithheld> Failed { get; }

        /// <summary>
        /// The directory of the files, or null when there are none.
        /// </summary>
        public string? Directory { get; }

        #endregion

        #region Private-Members

        private readonly Func<Task> _Release;
        private int _Released = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="environment">Variables.</param>
        /// <param name="toolServers">What tool servers are given.</param>
        /// <param name="delivered">What was handed over.</param>
        /// <param name="failed">What could not be read.</param>
        /// <param name="directory">Directory of the files, or null.</param>
        /// <param name="release">Removes the files and gives leases back.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument other than directory is null.</exception>
        internal SecretRunMaterial(IReadOnlyDictionary<string, string> environment, IReadOnlyList<ToolServerSecret> toolServers, IReadOnlyList<SecretDelivery> delivered,
            IReadOnlyList<SecretWithheld> failed, string? directory, Func<Task> release)
        {
            Environment = environment ?? throw new ArgumentNullException(nameof(environment));
            ToolServers = toolServers ?? throw new ArgumentNullException(nameof(toolServers));
            Delivered = delivered ?? throw new ArgumentNullException(nameof(delivered));
            Failed = failed ?? throw new ArgumentNullException(nameof(failed));
            Directory = directory;
            _Release = release ?? throw new ArgumentNullException(nameof(release));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _Released, 1) != 0) return;
            await _Release().ConfigureAwait(false);
        }

        #endregion
    }
}
