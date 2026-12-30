namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A Harbor that notes which values it was told to watch for, or refuses.
    /// </summary>
    internal sealed class StubHarborSecretWatch : IHarborSecretWatch
    {
        /// <summary>What it answers: null, or why it does not watch.</summary>
        internal string? Refusal { get; set; } = null;

        /// <summary>What it was told, by Harbor.</summary>
        internal List<KeyValuePair<string, HarborSecret>> Told { get; } = new List<KeyValuePair<string, HarborSecret>>();

        /// <inheritdoc />
        public Task<string?> WatchAsync(string harborId, HarborSecret secret, CancellationToken token = default)
        {
            Told.Add(new KeyValuePair<string, HarborSecret>(harborId, secret));
            return Task.FromResult(Refusal);
        }
    }
}
