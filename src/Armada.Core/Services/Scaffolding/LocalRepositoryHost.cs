namespace Armada.Core.Services.Scaffolding
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Creates bare repositories under a directory on the Admiral, one folder per account. Visibility is recorded only: the
    /// directory's permissions decide who reads it.
    /// </summary>
    public sealed class LocalRepositoryHost : IRepositoryHost
    {
        private readonly string _Root;
        private readonly IHostCommandExecutor _Commands;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="root">Directory the repositories go under.</param>
        /// <param name="commands">Runs git.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public LocalRepositoryHost(string root, IHostCommandExecutor commands)
        {
            if (String.IsNullOrWhiteSpace(root)) throw new ArgumentNullException(nameof(root));
            _Root = Path.GetFullPath(root);
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        /// <inheritdoc />
        public string Name => "Local";

        /// <inheritdoc />
        public string RemoteOf(string account, string name)
        {
            return Path.Combine(_Root, account, name + ".git");
        }

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string account, string name, CancellationToken token = default)
        {
            return Task.FromResult(Directory.Exists(RemoteOf(account, name)));
        }

        /// <inheritdoc />
        public async Task<RepositoryHostRepository> CreateAsync(string account, string name, RepositoryVisibilityEnum visibility, string? description, CancellationToken token = default)
        {
            string path = RemoteOf(account, name);
            if (Directory.Exists(path)) throw new InvalidOperationException("A repository already exists at " + path + ".");
            Directory.CreateDirectory(path);
            HostCommandResult result = await _Commands.RunAsync(new HostCommandRequest { Executable = "git", Arguments = new List<string> { "init", "--bare", "--quiet" }, WorkingDirectory = path, TimeoutMs = 60000 }, token).ConfigureAwait(false);
            if (!result.Success) throw new InvalidOperationException("git init --bare failed: " + result.StandardError.Trim());
            if (!String.IsNullOrWhiteSpace(description)) await File.WriteAllTextAsync(Path.Combine(path, "description"), description.Trim() + Environment.NewLine, token).ConfigureAwait(false);
            return new RepositoryHostRepository { RemoteUrl = path };
        }

        /// <inheritdoc />
        public Dictionary<string, string> PushEnvironment()
        {
            return new Dictionary<string, string>();
        }
    }
}
