namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Security;

    /// <summary>
    /// A stand-in for the operating system's credential store. Tests never touch the real one.
    /// </summary>
    public sealed class MemoryCredentialStore : ICredentialStore
    {
        /// <inheritdoc />
        public string Name
        {
            get { return "memory"; }
        }

        /// <inheritdoc />
        public bool IsAvailable
        {
            get { return true; }
        }

        /// <summary>
        /// Whether the store refuses to write, as a locked keychain does.
        /// </summary>
        public bool RefusesWrites { get; set; } = false;

        /// <summary>
        /// What the store holds.
        /// </summary>
        public ConcurrentDictionary<string, string> Values { get; } = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <inheritdoc />
        public Task<string?> GetAsync(string key, CancellationToken token = default)
        {
            return Task.FromResult(Values.TryGetValue(key, out string? value) ? value : null);
        }

        /// <inheritdoc />
        public Task<bool> SetAsync(string key, string secret, CancellationToken token = default)
        {
            if (RefusesWrites) return Task.FromResult(false);
            Values[key] = secret;
            return Task.FromResult(true);
        }

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken token = default)
        {
            Values.TryRemove(key, out string? _);
            return Task.CompletedTask;
        }
    }
}
