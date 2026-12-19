namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The only place that opens and closes lineages and passes a lineage, a hop and a depth on to new work. What a run starts is
    /// placed by the run itself, never by what a request says. Thread-safe.
    /// </summary>
    public sealed class LineageContext
    {
        private const int _MaxClosedPerSweep = 500;
        private static readonly TimeSpan _QuietBeforeClose = TimeSpan.FromMinutes(5);

        /// <summary>
        /// The guards.
        /// </summary>
        public LoopGuard Guard { get; }

        /// <summary>
        /// Where freezes are stored.
        /// </summary>
        public FreezeRegistry Freezes { get; }

        /// <summary>
        /// Says whether a freeze holds something.
        /// </summary>
        public IFreezeGate Gate { get; }

        /// <summary>
        /// Told of every change, or null.
        /// </summary>
        public ILineageEvents? Events
        {
            get => Freezes.Events;
            set => Freezes.Events = value;
        }

        /// <summary>
        /// The stored turns.
        /// </summary>
        public ILineageTurns Turns
        {
            get => Guard.Turns;
            set => Guard.Turns = value ?? new NoLineageTurns();
        }

        /// <summary>
        /// Told of every lineage this closes, or null. Armada sets <see cref="LineageCloseHandlers"/>, which tells each handler.
        /// </summary>
        public ILineageCloseHandler? CloseHandler { get; set; }

        private readonly string _Header = "[LineageContext] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly Func<DateTime> _UtcNow;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LineageContext(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
            Freezes = new FreezeRegistry(database, logging);
            Guard = new LoopGuard(database, settings, logging, Freezes, _UtcNow);
            Gate = new FreezeGate(database);
            Turns = new TurnLineages(database);
        }

        /// <summary>
        /// Where the run behind a call stands, or null when a person or Armada itself makes it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The position, or null.</returns>
        public async Task<LineagePosition?> PositionOfAsync(AuthContext? caller, CancellationToken token = default)
        {
            if (caller == null) return null;
            if (caller.TurnId != null)
            {
                LineagePosition? turn = await Turns.FindPositionAsync(caller.TurnId, token).ConfigureAwait(false);
                if (turn != null) return turn;
            }
            if (caller.MissionId != null)
            {
                Mission? mission = await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false);
                if (mission?.LineageId != null) return Of(mission);
            }
            if (caller.LineageId == null) return null;
            // A run whose own place is not known counts from the furthest point of its lineage, so it never starts over.
            Lineage? lineage = await _Database.Lineages.ReadAsync(caller.LineageId, token).ConfigureAwait(false);
            if (lineage == null) return null;
            // The stages of a release are sent by Armada, each after the one before it, and no agent hands them on. A stage that
            // a person starts again would otherwise bring the release to the hop limit.
            if (lineage.RootKind == LineageRootKindEnum.Release && caller.TurnId == null && caller.MissionId == null) return new LineagePosition { LineageId = lineage.Id, Hop = lineage.OriginHop, Depth = lineage.OriginDepth };
            return new LineagePosition { LineageId = lineage.Id, Hop = lineage.HighestHop, Depth = lineage.GreatestDepth };
        }

        /// <summary>
        /// Place new missions. Work that a run dispatches joins the lineage of the run, one hop and one delegation further. Work
        /// for an objective joins the open lineage of the objective. Anything else a person dispatches joins the lineage of its
        /// voyage, or opens a direct one.
        /// </summary>
        /// <param name="work">The missions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Where they stand.</returns>
        /// <exception cref="ArgumentNullException">work is null.</exception>
        /// <exception cref="FrozenException">A run dispatches it and a freeze holds the lineage or the tenant.</exception>
        /// <exception cref="GuardTrippedException">A run dispatches it and the work would be past the hop limit.</exception>
        public async Task<LineagePosition> AttachAsync(LineageAttachment work, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(work);
            LineagePosition? run = await PositionOfAsync(work.Caller, token).ConfigureAwait(false);
            LineagePosition position;
            if (run != null)
            {
                FreezeHold? hold = await Gate.FindHoldAsync(work.TenantId ?? "", work.Caller!.EmployeeId, run.LineageId, token).ConfigureAwait(false);
                if (hold != null) throw new FrozenException(hold);
                await Guard.CheckHopAsync(work.TenantId, work.Caller.EmployeeId, run.LineageId, run.Hop + 1, token).ConfigureAwait(false);
                position = new LineagePosition { LineageId = run.LineageId, Hop = run.Hop + 1, Depth = run.Depth + 1 };
            }
            else if (work.ObjectiveId == null && work.Voyage != null && !String.IsNullOrEmpty(work.Voyage.LineageId))
            {
                position = work.Voyage;
            }
            else
            {
                LineageOpening opening = new LineageOpening { TenantId = work.TenantId };
                if (work.UserId != null) opening.UserIds.Add(work.UserId);
                if (work.ObjectiveId != null)
                {
                    opening.RootKind = LineageRootKindEnum.Objective;
                    opening.RootReference = work.ObjectiveId;

                    // An executive that made the objective did so because somebody asked, so the work answers to them too.
                    string? source = (await _Database.Objectives.ReadAsync(work.ObjectiveId, token).ConfigureAwait(false))?.LineageId;
                    Lineage? asked = source == null ? null : await _Database.Lineages.ReadAsync(source, token).ConfigureAwait(false);
                    if (asked != null) opening.UserIds.AddRange(asked.People.Select(p => p.UserId).OfType<string>());
                }
                Lineage? open = work.ObjectiveId == null ? null : await _Database.Lineages.FindOpenAsync(work.TenantId, LineageRootKindEnum.Objective, work.ObjectiveId, token).ConfigureAwait(false);
                if (open != null)
                {
                    foreach (string userId in opening.UserIds.Distinct(StringComparer.Ordinal).Where(u => !open.People.Any(p => p.UserId == u)))
                        await _Database.Lineages.AddUserAsync(open.Id, open.TenantId, userId, token).ConfigureAwait(false);
                }

                position = new LineagePosition { LineageId = (open ?? await OpenAsync(opening, token).ConfigureAwait(false)).Id };
            }

            await CountAsync(position, work.Missions, 0, token).ConfigureAwait(false);
            return position;
        }

        /// <summary>
        /// Place a new turn in its lineage. A person's message opens one. Every other turn of a conversation continues the
        /// lineage of the turn before it, while that is open. Call <see cref="CountTurnAsync"/> once the turn is stored.
        /// </summary>
        /// <param name="turn">Turn that is not stored yet. A turn that already names its lineage is left as it is.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Turn is null.</exception>
        public async Task PlaceTurnAsync(Turn turn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            if (!String.IsNullOrEmpty(turn.LineageId))
            {
                await PlaceByTaskAsync(turn, token).ConfigureAwait(false);
                return;
            }

            if (turn.Kind != TurnKindEnum.Message && !String.IsNullOrEmpty(turn.ConversationId))
            {
                Turn? before = await _Database.Turns.ReadLatestWithLineageAsync(turn.TenantId, turn.ConversationId, token).ConfigureAwait(false);
                Lineage? lineage = before == null ? null : await _Database.Lineages.ReadAsync(before.LineageId!, token).ConfigureAwait(false);
                if (lineage != null && lineage.State != LineageStateEnum.Closed)
                {
                    turn.LineageId = lineage.Id;
                    turn.Hop = before!.Hop;
                    turn.Depth = before.Depth;
                    return;
                }
            }

            LineageOpening opening = new LineageOpening { TenantId = turn.TenantId, RootReference = turn.ConversationId, RootEmployeeId = turn.EmployeeId };
            if (!String.IsNullOrEmpty(turn.UserId)) opening.UserIds.Add(turn.UserId);
            turn.LineageId = (await OpenAsync(opening, token).ConfigureAwait(false)).Id;
        }

        /// <summary>
        /// Count a stored turn on its lineage. Summaries and narrations are the Admiral's housekeeping and are not counted.
        /// </summary>
        /// <param name="turn">Stored turn.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Turn is null.</exception>
        public async Task CountTurnAsync(Turn turn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            if (turn.LineageId == null || turn.Kind == TurnKindEnum.Summary || turn.Kind == TurnKindEnum.Narration) return;
            await CountAsync(new LineagePosition { LineageId = turn.LineageId, Hop = turn.Hop, Depth = turn.Depth }, 0, 1, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The open lineage of the same root, or a new one. For work that a person starts again and again on one thing, such as
        /// the turns of a conversation.
        /// </summary>
        /// <param name="opening">What starts it, and for whom. RootReference names the thing.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage.</returns>
        /// <exception cref="ArgumentNullException">opening is null.</exception>
        public async Task<Lineage> FindOrOpenAsync(LineageOpening opening, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(opening);
            Lineage? open = String.IsNullOrEmpty(opening.RootReference) ? null : await _Database.Lineages.FindOpenAsync(opening.TenantId, opening.RootKind, opening.RootReference, token).ConfigureAwait(false);
            return open ?? await OpenAsync(opening, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Open a lineage.
        /// </summary>
        /// <param name="opening">What starts it, and for whom.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage.</returns>
        /// <exception cref="ArgumentNullException">opening is null.</exception>
        /// <exception cref="GuardTrippedException">The organization opened its limit by itself today.</exception>
        /// <exception cref="FrozenException">A run opens it and a freeze holds the run's lineage.</exception>
        public async Task<Lineage> OpenAsync(LineageOpening opening, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(opening);
            Lineage? cause = opening.Cause == null ? null : await _Database.Lineages.ReadAsync(opening.Cause.LineageId, token).ConfigureAwait(false);
            if (cause != null)
            {
                FreezeHold? hold = await Gate.FindHoldAsync(opening.TenantId ?? "", opening.RootEmployeeId, cause.Id, token).ConfigureAwait(false);
                if (hold != null) throw new FrozenException(hold);
                await Guard.CheckHopAsync(opening.TenantId, opening.RootEmployeeId, cause.Id, opening.Cause!.Hop, token).ConfigureAwait(false);
            }
            if (opening.RootEmployeeId != null && (cause != null || opening.RootKind != LineageRootKindEnum.Person))
                await Guard.CheckRootsOpenedAsync(opening.TenantId, opening.RootEmployeeId, cause?.Id, token).ConfigureAwait(false);

            DateTime now = _UtcNow();
            Lineage lineage = new Lineage
            {
                TenantId = opening.TenantId, RootKind = opening.RootKind, RootReference = opening.RootReference, RootEmployeeId = opening.RootEmployeeId,
                CausedByLineageId = cause?.Id, OriginHop = opening.Cause?.Hop ?? 0, OriginDepth = opening.Cause?.Depth ?? 0, CreatedUtc = now, LastActivityUtc = now,
                People = opening.UserIds.Distinct(StringComparer.Ordinal).Select(u => new LineagePerson { UserId = u, AddedUtc = now }).ToList()
            };
            lineage.HighestHop = lineage.OriginHop;
            lineage.GreatestDepth = lineage.OriginDepth;
            lineage.RootLineageId = cause?.RootLineageId ?? lineage.Id;
            LineageTrace.Open(lineage, cause, opening.CallerTraceParent, opening.WorkTraceParents);
            lineage = await _Database.Lineages.CreateAsync(lineage, token).ConfigureAwait(false);
            Events?.LineageChanged(new LineageChange(lineage));
            return lineage;
        }

        /// <summary>
        /// Give missions that Armada derives from another (a slice, a stage, a rework round, a rescue) the place of their source
        /// and the terms it was dispatched under. Count them with <see cref="CountAsync"/> when they are stored.
        /// </summary>
        /// <param name="source">The mission they come from.</param>
        /// <param name="derived">The missions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static void Inherit(Mission source, IEnumerable<Mission> derived)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(derived);
            DispatchTerms terms = DispatchTerms.Of(source);
            foreach (Mission mission in derived)
            {
                Apply(Of(source), mission);
                terms.ApplyTo(mission);
            }
        }

        /// <summary>
        /// Set the place of a mission that is about to be stored.
        /// </summary>
        /// <param name="position">The place.</param>
        /// <param name="mission">The mission.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static void Apply(LineagePosition position, Mission mission)
        {
            ArgumentNullException.ThrowIfNull(position);
            ArgumentNullException.ThrowIfNull(mission);
            mission.LineageId = String.IsNullOrEmpty(position.LineageId) ? null : position.LineageId;
            mission.Hop = position.Hop;
            mission.LineageDepth = position.Depth;
        }

        /// <summary>
        /// Set the place of a voyage that is about to be stored.
        /// </summary>
        /// <param name="position">The place.</param>
        /// <param name="voyage">The voyage.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static void Apply(LineagePosition position, Voyage voyage)
        {
            ArgumentNullException.ThrowIfNull(position);
            ArgumentNullException.ThrowIfNull(voyage);
            voyage.LineageId = String.IsNullOrEmpty(position.LineageId) ? null : position.LineageId;
            voyage.Hop = position.Hop;
            voyage.LineageDepth = position.Depth;
        }

        /// <summary>
        /// Where a mission stands. The lineage id is empty for a mission from before lineages.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <returns>The place.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public static LineagePosition Of(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return new LineagePosition { LineageId = mission.LineageId ?? "", Hop = mission.Hop, Depth = mission.LineageDepth };
        }

        /// <summary>
        /// Where the voyage of a mission stands, or null for a voyage from before lineages.
        /// </summary>
        /// <param name="voyage">The voyage, or null.</param>
        /// <returns>The place, or null.</returns>
        public static LineagePosition? Of(Voyage? voyage)
        {
            return voyage?.LineageId == null ? null : new LineagePosition { LineageId = voyage.LineageId, Hop = voyage.Hop, Depth = voyage.LineageDepth };
        }

        /// <summary>
        /// Count new work at a place, then check the guards that count work.
        /// </summary>
        /// <param name="position">The place.</param>
        /// <param name="missions">Missions added.</param>
        /// <param name="turns">Turns added.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">position is null.</exception>
        public async Task CountAsync(LineagePosition position, int missions, int turns, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(position);
            if (String.IsNullOrEmpty(position.LineageId)) return;
            await _Database.Lineages.AddWorkAsync(position.LineageId, missions, turns, position.Hop, position.Depth, token).ConfigureAwait(false);
            Lineage? lineage = await _Database.Lineages.ReadAsync(position.LineageId, token).ConfigureAwait(false);
            if (lineage != null) await Guard.AfterWorkAsync(lineage, token).ConfigureAwait(false);
        }

        // A turn that answers an agent task stands where the task stands, so a chain of tasks keeps its count of hands. Any other
        // turn of a lineage that other work caused, such as a wake or a trigger, stands no nearer to the root than the lineage began.
        private async Task PlaceByTaskAsync(Turn turn, CancellationToken token)
        {
            if (turn.Hop > 0) return;
            if (!String.IsNullOrEmpty(turn.InboxItemId))
            {
                AgentTask? task = await FiledTaskAsync(turn.InboxItemId, token).ConfigureAwait(false);
                if (task != null && String.Equals(task.LineageId, turn.LineageId, StringComparison.Ordinal))
                {
                    turn.Hop = task.Hop;
                    turn.Depth = task.Depth;
                    return;
                }

                AgentMessage? message = await WokenByAsync(turn.InboxItemId, token).ConfigureAwait(false);
                if (message != null && String.Equals(message.LineageId, turn.LineageId, StringComparison.Ordinal))
                {
                    turn.Hop = message.Hop;
                    return;
                }
            }

            Lineage? lineage = await _Database.Lineages.ReadAsync(turn.LineageId!, token).ConfigureAwait(false);
            if (lineage == null || lineage.OriginHop == 0) return;
            turn.Hop = lineage.OriginHop;
            turn.Depth = Math.Max(turn.Depth, lineage.OriginDepth);
        }

        // The note of a task names it. The task itself is linked to the note only after the note made this turn.
        private async Task<AgentTask?> FiledTaskAsync(string inboxItemId, CancellationToken token)
        {
            AgentTask? linked = (await _Database.AgentTasks.EnumerateByInboxItemsAsync(new List<string> { inboxItemId }, token).ConfigureAwait(false)).FirstOrDefault();
            if (linked != null) return linked;
            string? key = (await _Database.EmployeeInbox.ReadAsync(inboxItemId, token).ConfigureAwait(false))?.DedupeKey;
            return key == null || !key.StartsWith(AgentTaskService.DedupePrefix, StringComparison.Ordinal) ? null : await _Database.AgentTasks.ReadAsync(key.Split(':')[1], token).ConfigureAwait(false);
        }

        // The urgent message behind a wake. The wake's own note is not the message, so the turn does not count as having taken it up.
        private async Task<AgentMessage?> WokenByAsync(string inboxItemId, CancellationToken token)
        {
            EmployeeInboxItem? item = await _Database.EmployeeInbox.ReadAsync(inboxItemId, token).ConfigureAwait(false);
            if (item?.DedupeKey == null || !item.DedupeKey.StartsWith(WakeScheduler.DedupePrefix, StringComparison.Ordinal)) return null;
            Wake? wake = await _Database.Wakes.ReadAsync(item.DedupeKey.Substring(WakeScheduler.DedupePrefix.Length), token).ConfigureAwait(false);
            return wake?.Source == WakeSourceEnum.Manual && !String.IsNullOrEmpty(wake.SourceReference) ? await _Database.AgentMessages.ReadAsync(wake.SourceReference, token).ConfigureAwait(false) : null;
        }

        /// <summary>
        /// Close a lineage for a person.
        /// </summary>
        /// <param name="lineage">The lineage.</param>
        /// <param name="userId">The person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The closed lineage.</returns>
        /// <exception cref="ArgumentNullException">lineage is null.</exception>
        /// <exception cref="InvalidOperationException">Work in it, or a lineage it opened, has not finished.</exception>
        public async Task<Lineage> CloseAsync(Lineage lineage, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            if (lineage.State == LineageStateEnum.Closed) return lineage;
            if (await _Database.Lineages.HasUnfinishedWorkAsync(lineage.Id, token).ConfigureAwait(false) || (await Turns.FindOpenAsync(new List<string> { lineage.Id }, token).ConfigureAwait(false)).Count > 0)
                throw new InvalidOperationException("The lineage still has unfinished work, or opened a lineage that is still open. Finish or cancel it, then close the lineage.");
            bool closed = await _Database.Lineages.CloseAsync(lineage.Id, userId, token).ConfigureAwait(false);
            lineage = await _Database.Lineages.ReadAsync(lineage.Id, token).ConfigureAwait(false) ?? lineage;
            if (closed) LineageTelemetry.Closed(lineage, true);
            Events?.LineageChanged(new LineageChange(lineage));
            if (closed) await NotifyClosedAsync(lineage, token).ConfigureAwait(false);
            return lineage;
        }

        /// <summary>
        /// Open the closed lineages whose work runs again, close those whose work has finished, and check the age guard. The health
        /// check calls it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task SweepAsync(CancellationToken token = default)
        {
            List<string> changed = await _Database.Lineages.ReopenUnfinishedAsync(token).ConfigureAwait(false);
            List<Lineage> finished = await _Database.Lineages.EnumerateFinishedAsync(_UtcNow() - _QuietBeforeClose, _MaxClosedPerSweep, token).ConfigureAwait(false);
            HashSet<string> open = finished.Count == 0 ? new HashSet<string>() : await Turns.FindOpenAsync(finished.Select(l => l.Id).ToList(), token).ConfigureAwait(false);
            foreach (Lineage lineage in finished.Where(l => !open.Contains(l.Id)))
            {
                if (!await _Database.Lineages.CloseAsync(lineage.Id, null, token).ConfigureAwait(false)) continue;
                changed.Add(lineage.Id);
                LineageTelemetry.Closed(lineage, false);
                await NotifyClosedAsync(lineage, token).ConfigureAwait(false);
            }
            if (Events != null)
            {
                foreach (string id in changed)
                {
                    Lineage? lineage = await _Database.Lineages.ReadAsync(id, token).ConfigureAwait(false);
                    if (lineage != null) Events.LineageChanged(new LineageChange(lineage));
                }
            }
            await Guard.CheckAgesAsync(token).ConfigureAwait(false);
            await Guard.SweepBudgetsAsync(token).ConfigureAwait(false);
        }

        private async Task NotifyClosedAsync(Lineage lineage, CancellationToken token)
        {
            ILineageCloseHandler? handler = CloseHandler;
            if (handler == null) return;
            try
            {
                await handler.LineageClosedAsync(lineage, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "after closing lineage " + lineage.Id + ": " + ex.Message);
            }
        }
    }
}
