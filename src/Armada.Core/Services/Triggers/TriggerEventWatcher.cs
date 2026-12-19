namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Hands Armada events to the Event triggers that subscribe to them (AG-5.7). It reads the events written since its last
    /// pass, oldest first, and keeps its place in the recovery state, so an Admiral restart neither loses nor repeats one; each
    /// trigger receives an event once, by its id. Events of triggers themselves (<c>trigger.*</c>) never fire a trigger. Thread
    /// safe; one Admiral watches at a time.
    /// </summary>
    public sealed class TriggerEventWatcher
    {
        #region Public-Members

        /// <summary>
        /// The kind of the recovery state row that holds the watcher's place.
        /// </summary>
        public const string CursorKind = "TriggerEventCursor";

        /// <summary>
        /// The most events one page of a pass reads.
        /// </summary>
        public const int MaxPerPass = 500;

        /// <summary>
        /// The most pages one pass reads.
        /// </summary>
        public const int MaxPagesPerPass = 20;

        #endregion

        #region Private-Members

        private const string _Header = "[TriggerEventWatcher] ";
        private const string _LeaseName = "trigger-events";
        private const string _CursorKey = "events";
        private static readonly TimeSpan _LeaseDuration = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan _Overlap = TimeSpan.FromSeconds(2);
        private readonly DatabaseDriver _Database;
        private readonly TriggerReceiver _Receiver;
        private readonly RecoveryStateStore _State;
        private readonly TimeProvider _Time;
        private readonly LoggingModule? _Logging;
        private readonly string _Holder = Guid.NewGuid().ToString("N");
        private readonly SemaphoreSlim _Passing = new SemaphoreSlim(1, 1);
        private DateTime? _Cursor = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="receiver">Receives each event for each trigger.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <param name="logging">Logging, or null.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public TriggerEventWatcher(DatabaseDriver database, TriggerReceiver receiver, TimeProvider? time = null, LoggingModule? logging = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Receiver = receiver ?? throw new ArgumentNullException(nameof(receiver));
            _State = new RecoveryStateStore(database, logging);
            _Time = time ?? TimeProvider.System;
            _Logging = logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the events since the last pass and hand each to the triggers that take it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of fires recorded.</returns>
        public async Task<int> PassAsync(CancellationToken token = default)
        {
            if (!await _Passing.WaitAsync(0, token).ConfigureAwait(false)) return 0;
            try
            {
                bool held = await _Database.CoordinationLeases.TryAcquireAsync(_LeaseName, _Holder, _LeaseDuration, null, token).ConfigureAwait(false)
                    || await _Database.CoordinationLeases.TryRenewAsync(_LeaseName, _Holder, _LeaseDuration, token).ConfigureAwait(false);
                if (!held) return 0;

                DateTime now = _Time.GetUtcNow().UtcDateTime;
                List<Trigger> triggers = await _Database.Triggers.EnumerateEnabledAsync(TriggerKindEnum.Event, token).ConfigureAwait(false);
                DateTime cursor = await ReadCursorAsync(now, token).ConfigureAwait(false);
                if (triggers.Count == 0)
                {
                    await SaveCursorAsync(now, token).ConfigureAwait(false);
                    return 0;
                }

                int fired = 0;
                DateTime newest = cursor;
                for (int pageIndex = 0; pageIndex < MaxPagesPerPass; pageIndex++)
                {
                    EnumerationQuery query = new EnumerationQuery { CreatedAfter = cursor - _Overlap, Order = EnumerationOrderEnum.CreatedAscending, MaxResults = MaxPerPass, Skip = pageIndex * MaxPerPass };
                    EnumerationResult<ArmadaEvent> page = await _Database.Events.EnumerateAsync(query, token).ConfigureAwait(false);
                    foreach (ArmadaEvent armadaEvent in page.Objects)
                    {
                        if (armadaEvent.CreatedUtc > newest) newest = armadaEvent.CreatedUtc;
                        if (armadaEvent.EventType.StartsWith("trigger.", StringComparison.Ordinal)) continue;
                        foreach (Trigger trigger in triggers.Where(t => String.Equals(t.TenantId, armadaEvent.TenantId, StringComparison.Ordinal)))
                        {
                            try
                            {
                                if (await _Receiver.ReceiveEventAsync(trigger, armadaEvent, token).ConfigureAwait(false) != null) fired++;
                            }
                            catch (DuplicateEntityException)
                            {
                                // Received by another pass already.
                            }
                            catch (Exception ex) when (!(ex is OperationCanceledException))
                            {
                                // The overlap reads it again for a while; an event that always fails does not hold up the ones after it.
                                _Logging?.Warn(_Header + "event " + armadaEvent.Id + " was not received by trigger " + trigger.Id + ": " + ex.Message);
                            }
                        }
                    }

                    // A busy overlap may fill whole pages with events read before, so a pass goes on to the ones behind them.
                    if (page.Objects.Count < MaxPerPass) break;
                }

                // Events written in the same instant as the newest, or committed a little late, are read again by the overlap.
                await SaveCursorAsync(newest, token).ConfigureAwait(false);
                return fired;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging?.Warn(_Header + "pass failed: " + ex.Message);
                return 0;
            }
            finally
            {
                _Passing.Release();
            }
        }

        #endregion

        #region Private-Methods

        private async Task<DateTime> ReadCursorAsync(DateTime now, CancellationToken token)
        {
            if (_Cursor.HasValue) return _Cursor.Value;
            Dictionary<string, TriggerEventCursor> saved = await _State.LoadAsync<TriggerEventCursor>(CursorKind, token).ConfigureAwait(false);
            _Cursor = saved.TryGetValue(_CursorKey, out TriggerEventCursor? cursor) ? cursor.ReadUpToUtc : now;
            return _Cursor.Value;
        }

        private async Task SaveCursorAsync(DateTime readUpTo, CancellationToken token)
        {
            _Cursor = readUpTo;
            await _State.SaveAsync(CursorKind, _CursorKey, new TriggerEventCursor { ReadUpToUtc = readUpTo }, readUpTo.AddDays(30), token).ConfigureAwait(false);
        }

        #endregion
    }
}
