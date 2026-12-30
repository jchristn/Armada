namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;

    /// <summary>
    /// The host of one process of a run, until it ends.
    /// </summary>
    internal sealed class SecretRunPlace : IDisposable
    {
        private readonly ConcurrentDictionary<string, SecretRunPlace> _Places;
        private readonly string _RunId;

        internal SecretRunPlace(ConcurrentDictionary<string, SecretRunPlace> places, string runId, string? harborId)
        {
            _Places = places;
            _RunId = runId;
            HarborId = harborId;
        }

        internal string? HarborId { get; }

        /// <inheritdoc />
        public void Dispose()
        {
            _Places.TryRemove(new KeyValuePair<string, SecretRunPlace>(_RunId, this));
        }
    }
}
