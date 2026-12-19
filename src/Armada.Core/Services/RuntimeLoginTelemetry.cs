namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Runtime login telemetry on the Armada meter (ML-6.6): the <c>armada_runtime_logins</c> gauge by runtime and status,
    /// <c>armada_runtime_login_verifications_total</c> by runtime and result, and <c>armada_login_cooldowns_total</c> by
    /// runtime. Labels are bounded enum names; login ids, names, account emails, organizations and directories never
    /// become labels. Best effort: a failing exporter never affects a login operation. Thread safe.
    /// </summary>
    public static class RuntimeLoginTelemetry
    {
        #region Private-Members

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Verifications = _Meter.CreateCounter<long>("armada.runtime_login.verifications", null, "Runtime login verifications by result");
        private static readonly Counter<long> _Cooldowns = _Meter.CreateCounter<long>("armada.login.cooldowns", null, "Usage-limit cooldowns applied to every captain on a runtime login");
        private static readonly object _Lock = new object();
        private static Dictionary<string, long> _Counts = new Dictionary<string, long>(StringComparer.Ordinal);
        private static readonly ObservableGauge<long> _Logins = _Meter.CreateObservableGauge<long>("armada.runtime_logins", Observe, null, "Runtime logins by runtime and status");

        #endregion

        #region Public-Methods

        /// <summary>
        /// Publish the current login population for the <c>armada_runtime_logins</c> gauge. Inactive logins count under the
        /// status <c>Inactive</c>.
        /// </summary>
        /// <param name="logins">Every login, across tenants.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logins"/> is null.</exception>
        public static void Publish(IEnumerable<RuntimeLogin> logins)
        {
            ArgumentNullException.ThrowIfNull(logins);
            Dictionary<string, long> counts = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (RuntimeLogin login in logins.Where(l => l != null))
            {
                string key = login.Runtime + "|" + (login.Active ? login.Status.ToString() : "Inactive");
                counts[key] = counts.TryGetValue(key, out long current) ? current + 1 : 1;
            }
            lock (_Lock) _Counts = counts;
        }

        /// <summary>
        /// Count one verification by its result (the observed status, or Error when the probe failed).
        /// </summary>
        /// <param name="runtime">Login runtime.</param>
        /// <param name="result">Observed status name, or Error.</param>
        public static void Verification(AgentRuntimeEnum runtime, string result)
        {
            try { _Verifications.Add(1, new KeyValuePair<string, object?>("runtime", TelemetryLabel.Name(runtime)), new KeyValuePair<string, object?>("result", CaptainSelectionTelemetry.Label(result))); }
            catch (Exception) { }
        }

        /// <summary>
        /// Count one usage-limit cooldown applied to a login's captains.
        /// </summary>
        /// <param name="runtime">Login runtime.</param>
        /// <param name="captains">Sibling captains held, used only as the measurement value.</param>
        public static void Cooldown(AgentRuntimeEnum runtime, int captains = 1)
        {
            try { _Cooldowns.Add(1, new KeyValuePair<string, object?>("runtime", TelemetryLabel.Name(runtime)), new KeyValuePair<string, object?>("captains", captains > 1 ? "Shared" : "Single")); }
            catch (Exception) { }
        }

        /// <summary>
        /// Snapshot of the published gauge, keyed by runtime and status joined with a vertical bar. For tests and
        /// diagnostics.
        /// </summary>
        /// <returns>A copy of the counts.</returns>
        public static Dictionary<string, long> Snapshot()
        {
            lock (_Lock) return new Dictionary<string, long>(_Counts, StringComparer.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static IEnumerable<Measurement<long>> Observe()
        {
            Dictionary<string, long> snapshot;
            lock (_Lock) snapshot = _Counts;
            List<Measurement<long>> measurements = new List<Measurement<long>>();
            foreach (KeyValuePair<string, long> pair in snapshot)
            {
                string[] parts = pair.Key.Split('|');
                measurements.Add(new Measurement<long>(pair.Value,
                    new KeyValuePair<string, object?>("runtime", parts[0]),
                    new KeyValuePair<string, object?>("status", parts.Length > 1 ? parts[1] : "Unknown")));
            }
            return measurements;
        }

        #endregion
    }
}
