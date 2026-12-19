namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// A desk that records what wakes raise, update, withdraw and tell, and answers an item when a test says so.
    /// </summary>
    public sealed class RecordingWakeDesk : IWakeDesk
    {
        /// <summary>
        /// Items raised, by id.
        /// </summary>
        public List<string> Raised { get; } = new List<string>();

        /// <summary>
        /// Items updated in place.
        /// </summary>
        public List<string> Updated { get; } = new List<string>();

        /// <summary>
        /// Items withdrawn.
        /// </summary>
        public List<string> Withdrawn { get; } = new List<string>();

        /// <summary>
        /// Items a person answered.
        /// </summary>
        public HashSet<string> Answered { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// What the owners of orders were told.
        /// </summary>
        public List<string> Told { get; } = new List<string>();

        /// <summary>
        /// What arrived since the last wake, as the desk would give it.
        /// </summary>
        public string? Digest { get; set; } = null;

        /// <inheritdoc />
        public Task<string> RaiseAttentionAsync(StandingOrder order, Wake wake, CancellationToken token = default)
        {
            string id = "itm_" + wake.Id;
            Raised.Add(id);
            return Task.FromResult(id);
        }

        /// <inheritdoc />
        public Task UpdateAttentionAsync(string itemId, StandingOrder order, Wake wake, CancellationToken token = default)
        {
            Updated.Add(itemId);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task WithdrawAttentionAsync(string itemId, StandingOrder order, CancellationToken token = default)
        {
            Withdrawn.Add(itemId);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<bool> IsAnsweredAsync(string itemId, StandingOrder order, CancellationToken token = default)
        {
            return Task.FromResult(Answered.Contains(itemId));
        }

        /// <inheritdoc />
        public Task TellOwnerAsync(StandingOrder order, string text, CancellationToken token = default)
        {
            Told.Add(order.Id + ": " + text);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<string?> ReadSinceAsync(Employee employee, DateTime? sinceUtc, CancellationToken token = default)
        {
            return Task.FromResult(Digest);
        }
    }
}
