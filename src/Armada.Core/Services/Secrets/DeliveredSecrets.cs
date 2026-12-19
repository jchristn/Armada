namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using Armada.Core.Enums;

    /// <summary>
    /// The values this process handed to runs, so that none of them leaves it again (AG-8.7). <see cref="SecretRedactor"/> removes
    /// them before its patterns. A value is watched for from before the process that gets it starts until a day after its run
    /// ended, because a handoff, a retry or a late upload can still carry it. It is kept in memory and nowhere else. Thread safe.
    /// </summary>
    public static class DeliveredSecrets
    {
        #region Public-Members

        /// <summary>
        /// How long a value is watched for after its run ended.
        /// </summary>
        public static readonly TimeSpan KeptAfterRun = TimeSpan.FromHours(24);

        #endregion

        #region Private-Members

        private static readonly Regex _RunToken = new Regex(RunTokenService.ValuePrefix + "[0-9A-Za-z]{20,}", RegexOptions.CultureInvariant | RegexOptions.Compiled);
        private static readonly object _Lock = new object();
        private static readonly Dictionary<string, DeliveredSecretRun> _Runs = new Dictionary<string, DeliveredSecretRun>(StringComparer.Ordinal);
        private static DeliveredSecretSet _Set = DeliveredSecretSet.Empty;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Watch for a value. Call it before the value is handed to anything.
        /// </summary>
        /// <param name="runId">The run that gets it.</param>
        /// <param name="value">The value.</param>
        /// <param name="secretId">The secret it belongs to, so that a commit that holds it can be told by name, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when runId or value is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when the value is too short to be told apart from ordinary text.</exception>
        public static void Register(string runId, string value, string? secretId = null)
        {
            if (String.IsNullOrEmpty(runId)) throw new ArgumentNullException(nameof(runId));
            if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(value));
            if (value.Trim().Length < DeliveredSecretForms.MinLength) throw new ArgumentException("A secret has at least " + DeliveredSecretForms.MinLength + " characters.", nameof(value));
            IReadOnlyCollection<string> forms = DeliveredSecretForms.Of(value);
            lock (_Lock)
            {
                if (!_Runs.TryGetValue(runId, out DeliveredSecretRun? run))
                {
                    run = new DeliveredSecretRun();
                    _Runs[runId] = run;
                }

                run.EndedUtc = null;
                run.Forms.UnionWith(forms);
                if (secretId != null) (run.Values.TryGetValue(secretId, out HashSet<string>? values) ? values : run.Values[secretId] = new HashSet<string>(StringComparer.Ordinal)).Add(value);
                Rebuild(DateTime.UtcNow);
            }
        }

        /// <summary>
        /// Say that a run ended. Its values are watched for a while longer.
        /// </summary>
        /// <param name="runId">The run.</param>
        /// <param name="endedUtc">When, in UTC, or null for now.</param>
        public static void EndRun(string runId, DateTime? endedUtc = null)
        {
            if (String.IsNullOrEmpty(runId)) return;
            lock (_Lock)
            {
                if (_Runs.TryGetValue(runId, out DeliveredSecretRun? run)) run.EndedUtc = endedUtc ?? DateTime.UtcNow;
            }
        }

        /// <summary>
        /// The text without any delivered value.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="redacted">Whether anything was removed.</param>
        /// <param name="stream">Where the text goes, for the count.</param>
        /// <returns>The text.</returns>
        public static string Redact(string text, out bool redacted, RedactionStreamEnum stream = RedactionStreamEnum.Log)
        {
            string clean = Volatile.Read(ref _Set).Redact(text, out redacted);
            // A run's own token stands in its environment beside the granted secrets, so a run told to print that shows it too.
            if (clean != null && clean.Contains(RunTokenService.ValuePrefix, StringComparison.Ordinal))
            {
                string masked = _RunToken.Replace(clean, RunTokenService.ValuePrefix + "[REDACTED]");
                if (!String.Equals(masked, clean, StringComparison.Ordinal)) redacted = true;
                clean = masked;
            }

            if (redacted) SecretDeliveryTelemetry.RecordRedaction(stream);
            return clean!;
        }

        /// <summary>
        /// The text without any delivered value.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="stream">Where the text goes, for the count.</param>
        /// <returns>The text, or null when it was null.</returns>
        [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull(nameof(text))]
        public static string? Redact(string? text, RedactionStreamEnum stream = RedactionStreamEnum.Log)
        {
            return text == null ? null : Redact(text, out _, stream);
        }

        #endregion

        #region Internal-Methods

        internal static DeliveredSecretSet Current => Volatile.Read(ref _Set);

        /// <summary>
        /// The values of a secret that are still watched for, an earlier or leased one included.
        /// </summary>
        internal static HashSet<string> ValuesOf(string secretId)
        {
            lock (_Lock)
            {
                HashSet<string> values = new HashSet<string>(StringComparer.Ordinal);
                foreach (DeliveredSecretRun run in _Runs.Values)
                    if (run.Values.TryGetValue(secretId, out HashSet<string>? known)) values.UnionWith(known);
                return values;
            }
        }

        // Forgets the runs that ended long ago.
        internal static void Sweep(DateTime nowUtc)
        {
            lock (_Lock) Rebuild(nowUtc);
        }

        #endregion

        #region Private-Methods

        private static void Rebuild(DateTime nowUtc)
        {
            foreach (string old in _Runs.Where(r => r.Value.EndedUtc.HasValue && r.Value.EndedUtc.Value + KeptAfterRun <= nowUtc).Select(r => r.Key).ToList()) _Runs.Remove(old);
            Volatile.Write(ref _Set, _Runs.Count == 0 ? DeliveredSecretSet.Empty : new DeliveredSecretSet(_Runs.Values.SelectMany(r => r.Forms)));
        }

        #endregion
    }
}
