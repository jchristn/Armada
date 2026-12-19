namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Takes a mission run's calls to Armada (tools and permission prompts) as signs of life, beside its output. After an Admiral
    /// restart they are the only ones: the output of an agent that outlived the old Admiral reaches nobody. Thread safe.
    /// </summary>
    public sealed class RunHeartbeat
    {
        private static readonly TimeSpan _Interval = TimeSpan.FromSeconds(15);

        private readonly string _Header = "[RunHeartbeat] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly TimeProvider _Time;
        private readonly ConcurrentDictionary<string, long> _Written = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public RunHeartbeat(DatabaseDriver database, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
        }

        /// <summary>
        /// Record that a run called. Does nothing for a caller that is no mission run, and writes at most once in 15 seconds for a
        /// mission. A failure to write is logged and never fails the call.
        /// </summary>
        /// <param name="caller">Caller of the tool.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task TouchAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(caller.MissionId) || String.IsNullOrEmpty(caller.RunTokenId)) return;
            long now = _Time.GetTimestamp();
            if (_Written.TryGetValue(caller.MissionId, out long last) && _Time.GetElapsedTime(last, now) < _Interval) return;
            _Written[caller.MissionId] = now;
            try
            {
                Mission? mission = await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false);
                if (mission == null || String.IsNullOrEmpty(mission.CaptainId) || MissionStateMachine.IsTerminalOrPostWork(mission.Status))
                {
                    _Written.TryRemove(caller.MissionId, out long _);
                    return;
                }

                await _Database.Captains.UpdateHeartbeatAsync(mission.CaptainId, token).ConfigureAwait(false);
                await _Database.Missions.UpdateHeartbeatAsync(mission.Id, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Written.TryRemove(caller.MissionId, out long _);
                _Logging.Warn(_Header + "could not record the heartbeat of mission " + caller.MissionId + ": " + ex.Message);
            }
        }
    }
}
