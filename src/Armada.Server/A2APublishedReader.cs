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
    using Armada.Core.Settings;

    /// <summary>
    /// Reads where this Admiral can be reached over A2A and which Agent Cards it publishes.
    /// </summary>
    internal sealed class A2APublishedReader
    {
        private const int _MaxCards = 100;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly RemoteTunnelManager _Tunnel;

        internal A2APublishedReader(DatabaseDriver database, ArmadaSettings settings, RemoteTunnelManager tunnel)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Tunnel = tunnel ?? throw new ArgumentNullException(nameof(tunnel));
        }

        internal A2APublicAddress ReadAddress()
        {
            Uri? tunnel = null;
            if (_Settings.RemoteControl.Enabled) RemoteTunnelManager.TryNormalizeTunnelUrl(_Settings.RemoteControl.TunnelUrl, out tunnel, out string? _);
            return A2APublicAddressCheck.Compare(_Settings, tunnel, _Tunnel.ResolveInstanceId());
        }

        // At startup a person reads in the log that cards name an address nobody outside reaches.
        internal static void ReportAddress(ArmadaServerComponents components)
        {
            if (!components.Settings.A2A.Enabled || !components.Settings.RemoteControl.Enabled) return;
            A2APublicAddress address = new A2APublishedReader(components.Database, components.Settings, components.RemoteTunnel).ReadAddress();
            if (address.Mismatch) components.Logging.Warn("[A2A] " + address.Message);
            else components.Logging.Info("[A2A] " + address.Message);
        }

        internal async Task<RemoteTunnelA2APublished> ReadAsync(CancellationToken token)
        {
            RemoteTunnelA2APublished published = new RemoteTunnelA2APublished { Enabled = _Settings.A2A.Enabled, PublicBaseUrl = _Settings.A2A.PublicBaseUrl, AddressMismatch = ReadAddress().Mismatch };
            if (!published.Enabled) return published;
            List<Employee> exposed = (await _Database.Employees.EnumerateAsync(new ScopedEnumerationFilter(), null, token).ConfigureAwait(false))
                .Where(e => e.Status != EmployeeStatusEnum.Retired && e.Exposure != EmployeeExposureEnum.None && !String.IsNullOrEmpty(e.Handle)).ToList();
            List<Employee> open = exposed.Where(e => e.Exposure == EmployeeExposureEnum.Public).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            published.PublicCount = open.Count;
            published.TenantCount = exposed.Count - open.Count;
            published.Cards = open.Take(_MaxCards).Select(e => new RemoteTunnelA2ACard
            {
                Name = e.Name, Path = "/a2a/" + Uri.EscapeDataString(e.TenantId ?? Constants.DefaultTenantId) + "/" + Uri.EscapeDataString(e.Handle!)
            }).ToList();
            return published;
        }
    }
}
