namespace Armada.Core.Services.Secrets
{
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// Telemetry of secret delivery on the Armada meter (AG-8.28): <c>armada.vault.deliveries.total</c> by mode and run kind,
    /// <c>armada.vault.withheld.total</c> by reason and run kind, and <c>armada.vault.grants.total</c> by act. No secret, grant or
    /// run becomes a label, and nothing here ever holds a value.
    /// </summary>
    public static class SecretDeliveryTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Deliveries = _Meter.CreateCounter<long>("armada.vault.deliveries.total", null, "Secrets handed to runs by mode and run kind");
        private static readonly Counter<long> _Withheld = _Meter.CreateCounter<long>("armada.vault.withheld.total", null, "Granted secrets a run was not handed, by reason and run kind");
        private static readonly Counter<long> _Grants = _Meter.CreateCounter<long>("armada.vault.grants.total", null, "Secret grants by act: granted, passed_down or revoked");

        /// <summary>
        /// Count a delivery.
        /// </summary>
        /// <param name="mode">How it was delivered.</param>
        /// <param name="kind">To what.</param>
        public static void RecordDelivery(SecretDeliveryModeEnum mode, SecretRunKindEnum kind)
        {
            _Deliveries.Add(1, new KeyValuePair<string, object?>("mode", mode.ToString()), new KeyValuePair<string, object?>("run_kind", kind.ToString()));
        }

        /// <summary>
        /// Count a secret that stayed away.
        /// </summary>
        /// <param name="reason">Why.</param>
        /// <param name="kind">From what.</param>
        public static void RecordWithheld(SecretWithheldEnum reason, SecretRunKindEnum kind)
        {
            _Withheld.Add(1, new KeyValuePair<string, object?>("reason", reason.ToString()), new KeyValuePair<string, object?>("run_kind", kind.ToString()));
        }

        /// <summary>
        /// Count an act on a grant.
        /// </summary>
        /// <param name="act">granted, passed_down or revoked.</param>
        public static void RecordGrant(string act)
        {
            _Grants.Add(1, new KeyValuePair<string, object?>("act", act));
        }
    }
}
