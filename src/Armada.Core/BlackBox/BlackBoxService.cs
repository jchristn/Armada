namespace Armada.Core.BlackBox
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.BlackBox.Storage;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Implementation of <see cref="IBlackBoxService"/>. Thread-safe.
    /// </summary>
    public class BlackBoxService : IBlackBoxService
    {
        #region Public-Members

        /// <summary>
        /// Runs recorded recovery and recommendation actions as the caller (the Admiral wires one that invokes the MCP tool
        /// handler), or null; confirmed runs then fail with BlackBoxActionsUnavailableException.
        /// </summary>
        public IBlackBoxActionExecutor? ActionExecutor { get; set; } = null;

        /// <summary>
        /// Told about every confirmed recovery run (recovery outcome tracking), or null. An observer that throws is
        /// logged and ignored.
        /// </summary>
        public IBlackBoxRecoveryObserver? RecoveryObserver { get; set; } = null;

        /// <summary>
        /// Authorization service used to check every recorded action against its tool's declared requirement
        /// (McpToolAuthorizationRegistry) before anything runs.
        /// </summary>
        public IAuthorizationService Authorization
        {
            get => _Authorization;
            set => _Authorization = value ?? new AuthorizationService();
        }

        /// <summary>
        /// Confirm tokens of dry runs (10-minute, single-use).
        /// </summary>
        public BlackBoxConfirmationStore Confirmations { get; } = new BlackBoxConfirmationStore();

        /// <summary>
        /// Redactor used for exported fixtures (the runtime's, with registered secrets).
        /// </summary>
        public BlackBoxRedactor Redactor
        {
            get => _Redactor;
            set => _Redactor = value ?? new BlackBoxRedactor();
        }

        #endregion

        #region Private-Members

        private readonly string _Header = "[BlackBoxService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly BlackBoxObjectRepository _Objects;
        private readonly BlackBoxBriefRenderer _Renderer;
        private readonly BlackBoxPipeline _Pipeline;
        private readonly BlackBoxGarbageCollector _Gc;
        private readonly BlackBoxSweeper _Sweeper;
        private readonly BlackBoxStoreFactory _Stores;
        private readonly BlackBoxStorageMigrator _Migrator;
        private readonly IBlackBoxEventSink _Events;
        private readonly LoggingModule _Logging;
        private IAuthorizationService _Authorization = new AuthorizationService();
        private BlackBoxRedactor _Redactor = new BlackBoxRedactor();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Armada settings.</param>
        /// <param name="objects">Object repository.</param>
        /// <param name="renderer">Brief renderer.</param>
        /// <param name="pipeline">Enrichment pipeline.</param>
        /// <param name="gc">Garbage collector.</param>
        /// <param name="sweeper">Sweeper.</param>
        /// <param name="stores">Store factory.</param>
        /// <param name="migrator">Storage migrator.</param>
        /// <param name="events">Event sink.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public BlackBoxService(DatabaseDriver database, ArmadaSettings settings, BlackBoxObjectRepository objects, BlackBoxBriefRenderer renderer, BlackBoxPipeline pipeline,
            BlackBoxGarbageCollector gc, BlackBoxSweeper sweeper, BlackBoxStoreFactory stores, BlackBoxStorageMigrator migrator, IBlackBoxEventSink events, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Objects = objects ?? throw new ArgumentNullException(nameof(objects));
            _Renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
            _Pipeline = pipeline ?? throw new ArgumentNullException(nameof(pipeline));
            _Gc = gc ?? throw new ArgumentNullException(nameof(gc));
            _Sweeper = sweeper ?? throw new ArgumentNullException(nameof(sweeper));
            _Stores = stores ?? throw new ArgumentNullException(nameof(stores));
            _Migrator = migrator ?? throw new ArgumentNullException(nameof(migrator));
            _Events = events ?? throw new ArgumentNullException(nameof(events));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<BlackBoxEntry> GetMissionEntryAsync(AuthContext caller, string missionId, bool includeRecord = true, CancellationToken token = default)
        {
            RequireCaller(caller);
            if (String.IsNullOrWhiteSpace(missionId)) throw new BlackBoxNotFoundException("No black box entry for that mission.");
            BlackBoxEntry? entry = await _Database.BlackBoxEntries.ReadCurrentByMissionAsync(missionId.Trim(), caller.IsAdmin ? null : caller.TenantId, token).ConfigureAwait(false);
            if (entry == null || !Visible(caller, entry)) throw new BlackBoxNotFoundException("No black box entry for mission " + missionId + ".");
            if (includeRecord) entry.Record = await LoadAnnotatedRecordAsync(entry, token).ConfigureAwait(false);
            return entry;
        }

        /// <inheritdoc />
        public async Task<BlackBoxEntry> GetVoyageEntryAsync(AuthContext caller, string voyageId, bool includeRecord = true, CancellationToken token = default)
        {
            RequireCaller(caller);
            if (String.IsNullOrWhiteSpace(voyageId)) throw new BlackBoxNotFoundException("No black box entry for that voyage.");
            BlackBoxEntry? entry = await _Database.BlackBoxEntries.ReadCurrentByVoyageAsync(voyageId.Trim(), caller.IsAdmin ? null : caller.TenantId, token).ConfigureAwait(false);
            if (entry == null || !Visible(caller, entry)) throw new BlackBoxNotFoundException("No black box entry for voyage " + voyageId + ".");
            if (includeRecord) entry.Record = await _Pipeline.LoadRecordAsync(entry, token).ConfigureAwait(false);
            return entry;
        }

        /// <inheritdoc />
        public async Task<BlackBoxEntry> GetEntryAsync(AuthContext caller, string entryId, bool includeRecord = true, CancellationToken token = default)
        {
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            if (includeRecord) entry.Record = await LoadAnnotatedRecordAsync(entry, token).ConfigureAwait(false);
            return entry;
        }

        /// <inheritdoc />
        public async Task<string> ResolveEntryIdAsync(AuthContext caller, string? missionId, string? voyageId, string? entryId, CancellationToken token = default)
        {
            if (!String.IsNullOrWhiteSpace(entryId)) return (await ReadVisibleAsync(caller, entryId!, token).ConfigureAwait(false)).Id;
            if (!String.IsNullOrWhiteSpace(missionId)) return (await GetMissionEntryAsync(caller, missionId!, false, token).ConfigureAwait(false)).Id;
            if (!String.IsNullOrWhiteSpace(voyageId)) return (await GetVoyageEntryAsync(caller, voyageId!, false, token).ConfigureAwait(false)).Id;
            throw new ArgumentException("Give a missionId, voyageId or entryId.");
        }

        /// <inheritdoc />
        public async Task<BlackBoxDigest> GetDigestAsync(AuthContext caller, string entryId, CancellationToken token = default)
        {
            BlackBoxEntry entry = await GetEntryAsync(caller, entryId, true, token).ConfigureAwait(false);
            BlackBoxRecord r = entry.Record!;
            BlackBoxMechanism? m = r.Mechanism;
            string? mechanism = m == null ? null
                : m.ExceptionType != null ? m.ExceptionType + ": " + BlackBoxLimits.Clip(m.ExceptionMessage, 200)
                : m.FailingCommand != null ? "Command `" + m.FailingCommand + "` exited " + (m.CommandExitCode?.ToString() ?? "?")
                : m.GitOperation != null ? "git " + m.GitOperation + " failed"
                : m.ExitCode.HasValue ? "Agent exited " + m.ExitCode.Value
                : null;
            return new BlackBoxDigest
            {
                EntryId = entry.Id,
                SubjectType = entry.SubjectType,
                MissionId = entry.MissionId,
                VoyageId = entry.VoyageId,
                Title = entry.MissionTitle,
                VesselName = entry.VesselName,
                Attempt = entry.Attempt,
                CaptureMode = entry.CaptureMode,
                State = entry.State,
                Phase = entry.Phase,
                Step = entry.Step,
                Host = r.Site?.Host,
                SourceFile = r.Site?.SourceFile,
                SourceLine = r.Site?.SourceLine,
                Method = r.Site?.Method,
                Kind = entry.FailureKind,
                Reason = BlackBoxLimits.Clip(r.Classification?.RawReason ?? entry.ReasonExcerpt, BlackBoxLimits.MaxReasonExcerptChars),
                Mechanism = BlackBoxLimits.Clip(mechanism, BlackBoxLimits.MaxReasonExcerptChars),
                StatusBefore = entry.StatusBefore,
                StatusAfter = entry.StatusAfter,
                Triage = r.Analysis?.Triage?.Verdict ?? entry.Triage,
                TriageConfidence = r.Analysis?.Triage?.Confidence,
                TriageSuspected = r.Analysis?.Triage?.Suspected ?? false,
                ResilienceInScope = r.Analysis?.Resilience?.InScope ?? BlackBoxResilienceScope.InScope(r),
                SelfHealable = r.Analysis?.Resilience?.SelfHealable ?? BlackBoxSelfHealableEnum.Unknown,
                SelfHealingProposal = BlackBoxLimits.Clip(r.Analysis?.Resilience?.SelfHealingProposal, BlackBoxLimits.MaxReasonExcerptChars),
                DetectionGap = BlackBoxLimits.Clip(r.Analysis?.Resilience?.DetectionGap, BlackBoxLimits.MaxReasonExcerptChars),
                ResilienceSeverity = r.Analysis?.Resilience?.Severity ?? BlackBoxSeverityEnum.Low,
                TopProposedChange = CompactChange(r.Analysis?.Resilience?.ProposedChanges.OrderBy(c => c.Rank).FirstOrDefault()),
                Summary = r.Analysis?.Summary,
                Why = r.Analysis?.Why.Take(3).ToList() ?? new List<BlackBoxFinding>(),
                RecoveryPaths = r.Analysis?.RecoveryPaths.OrderBy(p => p.Rank).Take(3).ToList() ?? new List<BlackBoxRecoveryPath>(),
                ConflictedFileTotal = r.Conflict == null ? 0 : Math.Max(r.Conflict.ConflictedFileTotal, r.Conflict.ConflictedFiles.Count),
                ObjectCount = entry.ObjectCount,
                Resolution = entry.Resolution,
                CreatedUtc = entry.CreatedUtc
            };
        }

        /// <inheritdoc />
        public async Task<BlackBoxRecord> GetRecordAsync(AuthContext caller, string entryId, CancellationToken token = default)
        {
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            return await LoadAnnotatedRecordAsync(entry, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<BlackBoxSectionResult> GetSectionAsync(AuthContext caller, string entryId, BlackBoxSectionEnum section, CancellationToken token = default)
        {
            if (section == BlackBoxSectionEnum.Unknown) throw new ArgumentException("Unknown section.", nameof(section));
            BlackBoxRecord full = await GetRecordAsync(caller, entryId, token).ConfigureAwait(false);
            BlackBoxRecord part = new BlackBoxRecord
            {
                EntryId = full.EntryId,
                SchemaVersion = full.SchemaVersion,
                RulesVersion = full.RulesVersion,
                CaptureMode = full.CaptureMode,
                State = full.State,
                CreatedUtc = full.CreatedUtc
            };
            switch (section)
            {
                case BlackBoxSectionEnum.Subject: part.Subject = full.Subject; break;
                case BlackBoxSectionEnum.Status: part.Status = full.Status; break;
                case BlackBoxSectionEnum.Site: part.Site = full.Site; break;
                case BlackBoxSectionEnum.Mechanism: part.Mechanism = full.Mechanism; break;
                case BlackBoxSectionEnum.Classification: part.Classification = full.Classification; break;
                case BlackBoxSectionEnum.Workspace: part.Workspace = full.Workspace; break;
                case BlackBoxSectionEnum.Conflict: part.Conflict = full.Conflict; break;
                case BlackBoxSectionEnum.Scope: part.Scope = full.Scope; break;
                case BlackBoxSectionEnum.Configuration: part.Configuration = full.Configuration; break;
                case BlackBoxSectionEnum.Attempts: part.Attempts = full.Attempts; break;
                case BlackBoxSectionEnum.Evidence: part.Evidence = full.Evidence; break;
                case BlackBoxSectionEnum.Analysis: part.Analysis = full.Analysis; break;
                case BlackBoxSectionEnum.Related: part.Related = full.Related; break;
                case BlackBoxSectionEnum.Voyage: part.Voyage = full.Voyage; break;
                case BlackBoxSectionEnum.Redaction: part.Redaction = full.Redaction; break;
                case BlackBoxSectionEnum.Truncation: part.Truncation = full.Truncation; break;
                case BlackBoxSectionEnum.Resilience: part.Analysis = new BlackBoxAnalysis { Resilience = full.Analysis?.Resilience, Triage = full.Analysis?.Triage }; break;
                case BlackBoxSectionEnum.Handoff: part.Handoff = full.Handoff; break;
            }
            return new BlackBoxSectionResult { EntryId = full.EntryId, Section = section, Record = part };
        }

        /// <inheritdoc />
        public async Task<string> GetBriefAsync(AuthContext caller, string entryId, bool redactHosts = false, CancellationToken token = default)
        {
            BlackBoxEntry entry = await GetEntryAsync(caller, entryId, true, token).ConfigureAwait(false);
            List<string> notes = await NotesForBriefAsync(entry, token).ConfigureAwait(false);
            string brief = _Renderer.Render(entry, entry.Record, redactHosts);
            if (notes.Count == 0) return brief;
            StringBuilder sb = new StringBuilder(brief.TrimEnd()).Append("\n\n## Notes\n\n");
            foreach (string note in notes) sb.Append("- ").Append(note.Replace('\n', ' ')).Append('\n');
            string withNotes = sb.ToString();
            return Encoding.UTF8.GetByteCount(withNotes) <= _Renderer.MaxBytes ? withNotes : brief;
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<BlackBoxEntrySummary>> EnumerateMissionEntriesAsync(AuthContext caller, string missionId, EnumerationQuery? query, CancellationToken token = default)
        {
            RequireCaller(caller);
            if (String.IsNullOrWhiteSpace(missionId)) throw new ArgumentNullException(nameof(missionId));
            EnumerationQuery page = query ?? new EnumerationQuery();
            BlackBoxEnumerateRequest request = new BlackBoxEnumerateRequest
            {
                MissionId = missionId.Trim(),
                SubjectType = BlackBoxSubjectTypeEnum.Mission,
                Order = page.Order
            };
            request.CopyPagingFrom(page);
            return await EnumerateAsync(caller, request, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<BlackBoxEntrySummary>> EnumerateAsync(AuthContext caller, BlackBoxEnumerateRequest? query, CancellationToken token = default)
        {
            RequireCaller(caller);
            BlackBoxEnumerateRequest scoped = Scope(caller, query ?? new BlackBoxEnumerateRequest());
            scoped.SearchText = query?.SearchText;
            EnumerationResult<BlackBoxEntry> page = await _Database.BlackBoxEntries.EnumerateAsync(scoped, token).ConfigureAwait(false);
            return Map(page, Summarize);
        }

        /// <inheritdoc />
        public Task<EnumerationResult<BlackBoxEntrySummary>> SearchAsync(AuthContext caller, BlackBoxSearchRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            string q = (request.Query ?? String.Empty).Trim();
            if (q.Length == 0) throw new ArgumentException("Query is required.", nameof(request));
            if (q.Length > BlackBoxLimits.MaxSearchQueryChars) throw new ArgumentException("Query must be at most " + BlackBoxLimits.MaxSearchQueryChars + " characters.", nameof(request));
            request.SearchText = q;
            return EnumerateAsync(caller, request, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<BlackBoxObjectSummary>> EnumerateObjectsAsync(AuthContext caller, string entryId, EnumerationQuery? query, CancellationToken token = default)
        {
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            EnumerationResult<BlackBoxObject> page = await _Database.BlackBoxObjects.EnumerateAsync(entry.Id, query ?? new EnumerationQuery(), token).ConfigureAwait(false);
            return Map(page, SummarizeObject);
        }

        /// <inheritdoc />
        public async Task<BlackBoxObjectReadResult> ReadObjectAsync(AuthContext caller, string entryId, string name, long offset = 0, long? length = null, CancellationToken token = default)
        {
            if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset), "offset must not be negative.");
            if (length.HasValue && (length.Value < 1 || length.Value > BlackBoxLimits.MaxRestChunkBytes)) throw new ArgumentOutOfRangeException(nameof(length), "length must be 1 to " + BlackBoxLimits.MaxRestChunkBytes + ".");
            if (String.IsNullOrWhiteSpace(name)) throw new BlackBoxNotFoundException("Object name is required.");
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            return await _Objects.ReadAsync(entry, name.Trim(), offset, length ?? BlackBoxLimits.MaxRestChunkBytes, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<BlackBoxObjectChunk> ReadObjectChunkAsync(AuthContext caller, string entryId, string name, long offset = 0, int? length = null, CancellationToken token = default)
        {
            if (length.HasValue && (length.Value < 1 || length.Value > BlackBoxLimits.MaxMcpChunkBytes)) throw new ArgumentOutOfRangeException(nameof(length), "length must be 1 to " + BlackBoxLimits.MaxMcpChunkBytes + ".");
            BlackBoxObjectReadResult read = await ReadObjectAsync(caller, entryId, name, offset, length ?? BlackBoxLimits.MaxMcpChunkBytes, token).ConfigureAwait(false);
            bool text = IsText(read.Object.ContentType);
            byte[] data = read.Data;
            if (text && offset + data.LongLength < read.TotalBytes) data = TrimToUtf8Boundary(data);
            long next = offset + data.LongLength;
            return new BlackBoxObjectChunk
            {
                EntryId = read.Object.EntryId,
                Name = read.Object.Name,
                ContentType = read.Object.ContentType,
                Offset = offset,
                Length = data.LongLength,
                TotalBytes = read.TotalBytes,
                NextOffset = next < read.TotalBytes && data.LongLength > 0 ? next : (long?)null,
                Encoding = text ? "utf-8" : "base64",
                Content = text ? Encoding.UTF8.GetString(data) : Convert.ToBase64String(data),
                Sha256 = read.Object.Sha256
            };
        }

        /// <inheritdoc />
        public async Task<byte[]> DownloadAsync(AuthContext caller, string entryId, CancellationToken token = default)
        {
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            BlackBoxDownloadManifest manifest = new BlackBoxDownloadManifest
            {
                EntryId = entry.Id,
                SchemaVersion = entry.SchemaVersion,
                MissionId = entry.MissionId,
                VoyageId = entry.VoyageId,
                ArmadaVersion = entry.ArmadaVersion,
                CreatedUtc = entry.CreatedUtc,
                GeneratedUtc = DateTime.UtcNow
            };
            using (MemoryStream buffer = new MemoryStream())
            {
                using (ZipArchive zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
                {
                    EnumerationQuery query = new EnumerationQuery { MaxResults = 100 };
                    while (manifest.Objects.Count + manifest.MissingObjects.Count < BlackBoxLimits.MaxObjectsPerEntry)
                    {
                        EnumerationResult<BlackBoxObject> objects = await _Database.BlackBoxObjects.EnumerateAsync(entry.Id, query, token).ConfigureAwait(false);
                        foreach (BlackBoxObject obj in objects.Objects)
                        {
                            try
                            {
                                BlackBoxObjectReadResult read = await _Objects.ReadAsync(entry, obj.Name, 0, null, token).ConfigureAwait(false);
                                ZipArchiveEntry file = zip.CreateEntry(obj.Name, CompressionLevel.Optimal);
                                using (Stream stream = file.Open()) await stream.WriteAsync(read.Data, 0, read.Data.Length, token).ConfigureAwait(false);
                                if (manifest.Objects.Count < BlackBoxLimits.MaxObjectsPerEntry) manifest.Objects.Add(SummarizeObject(obj));
                            }
                            catch (BlackBoxException e)
                            {
                                _Logging.Warn(_Header + "download of " + entry.Id + " skipped " + obj.Name + ": " + e.Message);
                                if (manifest.MissingObjects.Count < BlackBoxLimits.MaxObjectsPerEntry) manifest.MissingObjects.Add(obj.Name);
                            }
                        }
                        if (!query.MoveNext(objects)) break;
                    }
                    ZipArchiveEntry manifestEntry = zip.CreateEntry(BlackBoxObjectNames.Manifest, CompressionLevel.Optimal);
                    byte[] manifestBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(manifest, BlackBoxJson.Options));
                    using (Stream stream = manifestEntry.Open()) await stream.WriteAsync(manifestBytes, 0, manifestBytes.Length, token).ConfigureAwait(false);
                }
                return buffer.ToArray();
            }
        }

        /// <inheritdoc />
        public async Task<BlackBoxNote> AddNoteAsync(AuthContext caller, string entryId, BlackBoxNoteAddRequest request, BlackBoxNoteAuthorKindEnum defaultAuthor = BlackBoxNoteAuthorKindEnum.Operator, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            string body = (request.Body ?? String.Empty).Trim();
            if (body.Length == 0) throw new ArgumentException("Body is required.", nameof(request));
            if (body.Length > BlackBoxLimits.MaxNoteChars) throw new ArgumentException("Body must be at most " + BlackBoxLimits.MaxNoteChars + " characters.", nameof(request));
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            BlackBoxNoteAuthorKindEnum author = request.AuthorKind.HasValue && request.AuthorKind.Value != BlackBoxNoteAuthorKindEnum.Unknown ? request.AuthorKind.Value : defaultAuthor;
            BlackBoxNote note = new BlackBoxNote { EntryId = entry.Id, TenantId = entry.TenantId, UserId = caller.UserId, AuthorKind = author, Body = body, CreatedUtc = DateTime.UtcNow };
            return await _Database.BlackBoxNotes.CreateAsync(note, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<BlackBoxNote>> EnumerateNotesAsync(AuthContext caller, string entryId, EnumerationQuery? query, CancellationToken token = default)
        {
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            return await _Database.BlackBoxNotes.EnumerateAsync(entry.Id, query ?? new EnumerationQuery(), token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<BlackBoxEntry> ResolveAsync(AuthContext caller, string entryId, BlackBoxResolveRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Resolution == BlackBoxResolutionEnum.Unknown) throw new ArgumentException("Resolution must be Open, Resolved, Duplicate, WontFix or ArmadaFixed.", nameof(request));
            if (request.Note != null && request.Note.Length > BlackBoxLimits.MaxResolutionNoteChars) throw new ArgumentException("Note must be at most " + BlackBoxLimits.MaxResolutionNoteChars + " characters.", nameof(request));
            if (request.Link != null && request.Link.Length > BlackBoxLimits.MaxResolutionLinkChars) throw new ArgumentException("Link must be at most " + BlackBoxLimits.MaxResolutionLinkChars + " characters.", nameof(request));
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            entry.Resolution = request.Resolution;
            entry.ResolutionNote = String.IsNullOrWhiteSpace(request.Note) ? null : request.Note!.Trim();
            entry.ResolutionLink = String.IsNullOrWhiteSpace(request.Link) ? null : request.Link!.Trim();
            entry.ResolvedUtc = request.Resolution == BlackBoxResolutionEnum.Open ? null : DateTime.UtcNow;
            entry.ExpiresUtc = await ExpiryAsync(entry, token).ConfigureAwait(false);
            await _Database.BlackBoxEntries.UpdateResolutionAsync(entry.Id, entry.Resolution, entry.ResolutionNote, entry.ResolutionLink, entry.ResolvedUtc, entry.ExpiresUtc, token).ConfigureAwait(false);
            await _Events.EmitAsync(BlackBoxEventTypes.Resolved, "Black box entry " + entry.Id + " set to " + entry.Resolution, entry.TenantId, entry.Id, entry.MissionId, entry.VoyageId, entry.VesselId,
                new BlackBoxResolvedPayload { EntryId = entry.Id, MissionId = entry.MissionId, VoyageId = entry.VoyageId, Resolution = entry.Resolution }, token).ConfigureAwait(false);
            return (await _Database.BlackBoxEntries.ReadAsync(entry.Id, null, false, token).ConfigureAwait(false)) ?? entry;
        }

        /// <inheritdoc />
        public async Task<BlackBoxEntry> PinAsync(AuthContext caller, string entryId, bool pinned, CancellationToken token = default)
        {
            BlackBoxEntry entry;
            // Not while garbage collection deletes it: a pin is answered only when the entry stays.
            using (await _Gc.EntryLocks.AcquireAsync(entryId, token).ConfigureAwait(false))
            {
                entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
                entry.Pinned = pinned;
                entry.ExpiresUtc = await ExpiryAsync(entry, token).ConfigureAwait(false);
                await _Database.BlackBoxEntries.UpdatePinnedAsync(entry.Id, pinned, entry.ExpiresUtc, token).ConfigureAwait(false);
            }
            return (await _Database.BlackBoxEntries.ReadAsync(entry.Id, null, false, token).ConfigureAwait(false)) ?? entry;
        }

        /// <inheritdoc />
        public async Task<BlackBoxDeleteResult> DeleteAsync(AuthContext caller, string entryId, CancellationToken token = default)
        {
            BlackBoxDeleteManyRequest request = new BlackBoxDeleteManyRequest();
            request.Ids.Add(entryId);
            BlackBoxDeleteResult result = await DeleteManyAsync(caller, request, token).ConfigureAwait(false);
            if (result.Deleted == 0 && result.Pending == 0) throw new BlackBoxNotFoundException("Black box entry " + entryId + " not found.");
            return result;
        }

        /// <inheritdoc />
        public async Task<BlackBoxDeleteResult> DeleteManyAsync(AuthContext caller, BlackBoxDeleteManyRequest request, CancellationToken token = default)
        {
            RequireCaller(caller);
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionLimits.RequireRequestItems(request.Ids, "Ids");
            BlackBoxDeleteResult result = new BlackBoxDeleteResult { Requested = request.Ids.Count };
            foreach (string id in request.Ids.Where(i => !String.IsNullOrWhiteSpace(i)).Select(i => i.Trim()).Distinct(StringComparer.Ordinal))
            {
                BlackBoxEntry? entry = await _Database.BlackBoxEntries.ReadAsync(id, caller.IsAdmin ? null : caller.TenantId, true, token).ConfigureAwait(false);
                if (entry == null || !Visible(caller, entry))
                {
                    result.Skipped.Add(id);
                    continue;
                }
                BlackBoxEntryDeleteResult deleted = await _Gc.DeleteEntryAsync(entry, "Manual", token).ConfigureAwait(false);
                if (deleted.Deleted)
                {
                    result.Deleted++;
                    result.BytesFreed += deleted.BytesFreed;
                }
                else
                {
                    result.Pending++;
                    result.Skipped.Add(id);
                }
            }
            return result;
        }

        /// <inheritdoc />
        public async Task<BlackBoxPurgeResult> PurgeAsync(AuthContext caller, BlackBoxPurgeRequest request, CancellationToken token = default)
        {
            RequireCaller(caller);
            if (request == null) throw new ArgumentNullException(nameof(request));
            int max = Math.Clamp(request.MaxEntries, 1, 100000);
            BlackBoxEnumerateRequest filter = Scope(caller, request);
            filter.Order = EnumerationOrderEnum.CreatedAscending;
            if (!request.IncludePinned) filter.Pinned = false;
            BlackBoxPurgeResult result = new BlackBoxPurgeResult { DryRun = request.DryRun };
            result.Matched = await _Database.BlackBoxEntries.CountAsync(filter, token).ConfigureAwait(false);
            if (!request.IncludePinned)
            {
                BlackBoxEnumerateRequest pinned = Scope(caller, request);
                pinned.Pinned = true;
                result.SkippedPinned = (int)Math.Min(Int32.MaxValue, await _Database.BlackBoxEntries.CountAsync(pinned, token).ConfigureAwait(false));
            }
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int skip = 0;
            int processed = 0;
            while (processed < max)
            {
                int batchSize = Math.Min(200, max - processed);
                filter.Skip = skip;
                filter.MaxResults = batchSize;
                EnumerationResult<BlackBoxEntry> batch = await _Database.BlackBoxEntries.EnumerateAsync(filter, token).ConfigureAwait(false);
                List<BlackBoxEntry> fresh = batch.Objects.Where(e => seen.Add(e.Id)).ToList();
                if (fresh.Count == 0) break;
                foreach (BlackBoxEntry entry in fresh)
                {
                    if (processed >= max) break;
                    processed++;
                    if (result.SampleEntryIds.Count < BlackBoxLimits.MaxSampleIds) result.SampleEntryIds.Add(entry.Id);
                    if (request.DryRun)
                    {
                        result.BytesFreed += entry.TotalBytes;
                        continue;
                    }
                    BlackBoxEntryDeleteResult deleted = await _Gc.DeleteEntryAsync(entry, "Purge", token).ConfigureAwait(false);
                    if (deleted.Deleted) { result.Deleted++; result.BytesFreed += deleted.BytesFreed; }
                    else if (deleted.Pending) result.Pending++;
                    else result.SkippedPinned++;
                }
                if (request.DryRun) skip += batchSize;
            }
            return result;
        }

        /// <inheritdoc />
        public Task<BlackBoxGcReport> RunGcAsync(AuthContext caller, BlackBoxGcRunRequest? request, CancellationToken token = default)
        {
            RequireCaller(caller);
            return _Gc.RunAsync(request?.DryRun ?? false, token);
        }

        /// <inheritdoc />
        public async Task<BlackBoxRetentionStatus> GetRetentionStatusAsync(AuthContext caller, CancellationToken token = default)
        {
            RequireCaller(caller);
            string? tenant = caller.IsAdmin ? null : caller.TenantId;
            BlackBoxRetentionStatus status = new BlackBoxRetentionStatus { Policy = _Settings.BlackBox.Retention, LastRun = caller.IsAdmin ? _Gc.LastReport : OwnView(_Gc.LastReport), NextRunUtc = _Gc.NextRunUtc };
            status.TotalEntries = await _Database.BlackBoxEntries.CountAsync(new BlackBoxEnumerateRequest { TenantId = tenant }, token).ConfigureAwait(false);
            status.PinnedEntries = await _Database.BlackBoxEntries.CountAsync(new BlackBoxEnumerateRequest { TenantId = tenant, Pinned = true }, token).ConfigureAwait(false);
            status.DeletingEntries = await _Database.BlackBoxEntries.CountAsync(new BlackBoxEnumerateRequest { TenantId = tenant, State = BlackBoxStateEnum.Deleting }, token).ConfigureAwait(false);
            status.TotalBytes = await _Database.BlackBoxEntries.SumBytesAsync(tenant, null, token).ConfigureAwait(false);
            EnumerationQuery query = new EnumerationQuery { MaxResults = caller.IsAdmin ? 1 : 1000 };
            DateTime now = DateTime.UtcNow;
            while (true)
            {
                EnumerationResult<BlackBoxEntry> expired = await _Database.BlackBoxEntries.EnumerateExpiredAsync(now, _Settings.BlackBox.Retention.KeepLatestPerMission, query, token).ConfigureAwait(false);
                if (caller.IsAdmin)
                {
                    status.ExpiredEntries = expired.TotalRecords;
                    return status;
                }

                status.ExpiredEntries += expired.Objects.Count(e => String.Equals(e.TenantId, tenant, StringComparison.Ordinal));
                if (!query.MoveNext(expired)) return status;
            }
        }

        /// <inheritdoc />
        public async Task<BlackBoxStorageStatus> GetStorageStatusAsync(AuthContext caller, CancellationToken token = default)
        {
            RequireCaller(caller);
            BlackBoxStorageStatus status = new BlackBoxStorageStatus { Target = _Settings.BlackBox.Storage.Target, FallbackToDatabase = _Settings.BlackBox.Storage.FallbackToDatabase };
            try
            {
                status.Health = await _Stores.GetConfigured().CheckHealthAsync(token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is NotSupportedException || e is BlackBoxStoreUnavailableException)
            {
                status.Health = new BlackBoxStoreHealth { Target = status.Target, Healthy = false, Message = e.Message, CheckedUtc = DateTime.UtcNow };
            }
            List<BlackBoxStorageTargetUsage> usage = await _Database.BlackBoxEntries.SumBytesByTargetAsync(caller.IsAdmin ? null : caller.TenantId, token).ConfigureAwait(false);
            if (caller.IsAdmin) BlackBoxMetrics.SetBytes(usage);
            status.Usage = usage.Take(7).ToList();
            status.ActiveMigrationId = _Migrator.ActiveJobId;
            if (status.ActiveMigrationId == null && caller.IsAdmin)
            {
                EnumerationResult<BlackBoxStorageMigrationJob> active = await _Database.BlackBoxMigrations.EnumerateActiveAsync(new EnumerationQuery { MaxResults = 1 }, token).ConfigureAwait(false);
                status.ActiveMigrationId = active.Objects.FirstOrDefault()?.Id;
            }
            return status;
        }

        /// <inheritdoc />
        public async Task<BlackBoxStorageMigrationJob> StartStorageMigrationAsync(AuthContext caller, BlackBoxStorageMigrationRequest request, CancellationToken token = default)
        {
            RequireAdmin(caller);
            if (request == null) throw new ArgumentNullException(nameof(request));
            return await _Migrator.StartAsync(request, true, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<BlackBoxStorageMigrationJob> GetStorageMigrationAsync(AuthContext caller, string migrationId, CancellationToken token = default)
        {
            RequireAdmin(caller);
            if (String.IsNullOrWhiteSpace(migrationId)) throw new BlackBoxNotFoundException("Black box storage migration not found.");
            return await _Migrator.GetAsync(migrationId.Trim(), token).ConfigureAwait(false)
                ?? throw new BlackBoxNotFoundException("Black box storage migration " + migrationId + " not found.");
        }

        /// <inheritdoc />
        public Task<BlackBoxBackfillResult> BackfillAsync(AuthContext caller, BlackBoxBackfillRequest? request, CancellationToken token = default)
        {
            RequireCaller(caller);
            BlackBoxBackfillRequest r = request ?? new BlackBoxBackfillRequest();
            return _Sweeper.BackfillAsync(r.Since, r.MaxSubjects, token);
        }

        /// <inheritdoc />
        public async Task<BlackBoxEntry> ReanalyzeAsync(AuthContext caller, string entryId, CancellationToken token = default)
        {
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            BlackBoxEntry? updated = await _Pipeline.ProcessAsync(entry.Id, token).ConfigureAwait(false);
            return updated ?? throw new BlackBoxNotFoundException("Black box entry " + entryId + " not found.");
        }

        /// <inheritdoc />
        public async Task<BlackBoxRecoveryRunResult> RunRecoveryAsync(AuthContext caller, string entryId, string pathId, BlackBoxRecoveryRunRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(pathId)) throw new ArgumentException("pathId is required.", nameof(pathId));
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            BlackBoxRecord record = await _Pipeline.LoadRecordAsync(entry, token).ConfigureAwait(false);
            BlackBoxRecoveryPath path = record.Analysis?.RecoveryPaths.FirstOrDefault(p => String.Equals(p.Id, pathId.Trim(), StringComparison.Ordinal))
                ?? throw new BlackBoxNotFoundException("Recovery path " + pathId + " is not recorded on black box entry " + entry.Id + ".");
            // A path linked to a runbook starts the runbook instead of running its own tool steps.
            List<BlackBoxRecoveryStep> plan = !String.IsNullOrEmpty(path.RunbookId)
                ? BlackBoxRunbookLinker.RunbookPlan(entry, path)
                : path.Steps.OrderBy(s => s.Order).Take(BlackBoxLimits.MaxRecoverySteps).ToList();
            foreach (BlackBoxRecoveryStep step in plan.Where(s => s.Action != null)) ValidateAction(entry, record, step.Action!, "Recovery path " + path.Id + " step " + step.Order);
            foreach (BlackBoxRecoveryStep step in plan.Where(s => s.Action != null)) AuthorizeAction(caller, step.Action!, "Recovery path " + path.Id + " step " + step.Order);
            string version = await SubjectVersionAsync(entry, false, token).ConfigureAwait(false);
            string planHash = PlanHash(plan.Select(s => s.Action != null ? BlackBoxRuleTemplate.McpCommand(s.Action) : "manual:" + s.Description));
            bool dataLoss = path.DataLossRisk || plan.Any(s => s.DataLossRisk);

            BlackBoxRecoveryRunResult result = new BlackBoxRecoveryRunResult { EntryId = entry.Id, PathId = path.Id, Plan = plan };
            List<string> unmet = await UnmetPreconditionsAsync(entry, record, plan, token).ConfigureAwait(false);
            if (request.DryRun && unmet.Count > 0)
            {
                result.DryRun = true;
                result.Refused = true;
                result.Succeeded = false;
                result.UnmetPreconditions = unmet;
                result.Message = "Recovery path " + path.Id + " cannot run now, so no confirm token was issued: " + String.Join(" ", unmet) + " Check the " + (entry.MissionId != null ? "mission" : "voyage") + "'s current state.";
                await EmitRecoveryAsync(entry, path.Id, null, true, false, 0, 0, caller, token).ConfigureAwait(false);
                return result;
            }

            if (request.DryRun)
            {
                BlackBoxPendingConfirmation pending = Confirmations.Issue(BlackBoxConfirmationStore.RecoveryKind, entry.Id, path.Id, version, planHash, caller);
                result.DryRun = true;
                result.Succeeded = true;
                result.ConfirmToken = pending.Token;
                result.ConfirmTokenExpiresUtc = pending.ExpiresUtc;
                result.Message = "Would run: " + DescribePlan(plan) + ". Confirm with confirmToken before " + pending.ExpiresUtc.ToString("u") + (dataLoss ? "; this path has data-loss risk, so confirm with acknowledgeDataLoss=true only after the user agrees." : ".");
                await EmitRecoveryAsync(entry, path.Id, null, true, true, 0, 0, caller, token).ConfigureAwait(false);
                return result;
            }

            if (String.IsNullOrWhiteSpace(request.ConfirmToken)) throw new BlackBoxConfirmationException("A confirmToken is required: do a dry run of this recovery path first (dryRun true) and confirm with the token it returns.");
            if (dataLoss && !request.AcknowledgeDataLoss) throw new BlackBoxConfirmationException("Recovery path " + path.Id + " can lose work; confirm again with acknowledgeDataLoss=true after the user agrees.");
            BlackBoxPendingConfirmation confirmed = Confirmations.Consume(request.ConfirmToken, BlackBoxConfirmationStore.RecoveryKind, entry.Id, path.Id, caller);
            if (!String.Equals(confirmed.SubjectVersion, version, StringComparison.Ordinal))
                throw new BlackBoxConfirmationException("The " + (entry.MissionId != null ? "mission" : "voyage") + " changed since the dry run; check its state and run a new dry run.");
            if (!String.Equals(confirmed.PlanHash, planHash, StringComparison.Ordinal))
                throw new BlackBoxConfirmationException("Recovery path " + path.Id + " changed since the dry run (the entry was re-analyzed); run a new dry run.");
            if (unmet.Count > 0)
            {
                result.Refused = true;
                result.Succeeded = false;
                result.UnmetPreconditions = unmet;
                foreach (BlackBoxRecoveryStep step in plan)
                    result.StepResults.Add(new BlackBoxRecoveryStepResult { Order = step.Order, Tool = step.Action?.Tool, Succeeded = false, Message = "Not run: the path's preconditions are not met." });
                result.Message = "Recovery path " + path.Id + " was refused and nothing ran: " + String.Join(" ", unmet);
                await AnnotateAsync(caller, entry, "Refused recovery path " + path.Id + " (" + path.Title + "): " + BlackBoxLimits.Clip(String.Join(" ", unmet), 600), request.AuthorKind, token).ConfigureAwait(false);
                await EmitRecoveryAsync(entry, path.Id, null, false, false, 0, 0, caller, token).ConfigureAwait(false);
                return result;
            }

            IBlackBoxActionExecutor executor = ActionExecutor ?? throw new BlackBoxActionsUnavailableException("Running black box recovery actions is not available on this host (no action executor is wired); follow the steps by hand.");

            bool failed = false;
            int ran = 0;
            int failures = 0;
            foreach (BlackBoxRecoveryStep step in plan)
            {
                BlackBoxRecoveryStepResult stepResult;
                if (failed)
                {
                    stepResult = new BlackBoxRecoveryStepResult { Order = step.Order, Tool = step.Action?.Tool, Succeeded = false, Message = "Not run: an earlier step failed." };
                }
                else if (step.Action == null)
                {
                    stepResult = new BlackBoxRecoveryStepResult { Order = step.Order, Succeeded = true, Message = "Manual step, not run by Armada: " + step.Description };
                }
                else
                {
                    stepResult = await ExecuteAsync(executor, caller, step.Action, token).ConfigureAwait(false);
                    stepResult.Order = step.Order;
                    ran++;
                    if (!stepResult.Succeeded) { failed = true; failures++; }
                }
                result.StepResults.Add(stepResult);
            }
            result.Succeeded = !failed;
            result.Message = (failed ? "Recovery path " + path.Id + " stopped at a failed step." : "Recovery path " + path.Id + " ran.") + " " + ran + " of " + plan.Count(s => s.Action != null) + " Armada steps ran.";
            string note = "Ran recovery path " + path.Id + " (" + path.Title + "): " + (result.Succeeded ? "succeeded" : "failed") + ". "
                + String.Join(" ", result.StepResults.Select(r => r.Order + ". " + (r.Tool ?? "manual") + ": " + (r.Succeeded ? "ok" : "failed") + (String.IsNullOrWhiteSpace(r.Message) ? String.Empty : " (" + BlackBoxLimits.Clip(r.Message!.Replace('\n', ' '), 300) + ")")));
            await AnnotateAsync(caller, entry, note, request.AuthorKind, token).ConfigureAwait(false);
            await EmitRecoveryAsync(entry, path.Id, null, false, result.Succeeded, ran, failures, caller, token).ConfigureAwait(false);
            IBlackBoxRecoveryObserver? observer = RecoveryObserver;
            if (observer != null)
            {
                try
                {
                    await observer.OnRecoveryRunAsync(caller, entry, path, result, token).ConfigureAwait(false);
                }
                catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "recovery observer failed for " + entry.Id + " path " + path.Id + ": " + e.Message);
                }
            }
            return result;
        }

        /// <inheritdoc />
        public async Task<BlackBoxRecommendationApplyResult> ApplyRecommendationAsync(AuthContext caller, string entryId, string recommendationId, BlackBoxRecommendationApplyRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(recommendationId)) throw new ArgumentException("recommendationId is required.", nameof(recommendationId));
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            BlackBoxRecord record = await _Pipeline.LoadRecordAsync(entry, token).ConfigureAwait(false);
            BlackBoxConfigRecommendation rec = record.Analysis?.ConfigRecommendations.FirstOrDefault(r => String.Equals(r.Id, recommendationId.Trim(), StringComparison.Ordinal))
                ?? throw new BlackBoxNotFoundException("Recommendation " + recommendationId + " is not recorded on black box entry " + entry.Id + ".");
            if (rec.ApplyAction == null) throw new ArgumentException("Recommendation " + rec.Id + " is advice only and cannot be applied automatically: " + (rec.HowToApply ?? rec.Rationale ?? "apply it by hand."), nameof(recommendationId));
            ValidateAction(entry, record, rec.ApplyAction, "Recommendation " + rec.Id);
            AuthorizeAction(caller, rec.ApplyAction, "Recommendation " + rec.Id);
            string version = await SubjectVersionAsync(entry, true, token).ConfigureAwait(false);
            string planHash = PlanHash(new[] { BlackBoxRuleTemplate.McpCommand(rec.ApplyAction) });

            BlackBoxRecommendationApplyResult result = new BlackBoxRecommendationApplyResult { EntryId = entry.Id, RecommendationId = rec.Id, Action = rec.ApplyAction };
            if (request.DryRun)
            {
                BlackBoxPendingConfirmation pending = Confirmations.Issue(BlackBoxConfirmationStore.RecommendationKind, entry.Id, rec.Id, version, planHash, caller);
                result.DryRun = true;
                result.Succeeded = true;
                result.ConfirmToken = pending.Token;
                result.ConfirmTokenExpiresUtc = pending.ExpiresUtc;
                result.Message = "Would run " + BlackBoxRuleTemplate.McpCommand(rec.ApplyAction) + " (set " + rec.Setting + " from " + (rec.CurrentValue ?? "unset") + " to " + (rec.SuggestedValue ?? "?") + "). Confirm with confirmToken before " + pending.ExpiresUtc.ToString("u") + ".";
                await EmitRecoveryAsync(entry, rec.Id, rec.Id, true, true, 0, 0, caller, token).ConfigureAwait(false);
                return result;
            }

            if (String.IsNullOrWhiteSpace(request.ConfirmToken)) throw new BlackBoxConfirmationException("A confirmToken is required: do a dry run of this recommendation first (dryRun true) and confirm with the token it returns.");
            BlackBoxPendingConfirmation confirmed = Confirmations.Consume(request.ConfirmToken, BlackBoxConfirmationStore.RecommendationKind, entry.Id, rec.Id, caller);
            if (!String.Equals(confirmed.SubjectVersion, version, StringComparison.Ordinal))
                throw new BlackBoxConfirmationException("The mission or vessel changed since the dry run; check the current configuration and run a new dry run.");
            if (!String.Equals(confirmed.PlanHash, planHash, StringComparison.Ordinal))
                throw new BlackBoxConfirmationException("Recommendation " + rec.Id + " changed since the dry run (the entry was re-analyzed); run a new dry run.");
            IBlackBoxActionExecutor executor = ActionExecutor ?? throw new BlackBoxActionsUnavailableException("Applying black box recommendations is not available on this host (no action executor is wired); apply it by hand.");

            BlackBoxRecoveryStepResult outcome = await ExecuteAsync(executor, caller, rec.ApplyAction, token).ConfigureAwait(false);
            result.Succeeded = outcome.Succeeded;
            result.Message = outcome.Message;
            string note = "Applied recommendation " + rec.Id + " (" + rec.Setting + " to " + (rec.SuggestedValue ?? "?") + " on the " + rec.Scope.ToString().ToLowerInvariant() + "): " + (outcome.Succeeded ? "succeeded" : "failed")
                + (String.IsNullOrWhiteSpace(outcome.Message) ? "." : " (" + BlackBoxLimits.Clip(outcome.Message!.Replace('\n', ' '), 500) + ").");
            await AnnotateAsync(caller, entry, note, request.AuthorKind, token).ConfigureAwait(false);
            await EmitRecoveryAsync(entry, rec.Id, rec.Id, false, outcome.Succeeded, 1, outcome.Succeeded ? 0 : 1, caller, token).ConfigureAwait(false);
            return result;
        }

        /// <inheritdoc />
        public async Task<BlackBoxBundleResult> GetBundleAsync(AuthContext caller, BlackBoxBundleRequest? request, CancellationToken token = default)
        {
            RequireCaller(caller);
            BlackBoxBundleRequest r = request ?? new BlackBoxBundleRequest();
            int max = Math.Clamp(r.Max, 1, BlackBoxLimits.MaxBundleEntries);
            BlackBoxEnumerateRequest filter = Scope(caller, r);
            bool gapsOnly = !r.AllFailures && !r.Triage.HasValue && !r.ResilienceScope.HasValue;
            if (gapsOnly)
            {
                // Default: the Armada resilience gaps (handoff and landing scope, triaged ArmadaDefect).
                filter.Triage = BlackBoxTriageEnum.ArmadaDefect;
                filter.ResilienceScope = true;
            }
            filter.MaxResults = max;
            filter.Order = EnumerationOrderEnum.CreatedDescending;
            EnumerationResult<BlackBoxEntry> page = await _Database.BlackBoxEntries.EnumerateAsync(filter, token).ConfigureAwait(false);
            List<BlackBoxEntry> entries = page.Objects.Take(max).ToList();
            List<List<BlackBoxEntry>> unranked = entries.GroupBy(e => e.Fingerprint ?? e.Id, StringComparer.Ordinal)
                .Select(g => g.OrderByDescending(e => e.CreatedUtc).ToList()).ToList();
            // Rank groups by the newest entry's resilience severity (escalated by recurrence), then occurrences, then recency.
            Dictionary<string, BlackBoxRecord> newestRecords = new Dictionary<string, BlackBoxRecord>(StringComparer.Ordinal);
            foreach (List<BlackBoxEntry> g in unranked) newestRecords[g[0].Id] = await _Pipeline.LoadRecordAsync(g[0], token).ConfigureAwait(false);
            List<List<BlackBoxEntry>> groups = unranked
                .OrderByDescending(g => BlackBoxResilienceSeverity.Order(newestRecords[g[0].Id].Analysis?.Resilience?.Severity ?? BlackBoxSeverityEnum.Low))
                .ThenByDescending(g => g.Count).ThenByDescending(g => g[0].CreatedUtc).ToList();
            BlackBoxBundleResult result = new BlackBoxBundleResult
            {
                Format = r.Format == BlackBoxBundleFormatEnum.Json ? BlackBoxBundleFormatEnum.Json : BlackBoxBundleFormatEnum.Markdown,
                EntryCount = entries.Count,
                FingerprintCount = groups.Count,
                Truncated = page.TotalRecords > entries.Count
            };

            if (result.Format == BlackBoxBundleFormatEnum.Json)
            {
                List<BlackBoxBundleGroup> jsonGroups = new List<BlackBoxBundleGroup>();
                foreach (List<BlackBoxEntry> group in groups)
                {
                    BlackBoxEntry newest = group[0];
                    BlackBoxRecord record = newestRecords[newest.Id];
                    jsonGroups.Add(new BlackBoxBundleGroup
                    {
                        Fingerprint = newest.Fingerprint ?? newest.Id,
                        Count = group.Count,
                        FirstSeenUtc = group[group.Count - 1].CreatedUtc,
                        LastSeenUtc = newest.CreatedUtc,
                        ArmadaVersions = group.Select(e => e.ArmadaVersion ?? "unknown").Distinct(StringComparer.Ordinal).Take(BlackBoxLimits.MaxBundleVersions).ToList(),
                        Triage = record.Analysis?.Triage?.Verdict ?? newest.Triage,
                        RuleIds = record.Analysis?.Why.Select(w => w.RuleId).Distinct(StringComparer.Ordinal).Take(BlackBoxLimits.MaxFindings).ToList() ?? new List<string>(),
                        Newest = Summarize(newest),
                        Improvements = record.Analysis?.ArmadaImprovements.Take(BlackBoxLimits.MaxImprovements).ToList() ?? new List<BlackBoxImprovement>(),
                        Site = record.Site,
                        Severity = record.Analysis?.Resilience?.Severity ?? BlackBoxSeverityEnum.Low,
                        SelfHealable = record.Analysis?.Resilience?.SelfHealable ?? BlackBoxSelfHealableEnum.Unknown,
                        ProposedChanges = record.Analysis?.Resilience?.ProposedChanges.Take(BlackBoxLimits.MaxProposedChanges).ToList() ?? new List<BlackBoxProposedChange>(),
                        RegressionTest = record.Analysis?.Resilience?.RegressionTest,
                        Others = group.Skip(1).Select(Summarize).ToList()
                    });
                }
                BlackBoxBundleDocument doc = new BlackBoxBundleDocument { Preamble = BundlePreamble(entries.Count, groups.Count, gapsOnly), EntryCount = entries.Count, FingerprintCount = groups.Count, Groups = jsonGroups };
                result.Content = JsonSerializer.Serialize(doc, BlackBoxJson.Options).Replace('\u2014', '-');
                return result;
            }

            StringBuilder sb = new StringBuilder();
            sb.Append("# Armada black box maintainer bundle\n\n");
            sb.Append(BundlePreamble(entries.Count, groups.Count, gapsOnly)).Append("\n\n");
            foreach (List<BlackBoxEntry> group in groups)
            {
                BlackBoxEntry newest = group[0];
                BlackBoxRecord record = newestRecords[newest.Id];
                BlackBoxResilience? res = record.Analysis?.Resilience;
                sb.Append("## ").Append(newest.Phase).Append(" / ").Append(newest.Step).Append(newest.FailureKind.HasValue ? " / " + newest.FailureKind.Value : String.Empty).Append(" (").Append(group.Count).Append(group.Count == 1 ? " entry" : " entries").Append(")\n\n");
                sb.Append("- Fingerprint: ").Append(newest.Fingerprint ?? "none").Append('\n');
                sb.Append("- First seen ").Append(group[group.Count - 1].CreatedUtc.ToString("u")).Append(", last seen ").Append(newest.CreatedUtc.ToString("u")).Append('\n');
                sb.Append("- Armada versions: ").Append(String.Join(", ", group.Select(e => e.ArmadaVersion ?? "unknown").Distinct(StringComparer.Ordinal).Take(BlackBoxLimits.MaxBundleVersions))).Append('\n');
                if (record.Analysis != null) sb.Append("- Triage: ").Append(record.Analysis.Triage?.Verdict ?? newest.Triage).Append(record.Analysis.Triage?.Suspected == true ? " (suspected)" : String.Empty).Append("; rules: ").Append(String.Join(", ", record.Analysis.Why.Select(w => w.RuleId).Distinct(StringComparer.Ordinal))).Append('\n');
                if (res != null)
                {
                    sb.Append("- Resilience: severity ").Append(res.Severity).Append(", self-healable ").Append(res.SelfHealable).Append(res.InScope ? ", handoff and landing scope" : String.Empty).Append('\n');
                    if (res.DetectionGap != null) sb.Append("- Detection gap: ").Append(OneLine(res.DetectionGap)).Append('\n');
                    if (res.ProposedChanges.Count > 0)
                    {
                        sb.Append("\nProposed Armada changes (write each as an Armada mission):\n\n");
                        foreach (BlackBoxProposedChange c in res.ProposedChanges.OrderBy(x => x.Rank))
                            sb.Append(c.Rank).Append(". **").Append(OneLine(c.Title)).Append("** (severity ").Append(c.Severity).Append("): ").Append(OneLine(c.Change)).Append(c.AcceptanceTest != null ? " Acceptance test: " + OneLine(c.AcceptanceTest) : String.Empty).Append('\n');
                    }
                    if (res.RegressionTest != null) sb.Append("\nRegression test: ").Append(res.RegressionTest.Suite).Append(": ").Append(OneLine(res.RegressionTest.Description)).Append('\n');
                }
                sb.Append('\n');
                sb.Append(("\n" + _Renderer.Render(newest, record, r.RedactHosts)).Replace("\n# ", "\n### ").Replace("\n## ", "\n#### ").TrimStart('\n')).Append('\n');
                if (group.Count > 1)
                {
                    sb.Append("Other entries with this fingerprint:\n\n");
                    foreach (BlackBoxEntry other in group.Skip(1)) sb.Append("- ").Append(other.Id).Append(' ').Append(other.CreatedUtc.ToString("u")).Append(" (").Append(other.ArmadaVersion ?? "unknown").Append("): ").Append(OneLine(BlackBoxLimits.Clip(other.ReasonExcerpt, 200) ?? String.Empty)).Append('\n');
                    sb.Append('\n');
                }
                if (Encoding.UTF8.GetByteCount(sb.ToString()) > BlackBoxLimits.MaxBundleBytes) { result.Truncated = true; break; }
            }
            string content = sb.ToString().Replace('\u2014', '-').Replace('–', '-');
            if (r.RedactHosts) content = BlackBoxBriefRenderer.RedactHosts(content);
            result.Content = content;
            return result;
        }

        /// <inheritdoc />
        public async Task<BlackBoxFingerprintTrend> GetFingerprintTrendAsync(AuthContext caller, string fingerprint, CancellationToken token = default)
        {
            RequireCaller(caller);
            if (String.IsNullOrWhiteSpace(fingerprint)) throw new ArgumentException("fingerprint is required.", nameof(fingerprint));
            BlackBoxFingerprintTrend trend = new BlackBoxFingerprintTrend { Fingerprint = fingerprint.Trim() };
            List<BlackBoxEntry> entries = new List<BlackBoxEntry>();
            BlackBoxEnumerateRequest query = Scope(caller, new BlackBoxEnumerateRequest { Fingerprint = trend.Fingerprint, MaxResults = 100, Order = EnumerationOrderEnum.CreatedDescending });
            while (entries.Count < BlackBoxLimits.MaxTrendEntries)
            {
                EnumerationResult<BlackBoxEntry> page = await _Database.BlackBoxEntries.EnumerateAsync(query, token).ConfigureAwait(false);
                entries.AddRange(page.Objects.Take(BlackBoxLimits.MaxTrendEntries - entries.Count));
                if (!query.MoveNext(page)) break;
                if (entries.Count >= BlackBoxLimits.MaxTrendEntries) { trend.Truncated = page.TotalRecords > entries.Count; break; }
            }
            trend.Total = entries.Count;
            if (entries.Count > 0)
            {
                trend.Phase = entries[0].Phase;
                trend.Step = entries[0].Step;
            }
            trend.Versions = entries.GroupBy(e => String.IsNullOrWhiteSpace(e.ArmadaVersion) ? "unknown" : e.ArmadaVersion!, StringComparer.Ordinal)
                .Select(g => new BlackBoxVersionCount
                {
                    ArmadaVersion = g.Key,
                    Count = g.Count(),
                    OpenCount = g.Count(e => e.Resolution == BlackBoxResolutionEnum.Open),
                    ArmadaFixedCount = g.Count(e => e.Resolution == BlackBoxResolutionEnum.ArmadaFixed),
                    FirstSeenUtc = g.Min(e => e.CreatedUtc),
                    LastSeenUtc = g.Max(e => e.CreatedUtc)
                })
                .OrderBy(v => v.FirstSeenUtc).Take(BlackBoxLimits.MaxTrendVersions).ToList();
            return trend;
        }

        /// <inheritdoc />
        public async Task<BlackBoxFixture> ExportFixtureAsync(AuthContext caller, string entryId, string? name = null, CancellationToken token = default)
        {
            BlackBoxEntry entry = await ReadVisibleAsync(caller, entryId, token).ConfigureAwait(false);
            BlackBoxRecord record = await _Pipeline.LoadRecordAsync(entry, token).ConfigureAwait(false);
            return BlackBoxFixtureExporter.Build(record, _Pipeline.Advisor, name, null, entry.MissionId ?? entry.VoyageId ?? entry.Id, _Redactor);
        }

        /// <inheritdoc />
        public Task<EnumerationResult<BlackBoxHotspot>> EnumerateHotspotsAsync(AuthContext caller, BlackBoxHotspotEnumerateRequest? request, CancellationToken token = default)
        {
            RequireCaller(caller);
            BlackBoxHotspotEnumerateRequest r = request ?? new BlackBoxHotspotEnumerateRequest();
            ScopeBase(caller, r);
            return _Database.BlackBoxFiles.EnumerateHotspotsAsync(r, token);
        }

        /// <inheritdoc />
        public Task<EnumerationResult<BlackBoxFingerprintSummary>> EnumerateFingerprintsAsync(AuthContext caller, BlackBoxFingerprintEnumerateRequest? request, CancellationToken token = default)
        {
            RequireCaller(caller);
            BlackBoxFingerprintEnumerateRequest r = request ?? new BlackBoxFingerprintEnumerateRequest();
            ScopeBase(caller, r);
            return _Database.BlackBoxEntries.EnumerateFingerprintsAsync(r, token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<BlackBoxResilienceGap>> EnumerateResilienceGapsAsync(AuthContext caller, BlackBoxResilienceGapRequest? request, CancellationToken token = default)
        {
            RequireCaller(caller);
            BlackBoxResilienceGapRequest r = request ?? new BlackBoxResilienceGapRequest();
            if (r.CreatedAfter.HasValue && r.CreatedBefore.HasValue && r.CreatedAfter.Value > r.CreatedBefore.Value)
                throw new ArgumentException("createdAfter must not be after createdBefore.");
            BlackBoxFingerprintEnumerateRequest q = new BlackBoxFingerprintEnumerateRequest
            {
                CreatedAfter = r.CreatedAfter,
                CreatedBefore = r.CreatedBefore,
                VesselId = Blank(r.VesselId),
                TenantId = Blank(r.TenantId),
                UserId = Blank(r.UserId),
                Resolution = r.Resolution,
                Triage = BlackBoxTriageEnum.ArmadaDefect,
                ResilienceScope = true
            };
            q.CopyPagingFrom(r, BlackBoxLimits.MaxResilienceGapPageSize);
            ScopeBase(caller, q);
            EnumerationResult<BlackBoxFingerprintSummary> page = await _Database.BlackBoxEntries.EnumerateFingerprintsAsync(q, token).ConfigureAwait(false);
            List<BlackBoxResilienceGap> gaps = new List<BlackBoxResilienceGap>();
            foreach (BlackBoxFingerprintSummary f in page.Objects)
            {
                if (r.Phase.HasValue && f.Phase != r.Phase.Value) continue;
                BlackBoxResilienceGap gap = new BlackBoxResilienceGap
                {
                    Fingerprint = f.Fingerprint,
                    Phase = f.Phase,
                    Step = f.Step,
                    FailureKind = f.FailureKind,
                    Occurrences = f.Count,
                    OpenCount = f.OpenCount,
                    FirstSeenUtc = f.FirstSeenUtc,
                    LastSeenUtc = f.LastSeenUtc,
                    LatestEntryId = f.LatestEntryId
                };
                if (!String.IsNullOrEmpty(f.LatestEntryId))
                {
                    BlackBoxEntry? newest = await _Database.BlackBoxEntries.ReadAsync(f.LatestEntryId!, caller.IsAdmin ? null : caller.TenantId, false, token).ConfigureAwait(false);
                    if (newest != null && Visible(caller, newest))
                    {
                        gap.LatestMissionId = newest.MissionId;
                        gap.LatestMissionTitle = newest.MissionTitle;
                        gap.VesselName = newest.VesselName;
                        BlackBoxRecord record = await _Pipeline.LoadRecordAsync(newest, token).ConfigureAwait(false);
                        BlackBoxResilience? res = record.Analysis?.Resilience;
                        List<string> versions = record.Related?.ArmadaVersions.ToList() ?? new List<string>();
                        if (versions.Count == 0 && !String.IsNullOrWhiteSpace(newest.ArmadaVersion)) versions.Add(newest.ArmadaVersion!);
                        gap.ArmadaVersions = versions.Take(BlackBoxLimits.MaxRelatedVersions).ToList();
                        if (res != null)
                        {
                            // Recurrence over the whole fingerprint (not just the newest entry's 30 days) escalates the severity.
                            gap.Severity = BlackBoxResilienceSeverity.Max(res.Severity, BlackBoxResilienceSeverity.FromRecurrence((int)Math.Min(int.MaxValue, f.Count), gap.ArmadaVersions.Count));
                            gap.SelfHealable = res.SelfHealable;
                            gap.DetectionGap = BlackBoxLimits.Clip(res.DetectionGap, BlackBoxLimits.MaxReasonExcerptChars);
                            gap.TopProposedChange = CompactChange(res.ProposedChanges.OrderBy(c => c.Rank).FirstOrDefault());
                            gap.RuleIds = res.RuleIds.Take(BlackBoxLimits.MaxResilienceRules).ToList();
                        }
                        else
                        {
                            gap.Severity = BlackBoxResilienceSeverity.FromRecurrence((int)Math.Min(int.MaxValue, f.Count), gap.ArmadaVersions.Count);
                        }
                        gap.Suspected = record.Analysis?.Triage?.Suspected ?? false;
                    }
                }
                gaps.Add(gap);
            }
            return EnumerationResult<BlackBoxResilienceGap>.Mapped(page, gaps.OrderByDescending(g => BlackBoxResilienceSeverity.Order(g.Severity)).ThenByDescending(g => g.Occurrences).ThenByDescending(g => g.LastSeenUtc).ToList());
        }

        /// <summary>
        /// Short form of an entry.
        /// </summary>
        /// <param name="e">Entry.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when e is null.</exception>
        public static BlackBoxEntrySummary Summarize(BlackBoxEntry e)
        {
            if (e == null) throw new ArgumentNullException(nameof(e));
            return new BlackBoxEntrySummary
            {
                Id = e.Id,
                SubjectType = e.SubjectType,
                MissionId = e.MissionId,
                VoyageId = e.VoyageId,
                VesselId = e.VesselId,
                CaptainId = e.CaptainId,
                MissionTitle = e.MissionTitle,
                VesselName = e.VesselName,
                Attempt = e.Attempt,
                IsCurrent = e.IsCurrent,
                Phase = e.Phase,
                Step = e.Step,
                FailureKind = e.FailureKind,
                StatusBefore = e.StatusBefore,
                StatusAfter = e.StatusAfter,
                Triage = e.Triage,
                Fingerprint = e.Fingerprint,
                CaptureMode = e.CaptureMode,
                State = e.State,
                Resolution = e.Resolution,
                Pinned = e.Pinned,
                ReasonExcerpt = BlackBoxLimits.Clip(e.ReasonExcerpt, 300),
                TotalBytes = e.TotalBytes,
                ObjectCount = e.ObjectCount,
                CreatedUtc = e.CreatedUtc,
                ExpiresUtc = e.ExpiresUtc
            };
        }

        /// <summary>
        /// Short form of an object.
        /// </summary>
        /// <param name="o">Object.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when o is null.</exception>
        public static BlackBoxObjectSummary SummarizeObject(BlackBoxObject o)
        {
            if (o == null) throw new ArgumentNullException(nameof(o));
            return new BlackBoxObjectSummary
            {
                Name = o.Name,
                ContentType = o.ContentType,
                ContentEncoding = o.ContentEncoding,
                SizeBytes = o.SizeBytes,
                UncompressedBytes = o.UncompressedBytes,
                Sha256 = o.Sha256,
                IsMissing = o.IsMissing,
                CreatedUtc = o.CreatedUtc
            };
        }

        #endregion

        #region Private-Methods

        private static void ValidateAction(BlackBoxEntry entry, BlackBoxRecord record, BlackBoxAction action, string label)
        {
            if (!BlackBoxActionCommands.IsSupported(action.Tool)) throw new ArgumentException(label + " names tool " + action.Tool + ", which recovery runs do not allow.");
            if (action.Arguments.Count > BlackBoxLimits.MaxActionArguments) throw new ArgumentException(label + " has too many arguments.");
            string? missionId = entry.MissionId ?? record.Subject?.MissionId;
            string? vesselId = entry.VesselId ?? record.Subject?.VesselId;
            string? dockId = record.Workspace?.DockId ?? record.Subject?.DockId ?? entry.DockId;
            if (action.Arguments.TryGetValue("missionId", out string? m) && !String.Equals(m, missionId, StringComparison.Ordinal))
                throw new ArgumentException(label + " targets mission " + m + ", not this entry's mission " + (missionId ?? "(none)") + ".");
            if (action.Arguments.TryGetValue("vesselId", out string? v) && !String.Equals(v, vesselId, StringComparison.Ordinal))
                throw new ArgumentException(label + " targets vessel " + v + ", not this entry's vessel " + (vesselId ?? "(none)") + ".");
            if (action.Arguments.TryGetValue("dockId", out string? d) && !String.Equals(d, dockId, StringComparison.Ordinal))
                throw new ArgumentException(label + " targets dock " + d + ", not this entry's dock " + (dockId ?? "(none)") + ".");
        }

        private void AuthorizeAction(AuthContext caller, BlackBoxAction action, string label)
        {
            AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(action.Tool);
            if (_Authorization.IsAuthorized(caller, requirement)) return;
            string needed = requirement.Level == PermissionLevel.AdminOnly ? "an admin" : (requirement.Level == PermissionLevel.TenantAdmin ? "a tenant admin or admin" : "an authenticated caller");
            throw new UnauthorizedAccessException(label + " runs " + action.Tool + ", which requires " + needed + "; you could not call it directly, so the black box cannot run it for you.");
        }

        private async Task<List<string>> UnmetPreconditionsAsync(BlackBoxEntry entry, BlackBoxRecord record, List<BlackBoxRecoveryStep> plan, CancellationToken token)
        {
            List<string> unmet = new List<string>();
            if (!plan.Any(s => s.Action != null)) return unmet;
            string? missionId = entry.MissionId ?? record.Subject?.MissionId;
            string? vesselId = entry.VesselId ?? record.Subject?.VesselId;
            string? dockId = record.Workspace?.DockId ?? record.Subject?.DockId ?? entry.DockId;
            Mission? mission = String.IsNullOrEmpty(missionId) ? null : await _Database.Missions.ReadAsync(missionId!, token).ConfigureAwait(false);
            bool needsVessel = plan.Any(s => s.Action?.Tool == "update_vessel");
            bool needsDock = plan.Any(s => s.Action?.Tool == "unstick_dock" || s.Action?.Tool == "repair_dock");
            bool vesselExists = !needsVessel || (!String.IsNullOrEmpty(vesselId) && await _Database.Vessels.ReadAsync(vesselId!, token).ConfigureAwait(false) != null);
            bool dockExists = !needsDock || (!String.IsNullOrEmpty(dockId) && await _Database.Docks.ReadAsync(dockId!, token).ConfigureAwait(false) != null);
            MissionStatusEnum? status = mission?.Status;
            foreach (BlackBoxRecoveryStep step in plan.Where(s => s.Action != null))
            {
                string? reason = BlackBoxActionPreconditions.Check(step.Action!, status, mission?.RequiresReview ?? false, vesselExists, dockExists);
                if (reason != null) unmet.Add("Step " + step.Order + " " + reason);
                status = BlackBoxActionPreconditions.StatusAfter(step.Action!.Tool, status);
            }
            return unmet;
        }

        private async Task<string> SubjectVersionAsync(BlackBoxEntry entry, bool includeVessel, CancellationToken token)
        {
            StringBuilder sb = new StringBuilder();
            if (!String.IsNullOrEmpty(entry.MissionId))
            {
                Mission? mission = await _Database.Missions.ReadAsync(entry.MissionId!, token).ConfigureAwait(false);
                sb.Append("msn:").Append(mission == null ? "missing" : mission.Status + "@" + mission.LastUpdateUtc.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (!String.IsNullOrEmpty(entry.VoyageId))
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(entry.VoyageId!, token).ConfigureAwait(false);
                sb.Append("vyg:").Append(voyage == null ? "missing" : voyage.Status + "@" + voyage.LastUpdateUtc.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            if (includeVessel && !String.IsNullOrEmpty(entry.VesselId))
            {
                Vessel? vessel = await _Database.Vessels.ReadAsync(entry.VesselId!, token).ConfigureAwait(false);
                sb.Append("|vsl:").Append(vessel == null ? "missing" : vessel.LastUpdateUtc.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private static string PlanHash(IEnumerable<string> steps)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(String.Join("\n", steps));
            return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        }

        private static string DescribePlan(List<BlackBoxRecoveryStep> plan)
        {
            if (plan.Count == 0) return "nothing (the path has no steps)";
            return String.Join(", then ", plan.Select(s => s.Action != null ? BlackBoxRuleTemplate.McpCommand(s.Action) : "(manual) " + OneLine(s.Description)));
        }

        private static async Task<BlackBoxRecoveryStepResult> ExecuteAsync(IBlackBoxActionExecutor executor, AuthContext caller, BlackBoxAction action, CancellationToken token)
        {
            try
            {
                BlackBoxRecoveryStepResult result = await executor.ExecuteAsync(caller, action, token).ConfigureAwait(false) ?? new BlackBoxRecoveryStepResult { Succeeded = false, Message = "The executor returned no result." };
                if (String.IsNullOrEmpty(result.Tool)) result.Tool = action.Tool;
                result.Message = BlackBoxLimits.Clip(result.Message, BlackBoxLimits.MaxReasonExcerptChars);
                return result;
            }
            catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
            {
                return new BlackBoxRecoveryStepResult { Tool = action.Tool, Succeeded = false, Message = e.GetType().Name + ": " + BlackBoxLimits.Clip(e.Message, BlackBoxLimits.MaxReasonExcerptChars) };
            }
        }

        private async Task AnnotateAsync(AuthContext caller, BlackBoxEntry entry, string body, BlackBoxNoteAuthorKindEnum? authorKind, CancellationToken token)
        {
            BlackBoxNoteAuthorKindEnum author = authorKind.HasValue && authorKind.Value != BlackBoxNoteAuthorKindEnum.Unknown ? authorKind.Value : BlackBoxNoteAuthorKindEnum.Agent;
            BlackBoxNote note = new BlackBoxNote
            {
                EntryId = entry.Id,
                TenantId = entry.TenantId,
                UserId = caller.UserId,
                AuthorKind = author,
                Body = BlackBoxLimits.Clip(body.Replace('\u2014', '-'), BlackBoxLimits.MaxNoteChars) ?? String.Empty,
                CreatedUtc = DateTime.UtcNow
            };
            try
            {
                await _Database.BlackBoxNotes.CreateAsync(note, token).ConfigureAwait(false);
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not annotate " + entry.Id + " with the recovery outcome: " + e.Message);
            }
        }

        private async Task EmitRecoveryAsync(BlackBoxEntry entry, string pathId, string? recommendationId, bool dryRun, bool succeeded, int stepsRun, int stepsFailed, AuthContext caller, CancellationToken token)
        {
            string what = recommendationId != null ? "Recommendation " + recommendationId : "Recovery path " + pathId;
            string message = what + (dryRun ? " dry run" : (succeeded ? " ran" : " failed")) + " on black box entry " + entry.Id;
            await _Events.EmitAsync(BlackBoxEventTypes.RecoveryRun, message, entry.TenantId, entry.Id, entry.MissionId, entry.VoyageId, entry.VesselId,
                new BlackBoxRecoveryRunPayload { EntryId = entry.Id, PathId = pathId, RecommendationId = recommendationId, DryRun = dryRun, Succeeded = succeeded, StepsRun = stepsRun, StepsFailed = stepsFailed, UserId = caller.UserId }, token).ConfigureAwait(false);
        }

        private static string BundlePreamble(int entries, int groups, bool gapsOnly)
        {
            return "These are " + entries + " Armada black box entries in " + groups + " failure modes, grouped by fingerprint (highest resilience severity first, then most frequent). "
                + (gapsOnly ? "They are Armada resilience gaps: failures in Armada's own handoff and landing that the black box triaged as Armada defects. " : String.Empty)
                + "Produce Armada missions: for each group, start from its proposed Armada changes and regression test, confirm them against the source, and dispatch them as missions on the Armada vessel. "
                + "You are asked to improve Armada itself. Rank the Armada improvements these failures suggest by impact (occurrences, severity, triage ArmadaDefect first), "
                + "check each hypothesis against the Armada source at the build commits listed, and discard the ones the evidence does not support. "
                + "Write each accepted improvement as an Armada mission brief: a title, the failure modes and entry ids it fixes, the code sites (file and method), "
                + "the change, and a test that reproduces the failure (a black box fixture under src/Test.Shared/Fixtures/BlackBox when it fits). "
                + "If a failure needs a new advisor rule, write it in BlackBoxRuleCatalog format (id, match, why, recommendation, recovery paths, triage vote).";
        }

        private static BlackBoxProposedChange? CompactChange(BlackBoxProposedChange? change)
        {
            if (change == null) return null;
            return new BlackBoxProposedChange
            {
                Rank = change.Rank,
                Title = change.Title,
                Change = BlackBoxLimits.Clip(change.Change, BlackBoxLimits.MaxReasonExcerptChars) ?? String.Empty,
                AcceptanceTest = BlackBoxLimits.Clip(change.AcceptanceTest, BlackBoxLimits.MaxReasonExcerptChars),
                Severity = change.Severity,
                RuleId = change.RuleId,
                CodePointers = change.CodePointers.Take(3).ToList(),
                MissionBrief = null
            };
        }

        private static string OneLine(string value)
        {
            return (value ?? String.Empty).Replace("\r", " ").Replace("\n", " ");
        }

        private static void RequireAdmin(AuthContext caller)
        {
            RequireCaller(caller);
            if (!caller.IsAdmin) throw new UnauthorizedAccessException("Black box storage migration requires a global admin.");
        }

        private static void RequireCaller(AuthContext caller)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (!caller.IsAuthenticated) throw new UnauthorizedAccessException("Authentication required.");
            if (!caller.IsAdmin && String.IsNullOrEmpty(caller.TenantId)) throw new UnauthorizedAccessException("A tenant is required.");
        }

        // The entry ids and errors of a run are of every tenant.
        private static BlackBoxGcReport? OwnView(BlackBoxGcReport? run)
        {
            if (run == null) return null;
            return new BlackBoxGcReport
            {
                DryRun = run.DryRun,
                StartedUtc = run.StartedUtc,
                FinishedUtc = run.FinishedUtc,
                DurationMs = run.DurationMs,
                Expired = run.Expired,
                Evicted = run.Evicted,
                Cascaded = run.Cascaded,
                BytesFreed = run.BytesFreed
            };
        }

        private static bool Visible(AuthContext caller, BlackBoxEntry entry)
        {
            if (caller.IsAdmin) return true;
            if (String.IsNullOrEmpty(entry.TenantId) || !String.Equals(entry.TenantId, caller.TenantId, StringComparison.Ordinal)) return false;
            if (caller.IsTenantAdmin) return true;
            return String.Equals(entry.UserId, caller.UserId, StringComparison.Ordinal);
        }

        private async Task<BlackBoxEntry> ReadVisibleAsync(AuthContext caller, string entryId, CancellationToken token)
        {
            RequireCaller(caller);
            if (String.IsNullOrWhiteSpace(entryId)) throw new BlackBoxNotFoundException("Black box entry id is required.");
            BlackBoxEntry? entry = await _Database.BlackBoxEntries.ReadAsync(entryId.Trim(), caller.IsAdmin ? null : caller.TenantId, true, token).ConfigureAwait(false);
            if (entry == null || !Visible(caller, entry)) throw new BlackBoxNotFoundException("Black box entry " + entryId + " not found.");
            if (entry.State == BlackBoxStateEnum.Deleting) throw new BlackBoxDeletingException("Black box entry " + entryId + " is being deleted.");
            return entry;
        }

        private static void ScopeBase(AuthContext caller, EnumerationQuery query)
        {
            if (caller.IsAdmin) return;
            query.TenantId = caller.TenantId;
            if (!caller.IsTenantAdmin) query.UserId = caller.UserId;
        }

        private static BlackBoxEnumerateRequest Scope(AuthContext caller, BlackBoxEnumerateRequest source)
        {
            if (source.CreatedAfter.HasValue && source.CreatedBefore.HasValue && source.CreatedAfter.Value > source.CreatedBefore.Value)
                throw new ArgumentException("createdAfter must not be after createdBefore.");
            BlackBoxEnumerateRequest q = new BlackBoxEnumerateRequest
            {
                Order = source.Order,
                CreatedAfter = source.CreatedAfter,
                CreatedBefore = source.CreatedBefore,
                FleetId = Blank(source.FleetId),
                VesselId = Blank(source.VesselId),
                CaptainId = Blank(source.CaptainId),
                VoyageId = Blank(source.VoyageId),
                MissionId = Blank(source.MissionId),
                TenantId = Blank(source.TenantId),
                UserId = Blank(source.UserId),
                SubjectType = source.SubjectType,
                Phase = source.Phase,
                Step = source.Step,
                Kind = source.Kind,
                Triage = source.Triage,
                Resolution = source.Resolution,
                State = source.State,
                CaptureMode = source.CaptureMode,
                Fingerprint = Blank(source.Fingerprint),
                Pinned = source.Pinned,
                IsCurrent = source.IsCurrent,
                HarborId = Blank(source.HarborId),
                Path = Blank(source.Path),
                ResilienceScope = source.ResilienceScope
            };
            q.CopyPagingFrom(source);
            ScopeBase(caller, q);
            return q;
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private async Task<BlackBoxRecord> LoadAnnotatedRecordAsync(BlackBoxEntry entry, CancellationToken token)
        {
            BlackBoxRecord record = await _Pipeline.LoadRecordAsync(entry, token).ConfigureAwait(false);
            try
            {
                await AnnotateApplicabilityAsync(entry, record, token).ConfigureAwait(false);
            }
            catch (Exception e) when (!(e is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "could not check the recovery paths of " + entry.Id + " against the mission: " + e.Message);
            }
            return record;
        }

        /// <summary>
        /// Mark the recovery paths whose actions no longer apply to the mission as it is now (a restart of a mission that
        /// is Complete or still running), with the same preconditions a run checks, and replace a summary's suggested next
        /// step that names such a path.
        /// </summary>
        private async Task AnnotateApplicabilityAsync(BlackBoxEntry entry, BlackBoxRecord record, CancellationToken token)
        {
            BlackBoxAnalysis? analysis = record.Analysis;
            if (analysis == null || analysis.RecoveryPaths.Count == 0) return;
            string? missionId = entry.MissionId ?? record.Subject?.MissionId;
            if (String.IsNullOrEmpty(missionId)) return;
            Mission? mission = await _Database.Missions.ReadAsync(missionId!, token).ConfigureAwait(false);
            MissionStatusEnum? status = mission?.Status;
            foreach (BlackBoxRecoveryPath path in analysis.RecoveryPaths)
            {
                path.NotApplicableReason = null;
                List<BlackBoxAction> actions = path.Steps.Where(st => st.Action != null).OrderBy(st => st.Order).Select(st => st.Action!).ToList();
                if (actions.Count == 0 && path.Action != null) actions.Add(path.Action);
                MissionStatusEnum? current = status;
                foreach (BlackBoxAction action in actions)
                {
                    string? unmet = BlackBoxActionPreconditions.Check(action, current, mission?.RequiresReview ?? false, true, true);
                    if (unmet != null)
                    {
                        path.NotApplicableReason = status.HasValue ? "Not applicable: the mission is " + status.Value + "." : "Not applicable: the mission no longer exists.";
                        break;
                    }
                    current = BlackBoxActionPreconditions.StatusAfter(action.Tool, current);
                }
            }

            BlackBoxRecoveryPath? first = analysis.RecoveryPaths.OrderBy(p => p.Rank).FirstOrDefault();
            if (first?.NotApplicableReason == null || String.IsNullOrEmpty(analysis.Summary)) return;
            string suggested = BlackBoxAdvisor.SuggestedNextStep(first);
            if (analysis.Summary!.Contains(suggested, StringComparison.Ordinal))
                analysis.Summary = analysis.Summary.Replace(suggested, "Suggested next step: none; " + Char.ToLowerInvariant(first.NotApplicableReason[0]) + first.NotApplicableReason.Substring(1));
        }

        private async Task<DateTime?> ExpiryAsync(BlackBoxEntry entry, CancellationToken token)
        {
            int? vesselDays = null;
            if (!String.IsNullOrEmpty(entry.VesselId))
            {
                Vessel? vessel = await _Database.Vessels.ReadAsync(entry.VesselId, token).ConfigureAwait(false);
                vesselDays = vessel?.BlackBoxRetentionDays;
            }
            return BlackBoxRetentionPolicy.ComputeExpiry(entry, _Settings.BlackBox.Retention, vesselDays);
        }

        private async Task<List<string>> NotesForBriefAsync(BlackBoxEntry entry, CancellationToken token)
        {
            EnumerationResult<BlackBoxNote> notes = await _Database.BlackBoxNotes.EnumerateAsync(entry.Id, new EnumerationQuery { MaxResults = 10 }, token).ConfigureAwait(false);
            return notes.Objects.Select(n => n.CreatedUtc.ToString("u") + " " + n.AuthorKind + ": " + (BlackBoxLimits.Clip(n.Body, 500) ?? String.Empty)).ToList();
        }

        private static EnumerationResult<TOut> Map<TIn, TOut>(EnumerationResult<TIn> page, Func<TIn, TOut> map)
        {
            return EnumerationResult<TOut>.Mapped(page, page.Objects.Select(map).ToList());
        }

        private static bool IsText(string? contentType)
        {
            if (String.IsNullOrEmpty(contentType)) return false;
            return contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase) || contentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase);
        }

        private static byte[] TrimToUtf8Boundary(byte[] data)
        {
            int i = data.Length - 1;
            int continuation = 0;
            while (i >= 0 && continuation < 3 && (data[i] & 0xC0) == 0x80) { i--; continuation++; }
            if (i <= 0) return data;
            byte lead = data[i];
            int needed = lead < 0x80 ? 1 : (lead & 0xE0) == 0xC0 ? 2 : (lead & 0xF0) == 0xE0 ? 3 : (lead & 0xF8) == 0xF0 ? 4 : 1;
            if (needed == continuation + 1) return data;
            byte[] trimmed = new byte[i];
            Array.Copy(data, trimmed, i);
            return trimmed;
        }

        #endregion
    }
}
