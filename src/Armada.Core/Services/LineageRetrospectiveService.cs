namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Counts what a lineage took when it closes (AG-7.13), stores it, tells the executive it ran under, and turns settled findings
    /// into lessons: one that was upheld for the employee it was addressed to, one that stayed rejected for its author. Everything
    /// comes from records and nothing from the text of a conversation. Thread-safe.
    /// </summary>
    public sealed class LineageRetrospectiveService : ILineageCloseHandler
    {
        private const int _MaxCaughtUp = 500;
        private static readonly TimeSpan _CatchUp = TimeSpan.FromDays(7);

        /// <summary>
        /// Where findings, disputes and escalations are read, or null on an Admiral that records none.
        /// </summary>
        public ILineageFeedback? Feedback { get; set; } = null;

        /// <summary>
        /// Where lessons are written, or null when employees have no memory.
        /// </summary>
        public IFindingLessons? Lessons { get; set; } = null;

        private readonly string _Header = "[LineageRetrospectiveService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly Func<DateTime> _UtcNow;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LineageRetrospectiveService(DatabaseDriver database, LoggingModule logging, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">lineage is null.</exception>
        public async Task LineageClosedAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            // The sweep hands over the row as it was before the close.
            lineage = await _Database.Lineages.ReadAsync(lineage.Id, token).ConfigureAwait(false) ?? lineage;
            if (lineage.State != LineageStateEnum.Closed) return;
            LineageFeedback feedback = await ReadFeedbackAsync(lineage, token).ConfigureAwait(false);
            LineageRetrospective retrospective = await CountAsync(lineage, feedback, token).ConfigureAwait(false);
            retrospective.Id = (await _Database.LineageRetrospectives.ReadByLineageAsync(lineage.Id, token).ConfigureAwait(false))?.Id ?? retrospective.Id;
            foreach (FindingLesson lesson in Derive(feedback.Findings.Where(f => f.LineageId == lineage.Id))) await TeachAsync(lineage, lesson, token).ConfigureAwait(false);
            await NotifyAsync(retrospective, token).ConfigureAwait(false);
            // Saved last: until then the catch-up at startup does all of it again, and a lesson or a notice written twice is one.
            await _Database.LineageRetrospectives.SaveAsync(retrospective, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The retrospective of a lineage: the stored one, or for an open lineage what it took so far.
        /// </summary>
        /// <param name="lineage">The lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The retrospective.</returns>
        /// <exception cref="ArgumentNullException">lineage is null.</exception>
        public async Task<LineageRetrospective> ReadAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            LineageRetrospective? stored = await _Database.LineageRetrospectives.ReadByLineageAsync(lineage.Id, token).ConfigureAwait(false);
            if (stored != null && lineage.State == LineageStateEnum.Closed && stored.ClosedUtc == lineage.ClosedUtc) return stored;
            LineageRetrospective now = await CountAsync(lineage, await ReadFeedbackAsync(lineage, token).ConfigureAwait(false), token).ConfigureAwait(false);
            if (stored != null) now.Id = stored.Id;
            return now;
        }

        /// <summary>
        /// Count the lineages that closed in the last week without a retrospective, because the Admiral stopped in between. Call it
        /// at startup.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were counted.</returns>
        public async Task<int> CatchUpAsync(CancellationToken token = default)
        {
            int counted = 0;
            foreach (string id in await _Database.LineageRetrospectives.EnumerateMissingAsync(_UtcNow() - _CatchUp, _MaxCaughtUp, token).ConfigureAwait(false))
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(id, token).ConfigureAwait(false);
                if (lineage == null) continue;
                try
                {
                    await LineageClosedAsync(lineage, token).ConfigureAwait(false);
                    counted++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "retrospective of lineage " + id + ": " + ex.Message);
                }
            }

            return counted;
        }

        /// <summary>
        /// The lessons that settled findings teach.
        /// </summary>
        /// <param name="findings">The findings.</param>
        /// <returns>At most one lesson for each finding.</returns>
        /// <exception cref="ArgumentNullException">findings is null.</exception>
        public static List<FindingLesson> Derive(IEnumerable<FindingOutcome> findings)
        {
            ArgumentNullException.ThrowIfNull(findings);
            List<FindingLesson> lessons = new List<FindingLesson>();
            foreach (FindingOutcome finding in findings)
            {
                if (finding.Upheld && !String.IsNullOrEmpty(finding.AddresseeEmployeeId))
                {
                    lessons.Add(new FindingLesson
                    {
                        EmployeeId = finding.AddresseeEmployeeId, FindingId = finding.Id, Key = "lesson/finding/" + finding.Id,
                        Summary = "A review was right about " + finding.Subject,
                        Content = "Finding " + finding.Id + " about your work (" + finding.Subject + ") was upheld. Look for the same fault before you submit work like it."
                    });
                }
                else if (!finding.Upheld && finding.Outcome == FindingOutcomeKindEnum.Rejected && !String.IsNullOrEmpty(finding.AuthorEmployeeId))
                {
                    lessons.Add(new FindingLesson
                    {
                        EmployeeId = finding.AuthorEmployeeId, FindingId = finding.Id, Key = "lesson/finding/" + finding.Id,
                        Summary = "A finding about " + finding.Subject + " did not hold",
                        Content = "Your finding " + finding.Id + " (" + finding.Subject + ") was rejected and stayed rejected. Read the reason on it before you raise one like it."
                    });
                }
            }

            return lessons;
        }

        private async Task<LineageFeedback> ReadFeedbackAsync(Lineage lineage, CancellationToken token)
        {
            if (Feedback == null) return new LineageFeedback { Recorded = false };
            List<string> ids = lineage.Id == lineage.RootLineageId
                ? await _Database.Lineages.EnumerateIdsUnderRootAsync(lineage.Id, token).ConfigureAwait(false)
                : new List<string> { lineage.Id };
            return await Feedback.ReadAsync(lineage.TenantId, ids, token).ConfigureAwait(false);
        }

        private async Task<LineageRetrospective> CountAsync(Lineage lineage, LineageFeedback feedback, CancellationToken token)
        {
            DateTime now = _UtcNow();
            bool closed = lineage.State == LineageStateEnum.Closed && lineage.ClosedUtc.HasValue;
            LineageRetrospective retrospective = new LineageRetrospective
            {
                TenantId = lineage.TenantId, LineageId = lineage.Id, RootLineageId = lineage.RootLineageId, RootEmployeeId = lineage.RootEmployeeId, Final = closed,
                OpenedUtc = lineage.CreatedUtc, ClosedUtc = closed ? lineage.ClosedUtc!.Value : now, CreatedUtc = now, Disputes = feedback.Disputes, Escalations = feedback.Escalations
            };
            await _Database.LineageRetrospectives.CountAsync(retrospective, lineage.Id == lineage.RootLineageId, token).ConfigureAwait(false);
            List<FindingOutcome> findings = feedback.Findings;
            retrospective.Findings = new RetrospectiveFindings
            {
                Recorded = feedback.Recorded,
                Total = findings.Count,
                Fixed = findings.Count(f => f.Outcome == FindingOutcomeKindEnum.Fixed),
                Rejected = findings.Count(f => f.Outcome == FindingOutcomeKindEnum.Rejected),
                Deferred = findings.Count(f => f.Outcome == FindingOutcomeKindEnum.Deferred),
                Duplicate = findings.Count(f => f.Outcome == FindingOutcomeKindEnum.Duplicate),
                Open = findings.Count(f => f.Outcome == FindingOutcomeKindEnum.Open),
                Upheld = findings.Count(f => f.Upheld)
            };
            retrospective.EmployeeIds = retrospective.EmployeeIds.Concat(findings.Select(f => f.AuthorEmployeeId)).Concat(findings.Select(f => f.AddresseeEmployeeId))
                .OfType<string>().Where(id => id.Length > 0).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal).Take(CollectionLimits.MaxLinkedIds).ToList();
            return retrospective;
        }

        private async Task TeachAsync(Lineage lineage, FindingLesson lesson, CancellationToken token)
        {
            if (Lessons == null) return;
            try
            {
                await Lessons.WriteAsync(lineage, lesson, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "lesson of finding " + lesson.FindingId + " not written: " + ex.Message);
            }
        }

        // A lineage that only talked has nothing to report, and a notice about it would make the executive talk again.
        private async Task NotifyAsync(LineageRetrospective retrospective, CancellationToken token)
        {
            if (retrospective.RootEmployeeId == null || (retrospective.Missions == 0 && retrospective.Findings.Total == 0 && retrospective.GuardTrips == 0)) return;
            Employee? executive = await _Database.Employees.ReadAsync(retrospective.RootEmployeeId, token).ConfigureAwait(false);
            if (executive == null || executive.Status == EmployeeStatusEnum.Retired) return;
            await _Database.EmployeeInbox.TryCreateAsync(new EmployeeInboxItem
            {
                TenantId = executive.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = executive.Id,
                Kind = InboxItemKindEnum.CompletionNotice,
                LineageId = retrospective.LineageId,
                DedupeKey = "retrospective:" + retrospective.LineageId + ":" + retrospective.ClosedUtc.Ticks.ToString(CultureInfo.InvariantCulture),
                Body = Describe(retrospective)
            }, token).ConfigureAwait(false);
        }

        private static string Describe(LineageRetrospective r)
        {
            string text = "Lineage " + r.LineageId + " closed after " + Elapsed(r.ElapsedMs) + ": " + Count(r.Missions, "mission") + " (" + r.MissionsFailed.ToString(CultureInfo.InvariantCulture) + " failed), "
                + Count(r.Turns, "turn") + ", " + Count(r.ReworkRounds, "rework round") + ", " + Count(r.GuardTrips, "guard trip") + ", " + Count(r.AttentionActs, "decision") + " by people.";
            if (r.Findings.Recorded)
            {
                text += " Findings: " + r.Findings.Total.ToString(CultureInfo.InvariantCulture) + " raised, " + r.Findings.Upheld.ToString(CultureInfo.InvariantCulture) + " upheld, "
                    + r.Findings.Rejected.ToString(CultureInfo.InvariantCulture) + " rejected, " + r.Findings.Deferred.ToString(CultureInfo.InvariantCulture) + " deferred. " + Count(r.Disputes, "dispute") + ", " + Count(r.Escalations, "escalation") + ".";
            }

            return text + " Retrospective " + r.Id + " is valid evidence for a retune of the employees who took part.";
        }

        private static string Count(long count, string noun)
        {
            return count.ToString(CultureInfo.InvariantCulture) + " " + noun + (count == 1 ? "" : "s");
        }

        private static string Elapsed(long milliseconds)
        {
            TimeSpan span = TimeSpan.FromMilliseconds(milliseconds);
            if (span.TotalDays >= 1) return Count((long)span.TotalDays, "day");
            return span.TotalHours >= 1 ? Count((long)span.TotalHours, "hour") : Count(Math.Max(1, (long)span.TotalMinutes), "minute");
        }
    }
}
