namespace Armada.Core.Services.Releases
{
    using System;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;

    /// <summary>
    /// The Harbor's side of a registry probe: it reads the key on its own host, asks the registry, and answers without the key.
    /// </summary>
    public sealed class HarborRegistryProbeHandler : IDisposable
    {
        private readonly ISecretProvider _Secrets;
        private readonly RegistryHttp _Http;
        private readonly RegistryProbe _Probe;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="secrets">The secrets this Harbor reads.</param>
        /// <param name="settings">Settings of the requests.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public HarborRegistryProbeHandler(ISecretProvider secrets, ArmadaSettings settings)
        {
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            ArgumentNullException.ThrowIfNull(settings);
            _Http = new RegistryHttp(settings);
            _Probe = new RegistryProbe(settings, _Http);
        }

        /// <summary>
        /// Ask the registry.
        /// </summary>
        /// <param name="request">What to ask.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer, without the key.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public async Task<HarborRegistryProbeResult> HandleAsync(HarborRegistryProbeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.Secret == null || !_Secrets.Handles(request.Secret)) return Refuse(request, "The key is not one this Harbor reads.");
            if (RegistryHttp.FolderOf(request.Url) != null) return Refuse(request, "A folder is asked without a key.");
            string runId = "probe-" + request.RequestId;
            SecretResolution key = await _Secrets.ResolveAsync(request.Secret, new SecretResolutionContext { TenantId = request.TenantId, RunId = runId }, token).ConfigureAwait(false);
            if (!key.IsAvailable || key.Value == null) return Refuse(request, key.Message ?? "The key could not be read.");
            try
            {
                if (key.Value.Trim().Length < DeliveredSecretForms.MinLength) return Refuse(request, "The key is too short to be kept out of an answer, so it is not used.");
                DeliveredSecrets.Register(runId, key.Value, request.Secret?.SecretId);
                PackageRegistry registry = new PackageRegistry { Id = request.RegistryId, TenantId = request.TenantId, Kind = request.Kind, Url = request.Url };
                RegistryProbeResult result = await _Probe.CheckAsync(registry, request.Package, request.Version, key.Value, token).ConfigureAwait(false);
                // The answer holds text of the registry, and a registry can repeat what it was sent.
                DeliveredSecrets.Redact(JsonSerializer.Serialize(result), out bool repeated);
                return repeated ? Refuse(request, "The registry repeated the key in its answer, so the answer was not passed on.") : new HarborRegistryProbeResult { RequestId = request.RequestId, Result = result };
            }
            finally
            {
                DeliveredSecrets.EndRun(runId);
                await _Secrets.ReleaseAsync(key, CancellationToken.None).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Http.Dispose();
        }

        private static HarborRegistryProbeResult Refuse(HarborRegistryProbeRequest request, string message)
        {
            return new HarborRegistryProbeResult { RequestId = request.RequestId, Error = message };
        }
    }
}
