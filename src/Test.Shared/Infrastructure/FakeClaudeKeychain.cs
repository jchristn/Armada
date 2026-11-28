namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// In-memory stand-in for the macOS login Keychain. Never touches the real Keychain. Thread safe.
    /// </summary>
    public sealed class FakeClaudeKeychain : IClaudeKeychain
    {
        /// <summary>Items by service name.</summary>
        public ConcurrentDictionary<string, string> Items { get; } = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Number of writes made.</summary>
        public int Writes => Volatile.Read(ref _Writes);

        /// <summary>When true, reads throw an <see cref="IOException"/> as a locked Keychain does.</summary>
        public bool Locked { get; set; } = false;

        /// <summary>When true, writes throw an <see cref="InvalidOperationException"/>.</summary>
        public bool RejectWrites { get; set; } = false;

        private int _Writes = 0;

        /// <inheritdoc />
        public Task<string?> ReadAsync(string service, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            if (Locked) throw new IOException("Synthetic locked keychain.");
            return Task.FromResult(Items.TryGetValue(service, out string? value) ? value : null);
        }

        /// <inheritdoc />
        public Task WriteAsync(string service, string credential, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            if (RejectWrites) throw new InvalidOperationException("Synthetic keychain write rejection.");
            Items[service] = credential;
            Interlocked.Increment(ref _Writes);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task DeleteAsync(string service, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            if (Locked) throw new IOException("Synthetic locked keychain.");
            Items.TryRemove(service, out string? _);
            return Task.CompletedTask;
        }
    }
}
