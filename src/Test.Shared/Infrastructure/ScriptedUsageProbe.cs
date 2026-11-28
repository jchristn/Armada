namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>Usage probe that answers from a script and records the host context of every call. Thread safe.</summary>
    public sealed class ScriptedUsageProbe : IUsageProbe
    {
        /// <summary>Answers a capture for a host context.</summary>
        public Func<UsageProbeHost, UsageProbeResult> Next { get; set; } = host => UsageProbeResult.Failed("NotScripted");

        /// <summary>Host contexts seen, in order.</summary>
        public List<UsageProbeHost> Hosts
        {
            get { lock (_Lock) return new List<UsageProbeHost>(_Hosts); }
        }

        private readonly object _Lock = new object();
        private readonly List<UsageProbeHost> _Hosts = new List<UsageProbeHost>();

        /// <inheritdoc />
        public Task<UsageProbeResult> CaptureAsync(UsageProbeHost host, CancellationToken token = default)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            lock (_Lock) _Hosts.Add(host);
            return Task.FromResult(Next(host));
        }
    }
}
