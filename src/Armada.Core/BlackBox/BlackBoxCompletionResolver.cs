namespace Armada.Core.BlackBox
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;

    /// <summary>
    /// Resolves the black box entries of a mission that completed after they were captured: a non-terminal entry (an
    /// unconfirmed stop the mission recovered from) or a terminal one the mission later got past (a LandingFailed
    /// reconciled to Complete). Each Open entry captured before the completion is set to Resolved with a System note
    /// naming the completion time and commit, and its expiry is recomputed. Entries an operator already resolved, or
    /// reopened after this class resolved them, are left alone; a pinned entry is resolved and stays pinned. Driven by the
    /// Open entries themselves, so it does not matter which path completed the mission or whether that path wrote an
    /// event. Thread-safe.
    /// </summary>
    public class BlackBoxCompletionResolver
    {
        #region Public-Members

        /// <summary>
        /// Most Open entries one pass looks at. The next pass goes on after them.
        /// </summary>
        public const int MaxEntriesPerPass = 200;

        #endregion

        #region Private-Members

        private readonly string _Header = "[BlackBoxCompletionResolver] ";
        private readonly DatabaseDriver _Database;
        private readonly IBlackBoxService _Service;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim _PassLock = new SemaphoreSlim(1, 1);
        private string? _NextPage = null;
        private const int _PageSize = 100;
        private const string _NotePrefix = "Mission completed after this failure at ";
        private const string _ReconciledEventType = "mission.landing_reconciled";
        private static readonly AuthContext _System = new AuthContext { IsAuthenticated = true, IsAdmin = true };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="service">Black box service (resolution, notes, expiry).</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public BlackBoxCompletionResolver(DatabaseDriver database, IBlackBoxService service, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Look at the next <see cref="MaxEntriesPerPass"/> Open entries, oldest first, and resolve those whose mission
        /// completed after they were captured. The next pass goes on behind the last entry looked at, whether or not it was
        /// resolved, and starts again at the oldest after the end of the list.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Entries resolved.</returns>
        public async Task<int> RunOnceAsync(CancellationToken token = default)
        {
            await _PassLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                Dictionary<string, Mission?> missions = new Dictionary<string, Mission?>(StringComparer.Ordinal);
                Dictionary<string, string> notes = new Dictionary<string, string>(StringComparer.Ordinal);
                int resolved = 0;
                for (int seen = 0; seen < MaxEntriesPerPass; seen += _PageSize)
                {
                    EnumerationResult<BlackBoxEntry> page = await _Database.BlackBoxEntries.EnumerateAsync(new BlackBoxEnumerateRequest
                    {
                        SubjectType = BlackBoxSubjectTypeEnum.Mission,
                        Resolution = BlackBoxResolutionEnum.Open,
                        Order = EnumerationOrderEnum.CreatedAscending,
                        MaxResults = _PageSize,
                        ContinuationToken = _NextPage
                    }, token).ConfigureAwait(false);
                    foreach (BlackBoxEntry entry in page.Objects)
                    {
                        try
                        {
                            if (await ResolveEntryAsync(entry, missions, notes, token).ConfigureAwait(false)) resolved++;
                        }
                        catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                        {
                            _Logging.Warn(_Header + "could not resolve entry " + entry.Id + " of mission " + entry.MissionId + ": " + ex.Message);
                        }
                    }

                    _NextPage = page.ContinuationToken;
                    if (_NextPage == null) break;
                }

                return resolved;
            }
            finally
            {
                _PassLock.Release();
            }
        }

        /// <summary>
        /// The resolution note for a mission that completed after its failure.
        /// </summary>
        /// <param name="mission">Completed mission.</param>
        /// <param name="completedUtc">When it completed (UTC).</param>
        /// <param name="landingCommit">Commit the work landed as, or null.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static string Note(Mission mission, DateTime completedUtc, string? landingCommit)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            string note = _NotePrefix + completedUtc.ToString("u") + "; commit " + (String.IsNullOrWhiteSpace(mission.CommitHash) ? "unknown" : mission.CommitHash);
            if (!String.IsNullOrWhiteSpace(landingCommit) && !String.Equals(landingCommit, mission.CommitHash, StringComparison.OrdinalIgnoreCase))
                note += "; landed as " + landingCommit;
            return note + ".";
        }

        #endregion

        #region Private-Methods

        // The missions and notes read in this pass are kept: one mission often has many entries.
        private async Task<bool> ResolveEntryAsync(BlackBoxEntry entry, Dictionary<string, Mission?> missions, Dictionary<string, string> notes, CancellationToken token)
        {
            if (String.IsNullOrEmpty(entry.MissionId)) return false;
            if (!missions.TryGetValue(entry.MissionId, out Mission? mission))
            {
                mission = await _Database.Missions.ReadAsync(entry.MissionId, token).ConfigureAwait(false);
                missions[entry.MissionId] = mission;
            }

            if (mission == null || mission.Status != MissionStatusEnum.Complete) return false;
            DateTime completedUtc = mission.CompletedUtc ?? mission.LastUpdateUtc;
            bool failureTimeStored = false;
            if (entry.CreatedUtc > completedUtc)
            {
                // Older versions could complete a stage that had failed and keep the time of the failure. The entry saw the
                // mission Failed, so the mission completed later: at its last change, as far as the row tells.
                failureTimeStored = String.Equals(entry.StatusAfter, nameof(MissionStatusEnum.Failed), StringComparison.Ordinal) && entry.CreatedUtc <= mission.LastUpdateUtc;
                if (!failureTimeStored) return false;
                completedUtc = mission.LastUpdateUtc;
            }

            string noteKey = mission.Id + "|" + completedUtc.Ticks;
            if (!notes.TryGetValue(noteKey, out string? note))
            {
                note = Note(mission, completedUtc, await LandingCommitAsync(mission.Id, token).ConfigureAwait(false));
                notes[noteKey] = note;
            }

            // The page may be some time old: an operator's resolution made since then stands.
            BlackBoxEntry? current = await _Database.BlackBoxEntries.ReadAsync(entry.Id, null, false, token).ConfigureAwait(false);
            if (current == null || current.Resolution != BlackBoxResolutionEnum.Open) return false;

            // Closed for this completion before and Open again: an operator reopened it. The time of the last change can
            // have moved since then, so it does not identify the completion.
            string sameCompletion = failureTimeStored ? _NotePrefix : Note(mission, completedUtc, null).TrimEnd('.');
            EnumerationResult<BlackBoxNote> written = await _Database.BlackBoxNotes.EnumerateAsync(entry.Id, new EnumerationQuery { MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false);
            if (written.Objects.Any(n => n.AuthorKind == BlackBoxNoteAuthorKindEnum.System && n.Body.StartsWith(sameCompletion, StringComparison.Ordinal))) return false;

            await _Service.ResolveAsync(_System, entry.Id, new BlackBoxResolveRequest { Resolution = BlackBoxResolutionEnum.Resolved, Note = note }, token).ConfigureAwait(false);
            await _Service.AddNoteAsync(_System, entry.Id, new BlackBoxNoteAddRequest { Body = note, AuthorKind = BlackBoxNoteAuthorKindEnum.System }, BlackBoxNoteAuthorKindEnum.System, token).ConfigureAwait(false);
            _Logging.Info(_Header + "resolved black box entry " + entry.Id + ": " + note);
            return true;
        }

        private async Task<string?> LandingCommitAsync(string missionId, CancellationToken token)
        {
            EnumerationResult<ArmadaEvent> events = await _Database.Events.EnumerateAsync(new EnumerationQuery { MissionId = missionId, EventType = _ReconciledEventType, MaxResults = 1 }, token).ConfigureAwait(false);
            if (events.Objects.Count == 0) return null;
            ArmadaEvent e = events.Objects[0];
            if (String.IsNullOrWhiteSpace(e.Payload)) return null;
            try
            {
                return JsonSerializer.Deserialize<LandingReconciliationEvidence>(e.Payload!)?.EvidenceCommit;
            }
            catch (JsonException ex)
            {
                _Logging.Debug(_Header + "could not read the reconciliation evidence of event " + e.Id + ": " + ex.Message);
                return null;
            }
        }

        #endregion
    }
}
