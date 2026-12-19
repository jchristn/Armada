namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The wakes of employees for what is written in the channels they listen to. It asks the wake scheduler for one wake when a
    /// channel went quiet, so a burst is one wake, and it hands that wake the messages when it starts. Until then they wait in
    /// the database, and each is given to one wake only. The scheduler alone calls it, under its lease.
    /// </summary>
    public sealed class ChatWakes
    {
        /// <summary>
        /// How long a channel must be quiet before its employee is woken.
        /// </summary>
        public static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(10);

        /// <summary>
        /// The longest a message waits for the channel to go quiet.
        /// </summary>
        public static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(60);

        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public ChatWakes(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Write a waiting wake for each channel that went quiet and has none open.
        /// </summary>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes written.</returns>
        public async Task<List<Wake>> AddDueAsync(DateTime nowUtc, CancellationToken token = default)
        {
            List<Wake> added = new List<Wake>();
            foreach (ChatHeard heard in await _Database.ChatEvents.EnumerateHeardAsync(token).ConfigureAwait(false))
            {
                if (nowUtc - heard.LastUtc < QuietPeriod && nowUtc - heard.FirstUtc < MaxWait) continue;
                ChatLink? link = await ReadAsync(heard.TenantId, heard.LinkId, token).ConfigureAwait(false);
                if (link == null)
                {
                    await _Database.ChatEvents.DropHeardAsync(heard.LinkId, "Nobody listens in the channel any more.", nowUtc, token).ConfigureAwait(false);
                    continue;
                }

                Wake wake = new Wake
                {
                    TenantId = link.TenantId,
                    EmployeeId = link.EmployeeId!,
                    State = WakeStateEnum.Waiting,
                    Source = WakeSourceEnum.Chat,
                    SourceReference = link.Id,
                    Note = "New messages in the chat channel " + (link.ChannelName ?? link.ChannelId),
                    DueUtc = nowUtc,
                    AskedUtc = heard.FirstUtc,
                    RequestedByUserId = link.CreatedByUserId,
                    CreatedUtc = nowUtc,
                    LastUpdateUtc = nowUtc
                };
                if (await _Database.Wakes.TryAddListeningAsync(wake, token).ConfigureAwait(false)) added.Add(wake);
            }

            return added;
        }

        /// <summary>
        /// Whether a wake still has an employee that listens there.
        /// </summary>
        /// <param name="wake">The wake.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the link was deleted, turned off or given to another employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the wake is null.</exception>
        public async Task<bool> IsCurrentAsync(Wake wake, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            ChatLink? link = await ReadAsync(wake.TenantId, wake.SourceReference, token).ConfigureAwait(false);
            return link != null && String.Equals(link.EmployeeId, wake.EmployeeId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Give a wake the unread messages of its channel and write them out for its employee. Called again for the same wake, as
        /// after a restart, it gives those it has and any that came since.
        /// </summary>
        /// <param name="wake">The wake, about to start.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The prompt, or null when there is nothing to read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the wake is null.</exception>
        public async Task<string?> TakeAsync(Wake wake, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(wake);
            ChatLink? link = await ReadAsync(wake.TenantId, wake.SourceReference, token).ConfigureAwait(false);
            if (link == null || !String.Equals(link.EmployeeId, wake.EmployeeId, StringComparison.Ordinal)) return null;
            await _Database.ChatEvents.TakeHeardAsync(link.Id, wake.Id, nowUtc, token).ConfigureAwait(false);
            List<ChatEvent> messages = await _Database.ChatEvents.EnumerateByWakeAsync(wake.Id, ChatWakePrompt.MaxMessages, token).ConfigureAwait(false);
            if (messages.Count == 0) return null;
            long total = await _Database.ChatEvents.CountByWakeAsync(wake.Id, token).ConfigureAwait(false);
            ChatConnection? connection = await _Database.ChatConnections.ReadAsync(link.ConnectionId, token).ConfigureAwait(false);
            if (connection != null) ChatTelemetry.Woke(connection.Provider);
            return ChatWakePrompt.Build(wake, link.ChannelName ?? link.ChannelId, messages, total);
        }

        // The link, when it is an office whose executive can still be woken.
        private async Task<ChatLink?> ReadAsync(string tenantId, string? linkId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(linkId)) return null;
            ChatLink? link = await _Database.ChatLinks.ReadAsync(tenantId, linkId, token).ConfigureAwait(false);
            if (link == null || !link.Enabled || link.Kind != ChatLinkKindEnum.Office || String.IsNullOrEmpty(link.EmployeeId)) return null;
            Employee? employee = await _Database.Employees.ReadAsync(tenantId, link.EmployeeId, token).ConfigureAwait(false);
            return employee == null || employee.Status == EmployeeStatusEnum.Retired || RemoteWakeRule.Refusal(employee) != null ? null : link;
        }
    }
}
