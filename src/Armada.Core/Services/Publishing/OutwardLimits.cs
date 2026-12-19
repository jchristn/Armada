namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// The two limits of a PostOutward item (AG-8.18): its rate per channel, and whether the run has read text from outside.
    /// </summary>
    internal sealed class OutwardLimits
    {
        private readonly DatabaseDriver _Database;

        internal OutwardLimits(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        internal async Task<bool> IsWithinRateAsync(AuthorityActor actor, AuthorityItem item, AuthorityDemand demand, CancellationToken token)
        {
            if (!item.RatePerHour.HasValue) return true;
            if (!demand.Subjects.TryGetValue(AuthorityScopeKindEnum.Channel, out List<string>? channels)) return false;
            if (channels[0].StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal))
                return await _Database.ChatPosts.CountByEmployeeSinceAsync(channels[0], actor.Employee!.Id, DateTime.UtcNow.AddHours(-1), token).ConfigureAwait(false) < item.RatePerHour.Value;
            return await _Database.OutwardPosts.CountSinceAsync(actor.TenantId, channels[0], actor.Employee!.Id, DateTime.UtcNow.AddHours(-1), token).ConfigureAwait(false) < item.RatePerHour.Value;
        }

        // A mission is judged by what it was given and what its tools answered. A conversation keeps what it read, so one such
        // event marks every later turn. Work a peer or a trigger started is written by strangers from its first line.
        internal async Task<bool> HasReadUntrustedAsync(AuthorityActor actor, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(actor.LineageId))
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(actor.LineageId, token).ConfigureAwait(false);
                if (lineage?.RootKind == LineageRootKindEnum.Peer || lineage?.RootKind == LineageRootKindEnum.Trigger) return true;
            }

            if (!String.IsNullOrEmpty(actor.MissionId))
            {
                EnumerationQuery query = new EnumerationQuery(1) { MissionId = actor.MissionId, EventType = UntrustedInputRecorder.EventType };
                if ((await _Database.Events.EnumerateAsync(actor.TenantId, query, token).ConfigureAwait(false)).TotalRecords > 0) return true;
            }

            if (String.IsNullOrEmpty(actor.ConversationId)) return false;
            return (await _Database.Events.EnumerateByEntityAsync(actor.TenantId, UntrustedInputRecorder.ConversationEntity, actor.ConversationId, 1, token).ConfigureAwait(false)).Count > 0;
        }
    }
}
