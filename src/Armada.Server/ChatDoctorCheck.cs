namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Releases;
    using Armada.Server.Responses;

    /// <summary>
    /// The doctor's lines on chat (AG-16.19): connections that are down or lack a permission, client secrets that run out, and links
    /// whose channel is gone. Without a connection there is no line.
    /// </summary>
    internal sealed class ChatDoctorCheck
    {
        /// <summary>
        /// A connection that is still connecting after this is down.
        /// </summary>
        internal static readonly TimeSpan ConnectsWithin = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Most channels one run asks about, so that the doctor stays quick and within the limits of the services.
        /// </summary>
        internal const int MaxChannels = 25;

        private static readonly TimeSpan _AskFor = TimeSpan.FromSeconds(15);
        private static readonly string[] _Gone = new[] { "not_found", "archived", "not_in_channel" };
        private readonly DatabaseDriver _Database;
        private readonly ChatLinkService _Links;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="links">Links, which ask the services.</param>
        public ChatDoctorCheck(DatabaseDriver database, ChatLinkService links)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Links = links ?? throw new ArgumentNullException(nameof(links));
        }

        /// <summary>
        /// Run the checks.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant of an Admiral that is not hosted.</param>
        /// <param name="nowUtc">Now, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lines.</returns>
        public async Task<List<DoctorCheckResult>> InspectAsync(string? tenantId, DateTime nowUtc, CancellationToken token = default)
        {
            List<DoctorCheckResult> results = new List<DoctorCheckResult>();
            List<ChatConnection> on = (await _Database.ChatConnections.EnumerateEnabledAsync(token).ConfigureAwait(false)).Where(c => tenantId == null || c.TenantId == tenantId).ToList();
            if (on.Count == 0) return results;

            List<string> down = new List<string>();
            foreach (ChatConnection connection in on)
            {
                if (connection.State == ChatConnectionStateEnum.Failed) down.Add(Name(connection) + " is down" + (connection.LastErrorCode == null ? "" : " (" + connection.LastErrorCode + ")") + ": " + (connection.LastError ?? "no reason was stored."));
                else if (connection.State != ChatConnectionStateEnum.Connected && nowUtc - connection.LastUpdateUtc > ConnectsWithin) down.Add(Name(connection) + " has not connected since " + connection.LastUpdateUtc.ToString("u") + ". Check that an Admiral of this installation runs.");
                if (connection.MissingPermissions.Count > 0) down.Add(Name(connection) + " lacks the permission " + String.Join("; ", connection.MissingPermissions.Select(p => p.Permission + ": " + p.Effect)));
            }

            results.Add(Line(DoctorCheckNames.ChatConnections, down, on.Count + (on.Count == 1 ? " chat connection works." : " chat connections work.")));
            await AddSecretsAsync(results, on, nowUtc, token).ConfigureAwait(false);
            await AddChannelsAsync(results, on, token).ConfigureAwait(false);
            return results;
        }

        // Needs You asks a person for the new secret. The doctor says the same from the same dates.
        private async Task AddSecretsAsync(List<DoctorCheckResult> results, List<ChatConnection> on, DateTime nowUtc, CancellationToken token)
        {
            List<string> lines = new List<string>();
            RegistryKeyReader reader = new RegistryKeyReader(_Database);
            foreach (string tenant in on.Where(c => c.Provider == ChatProviderEnum.Teams).Select(c => c.TenantId).Distinct(StringComparer.Ordinal))
            {
                foreach (RegistryKeyStatus key in (await reader.KeysNeedingAttentionAsync(tenant, token).ConfigureAwait(false)).Where(k => k.ChatConnectionId != null && k.ExpiresUtc != null))
                    lines.Add("The client secret of the Teams connection " + key.SecretName + (key.ExpiresUtc <= nowUtc ? " ran out on " : " runs out on ") + key.ExpiresUtc!.Value.ToString("yyyy-MM-dd") + ". Make a new one in Microsoft Entra ID and enter it in the connection.");
            }

            if (lines.Count > 0) results.Add(Line(DoctorCheckNames.ChatSecrets, lines, ""));
        }

        private async Task AddChannelsAsync(List<DoctorCheckResult> results, List<ChatConnection> on, CancellationToken token)
        {
            List<string> lines = new List<string>();
            int asked = 0;
            int left = 0;
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(_AskFor);
            foreach (ChatConnection connection in on.Where(c => c.State == ChatConnectionStateEnum.Connected))
            {
                EnumerationResult<ChatLink> links = await _Database.ChatLinks.EnumerateAsync(new EnumerationQuery { MaxResults = CollectionLimits.MaxPageSize }, connection.TenantId, connection.Id, null, token).ConfigureAwait(false);
                foreach (ChatLink link in links.Objects.Where(l => l.Enabled && l.ChannelId != ChatLink.Direct))
                {
                    if (asked >= MaxChannels || limit.IsCancellationRequested)
                    {
                        left++;
                        continue;
                    }

                    asked++;
                    try
                    {
                        ChatChannelCheck check = await _Links.InspectAsync(connection, link, limit.Token).ConfigureAwait(false);
                        if (check.Code != null && _Gone.Contains(check.Code)) lines.Add("The link to " + (link.ChannelName ?? link.ChannelId) + " on " + Name(connection) + ": " + check.Message);
                    }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested)
                    {
                        left++;
                    }
                }
            }

            if (left > 0) lines.Add(left + (left == 1 ? " linked channel was" : " linked channels were") + " not checked in this run, which asks about at most " + MaxChannels + ".");
            if (lines.Count > 0) results.Add(Line(DoctorCheckNames.ChatChannels, lines, ""));
        }

        private static string Name(ChatConnection connection)
        {
            return "the " + connection.Provider + " connection " + connection.Name;
        }

        private static DoctorCheckResult Line(string name, List<string> problems, string fine)
        {
            string text = String.Join(" ", problems.Select(p => Char.ToUpperInvariant(p[0]) + p.Substring(1)));
            return new DoctorCheckResult { Name = name, Status = problems.Count == 0 ? DoctorCheckStatusEnum.Pass : DoctorCheckStatusEnum.Warn, Message = problems.Count == 0 ? fine : text };
        }
    }
}
