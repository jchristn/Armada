namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads the values of one run, once each, registers them with the redactor and remembers what could not be read and which
    /// leases to give back. Not thread safe; one run builds its material alone.
    /// </summary>
    internal sealed class SecretReading
    {
        private readonly ISecretProvider? _Provider;
        private readonly string _TenantId;
        private readonly string _RunId;
        private readonly Dictionary<string, string> _Values = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<SecretResolution> _Resolved = new List<SecretResolution>();

        internal SecretReading(ISecretProvider? provider, string tenantId, string runId)
        {
            _Provider = provider;
            _TenantId = tenantId;
            _RunId = runId;
        }

        internal List<SecretWithheld> Failed { get; } = new List<SecretWithheld>();

        // A value that was sent with the launch.
        internal string? Accept(SecretDelivery delivery, string value)
        {
            if (value.Trim().Length < DeliveredSecretForms.MinLength) return Fail(delivery, "The value has fewer than " + DeliveredSecretForms.MinLength + " characters, which cannot be removed from output safely.");
            DeliveredSecrets.Register(_RunId, value, delivery.Reference.SecretId);
            return value;
        }

        internal async Task<string?> ReadAsync(SecretDelivery delivery, CancellationToken token)
        {
            // A tool server can name one secret for several variables; a lease is taken once.
            if (_Values.TryGetValue(delivery.GrantId, out string? known)) return known;
            if (_Provider == null || !_Provider.Handles(delivery.Reference)) return Fail(delivery, "This host cannot read " + delivery.Reference + ".");
            SecretResolution resolution = await _Provider.ResolveAsync(delivery.Reference, new SecretResolutionContext { TenantId = _TenantId, RunId = _RunId }, token).ConfigureAwait(false);
            if (resolution.IsAvailable) _Resolved.Add(resolution);
            if (!resolution.IsAvailable || resolution.Value == null) return Fail(delivery, resolution.Message ?? "The value could not be read.");
            string? value = Accept(delivery, resolution.Value);
            if (value != null) _Values[delivery.GrantId] = value;
            return value;
        }

        internal async Task EndAsync()
        {
            foreach (SecretResolution resolution in _Resolved)
            {
                try
                {
                    if (_Provider != null) await _Provider.ReleaseAsync(resolution, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is System.IO.IOException || ex is InvalidOperationException || ex is System.Net.Http.HttpRequestException || ex is OperationCanceledException)
                {
                    // A lease that cannot be given back ends by itself.
                }
            }

            _Resolved.Clear();
            _Values.Clear();
            DeliveredSecrets.EndRun(_RunId);
        }

        private string? Fail(SecretDelivery delivery, string message)
        {
            Failed.Add(new SecretWithheld { GrantId = delivery.GrantId, SecretId = delivery.Reference.SecretId ?? "", SecretName = delivery.SecretName, Reason = SecretWithheldEnum.Unavailable, Message = DeliveredSecrets.Redact(message) });
            return null;
        }
    }
}
