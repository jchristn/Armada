namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Metrics and spans of the vault (AG-8.34). They carry names and states, never a value. Thread safe.
    /// </summary>
    internal static class VaultTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly ActivitySource _Source = new ActivitySource(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Resolutions = _Meter.CreateCounter<long>("armada.vault.resolutions.total", null, "Secret references resolved or checked, by provider and outcome");
        private static readonly string[] _Windows = { "expired", "3d", "7d", "30d", "later" };
        private static volatile IReadOnlyDictionary<string, int>? _Expiring = null;

        static VaultTelemetry()
        {
            _Meter.CreateObservableGauge<int>("armada.vault.secrets.expiring", Expiring, null, "Secrets close to their expiry or past it, by stage");
        }

        /// <summary>
        /// Run one resolution inside a span and count how it ended.
        /// </summary>
        internal static async Task<SecretResolution> TrackAsync(string operation, SecretReference reference, Func<Task<SecretResolution>> resolve)
        {
            using (Activity? activity = _Source.StartActivity("vault." + operation))
            {
                activity?.SetTag("secret.name", reference.Name ?? reference.SecretId);
                activity?.SetTag("secret.provider", reference.Provider.ToString());
                SecretResolution resolution = await resolve().ConfigureAwait(false);
                activity?.SetTag("secret.state", resolution.State.ToString());
                if (!resolution.IsAvailable) activity?.SetStatus(ActivityStatusCode.Error, resolution.State.ToString());
                _Resolutions.Add(1, new TagList { { "operation", TelemetryLabel.Known(operation, "check", "resolve") }, { "provider", TelemetryLabel.Of<SecretProviderEnum>(reference.Provider) }, { "outcome", TelemetryLabel.Of<SecretResolutionStateEnum>(resolution.State) } });
                return resolution;
            }
        }

        /// <summary>
        /// The span of handing one run its secrets: names, never a value.
        /// </summary>
        internal static Activity? StartDelivery(SecretDeliveryPlan plan)
        {
            Activity? activity = plan.Deliveries.Count == 0 ? null : _Source.StartActivity("vault.deliver");
            activity?.SetTag("secret.names", String.Join(",", plan.Deliveries.Select(d => d.SecretName).Distinct(StringComparer.Ordinal)));
            activity?.SetTag("run.id", plan.Run.RunId);
            activity?.SetTag("run.kind", plan.Run.Kind.ToString());
            activity?.SetTag("harbor.id", plan.Run.HarborId);
            return activity;
        }

        /// <summary>
        /// Count the secrets close to their expiry, for the gauge. Called on the health tick.
        /// </summary>
        internal static async Task PublishExpiryAsync(DatabaseDriver database, DateTime nowUtc, CancellationToken token)
        {
            // A quarter of a life of a year is the widest usual notice. A secret that lives longer shows in the gauge from here on.
            List<Secret> near = await database.VaultSecrets.EnumerateExpiringAsync(nowUtc.AddDays(92), token).ConfigureAwait(false);
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Secret secret in near)
            {
                string key = TelemetryLabel.Name(SecretExpiry.StageOf(secret, nowUtc)) + "|" + Window(secret.ExpiresUtc, nowUtc);
                counts[key] = counts.GetValueOrDefault(key) + 1;
            }

            _Expiring = counts;
        }

        private static string Window(DateTime? expiresUtc, DateTime nowUtc)
        {
            if (!expiresUtc.HasValue) return "later";
            double days = (expiresUtc.Value - nowUtc).TotalDays;
            return days <= 0 ? "expired" : days <= 3 ? "3d" : days <= 7 ? "7d" : days <= 30 ? "30d" : "later";
        }

        private static IEnumerable<Measurement<int>> Expiring()
        {
            IReadOnlyDictionary<string, int>? counts = _Expiring;
            if (counts == null) yield break;
            foreach (SecretExpiryStageEnum stage in new[] { SecretExpiryStageEnum.Notice, SecretExpiryStageEnum.Urgent, SecretExpiryStageEnum.Expired })
                foreach (string window in _Windows)
                    yield return new Measurement<int>(counts.GetValueOrDefault(TelemetryLabel.Name(stage) + "|" + window), new KeyValuePair<string, object?>("stage", TelemetryLabel.Name(stage)), new KeyValuePair<string, object?>("window", window));
        }
    }
}
