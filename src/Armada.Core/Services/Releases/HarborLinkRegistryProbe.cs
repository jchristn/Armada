namespace Armada.Core.Services.Releases
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;

    /// <summary>
    /// Asks over the link of a connected Harbor.
    /// </summary>
    public sealed class HarborLinkRegistryProbe : IHarborRegistryProbe
    {
        private const int _TimeoutMs = 150000;
        private readonly HarborConnectionManager _Harbors;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harbors">Connected Harbors.</param>
        /// <exception cref="ArgumentNullException">harbors is null.</exception>
        public HarborLinkRegistryProbe(HarborConnectionManager harbors)
        {
            _Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
        }

        /// <inheritdoc />
        public async Task<HarborRegistryProbeResult> ProbeAsync(string harborId, HarborRegistryProbeRequest request, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            ArgumentNullException.ThrowIfNull(request);
            if (!_Harbors.IsConnected(harborId)) return new HarborRegistryProbeResult { Error = "Harbor " + harborId + " holds the key and is not connected." };
            if (!_Harbors.Supports(harborId, HarborCapabilityFlags.RegistryProbe)) return new HarborRegistryProbeResult { Error = "Harbor " + _Harbors.Describe(harborId) + " holds the key and cannot ask a registry. Update it." };
            try
            {
                return await _Harbors.SendRegistryProbeAsync(harborId, request, _TimeoutMs, token).ConfigureAwait(false)
                    ?? new HarborRegistryProbeResult { Error = "Harbor " + _Harbors.Describe(harborId) + " did not answer in time." };
            }
            catch (InvalidOperationException ex)
            {
                return new HarborRegistryProbeResult { Error = ex.Message };
            }
        }
    }
}
