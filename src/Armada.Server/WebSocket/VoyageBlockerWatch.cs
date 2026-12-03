namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;

    /// <summary>
    /// Raises <c>voyage.blockers_changed</c> (R17-6.3): after a voyage's missions change, recompute its blockers once the
    /// burst settles and broadcast when the set of blockers differs from the last one sent. It reads; it never acts.
    /// </summary>
    internal sealed class VoyageBlockerWatch
    {
        #region Private-Members

        private readonly string _Header = "[VoyageBlockerWatch] ";
        private readonly LoggingModule _Logging;
        private readonly DatabaseDriver _Database;
        private readonly VoyageBlockerExplainer _Explainer;
        private readonly Action<Voyage, VoyageBlockersChange> _Broadcast;
        private readonly TimeSpan _Settle;
        private readonly ConcurrentDictionary<string, string> _Sent = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, byte> _Scheduled = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        internal VoyageBlockerWatch(LoggingModule logging, DatabaseDriver database, VoyageBlockerExplainer explainer, Action<Voyage, VoyageBlockersChange> broadcast, TimeSpan settle)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Explainer = explainer ?? throw new ArgumentNullException(nameof(explainer));
            _Broadcast = broadcast ?? throw new ArgumentNullException(nameof(broadcast));
            _Settle = settle;
        }

        #endregion

        #region Internal-Methods

        internal void Observe(string? voyageId)
        {
            if (String.IsNullOrEmpty(voyageId) || !_Scheduled.TryAdd(voyageId, 0)) return;
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(_Settle).ConfigureAwait(false);
                    _Scheduled.TryRemove(voyageId, out _);
                    await CheckAsync(voyageId, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Scheduled.TryRemove(voyageId, out _);
                    _Logging.Warn(_Header + "voyage " + voyageId + ": " + ex.Message);
                }
            });
        }

        internal async Task<bool> CheckAsync(string voyageId, CancellationToken token)
        {
            Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (voyage == null)
            {
                _Sent.TryRemove(voyageId, out _);
                return false;
            }
            VoyageBlockerReport report = await _Explainer.ExplainAsync(voyage, token).ConfigureAwait(false);
            string fingerprint = VoyageBlockersChange.Fingerprint(report);
            if (_Sent.TryGetValue(voyageId, out string? sent) && String.Equals(sent, fingerprint, StringComparison.Ordinal)) return false;
            if (report.Finished) _Sent.TryRemove(voyageId, out _);
            else _Sent[voyageId] = fingerprint;
            _Broadcast(voyage, VoyageBlockersChange.From(report));
            return true;
        }

        #endregion
    }
}
