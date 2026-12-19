namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.BlackBox;
    using Armada.Core.BlackBox.Storage;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Artifacts (AG-6.9): files work produces and later work reads by reference. Every write is scanned by the redactor
    /// and refused, with the rule that matched, when it holds a secret. Size limits apply per artifact, per lineage and
    /// per tenant (AG-6.17). The bytes live where the black box keeps its objects: in the database, or under their own key
    /// prefix on the configured disk or cloud store, outside the black box's prefix so its orphan sweep leaves them alone.
    /// </summary>
    public class ArtifactService : IStageArtifactLookup
    {
        #region Public-Members

        /// <summary>
        /// Clock. Tests substitute a fake one.
        /// </summary>
        public TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? TimeProvider.System;
        }

        /// <summary>
        /// Called with every artifact.created event after it is written (the server broadcasts it), or null.
        /// </summary>
        public Action<ArmadaEvent>? OnEvent { get; set; } = null;

        /// <summary>
        /// Who may read a report, and so the artifacts attached to it. Null makes one over the database.
        /// </summary>
        public ReportService Reports
        {
            get => _Reports ??= new ReportService(_Database, _Logging, _Time);
            set => _Reports = value;
        }

        #endregion

        #region Private-Members

        // The overlap is longer than any private key block the rules look for.
        private const int _ScanWindow = 128 * 1024;
        private const int _ScanOverlap = 16 * 1024;
        private readonly string _Header = "[ArtifactService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly BlackBoxRedactor _Redactor;
        private readonly BlackBoxStoreFactory? _Stores;
        private TimeProvider _Time = TimeProvider.System;
        private ReportService? _Reports = null;
        private readonly FindingService _Findings;

        private static readonly Dictionary<string, string> _MediaTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { ".md", "text/markdown" }, { ".markdown", "text/markdown" }, { ".txt", "text/plain" }, { ".log", "text/plain" },
            { ".json", "application/json" }, { ".csv", "text/csv" }, { ".html", "text/html" }, { ".xml", "application/xml" },
            { ".yaml", "application/yaml" }, { ".yml", "application/yaml" }, { ".png", "image/png" }, { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" }, { ".gif", "image/gif" }, { ".svg", "image/svg+xml" }, { ".webp", "image/webp" },
            { ".pdf", "application/pdf" }, { ".zip", "application/zip" }
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="redactor">The redactor the black box uses (with its known secrets), or null for the built-in rules.</param>
        /// <param name="stores">The black box stores, or null to keep every artifact in the database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database, settings or logging is null.</exception>
        public ArtifactService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, BlackBoxRedactor? redactor = null, BlackBoxStoreFactory? stores = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Redactor = redactor ?? new BlackBoxRedactor();
            _Stores = stores;
            _Findings = new FindingService(_Database, _Logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store an artifact. A run's token makes it the run's own (its mission, employee and lineage); a person's makes it
        /// theirs. A mission the caller names must be in the caller's tenant, and a run may name only its own mission.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Request: a name and exactly one of Text and ContentBase64.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request is not valid.</exception>
        /// <exception cref="SecretContentRefusedException">Thrown when the redactor finds a secret.</exception>
        /// <exception cref="StorageLimitExceededException">Thrown when a size limit would be passed.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when a named mission does not exist for the caller.</exception>
        public Task<Artifact> PutAsync(AuthContext caller, ArtifactPutRequest request, CancellationToken token = default)
        {
            return PutCoreAsync(caller, request, null, null, false, token);
        }

        /// <summary>
        /// Store a file that came with an A2A request, attached to the task the request makes. The checks of
        /// <see cref="PutAsync"/> apply.
        /// </summary>
        /// <param name="caller">Who sent the request.</param>
        /// <param name="request">The file.</param>
        /// <param name="taskId">The task (tsk_), which may not be stored yet.</param>
        /// <param name="lineageId">The lineage the task joins, or null.</param>
        /// <param name="byAgent">True when no person sent it, so that its content is marked untrusted.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<Artifact> PutForTaskAsync(AuthContext caller, ArtifactPutRequest request, string taskId, string? lineageId, bool byAgent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrEmpty(taskId)) throw new ArgumentNullException(nameof(taskId));
            return await PutCoreAsync(caller, request, taskId, lineageId, byAgent, token).ConfigureAwait(false);
        }

        private async Task<Artifact> PutCoreAsync(AuthContext caller, ArtifactPutRequest request, string? taskId, string? taskLineageId, bool byAgent, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            string name = ValidateName(request.Name);
            byte[] data = Decode(request);
            string tenantId = TenantOf(caller);
            ArtifactOriginEnum origin = taskId != null ? ArtifactOriginEnum.A2A : OriginOf(caller);

            Mission? mission = null;
            string? missionId = !String.IsNullOrEmpty(caller.MissionId) ? caller.MissionId : request.MissionId;
            if (!String.IsNullOrEmpty(request.MissionId) && !String.IsNullOrEmpty(caller.MissionId) && !String.Equals(request.MissionId, caller.MissionId, StringComparison.Ordinal))
                throw new ArgumentException("A run stores artifacts only for its own mission " + caller.MissionId + ".", nameof(request));
            if (!String.IsNullOrEmpty(missionId))
            {
                mission = await _Database.Missions.ReadAsync(tenantId, missionId, token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Mission " + missionId + " not found.");
            }

            string? lineageId = taskLineageId ?? caller.LineageId ?? mission?.LineageId;
            if (request.RetentionDays.HasValue && (request.RetentionDays.Value < 1 || request.RetentionDays.Value > 3650))
                throw new ArgumentException("RetentionDays must be between 1 and 3650, or left out to keep the artifact.", nameof(request));

            string? rule = null;
            string content = Encoding.UTF8.GetString(data);
            string clean = DeliveredSecrets.Redact(content, out bool delivered, RedactionStreamEnum.Artifact);
            if (delivered)
            {
                // Text is stored without the value. Bytes that are not text cannot be cleaned, so they are refused.
                if (Encoding.UTF8.GetBytes(content).AsSpan().SequenceEqual(data)) data = Encoding.UTF8.GetBytes(clean);
                else rule = "DeliveredSecret";
            }

            rule ??= FindSecret(clean);
            if (rule != null)
            {
                ArmadaMetrics.ArtifactsRefused.Add(1, new KeyValuePair<string, object?>("reason", SecretContentRefusedException.ErrorCode));
                _Logging.Warn(_Header + "refused artifact " + name + " in tenant " + tenantId + ": redaction rule " + rule + " matched");
                throw new SecretContentRefusedException("The artifact " + name, rule);
            }

            await CheckLimitsAsync(tenantId, lineageId, data.LongLength, token).ConfigureAwait(false);

            DateTime now = _Time.GetUtcNow().UtcDateTime;
            Artifact artifact = new Artifact
            {
                TenantId = tenantId,
                UserId = caller.UserId ?? mission?.UserId,
                Name = name,
                MediaType = String.IsNullOrWhiteSpace(request.MediaType) ? GuessMediaType(name) : request.MediaType!.Trim(),
                SizeBytes = data.LongLength,
                Sha256 = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant(),
                Origin = origin,
                RunId = caller.TurnId ?? missionId,
                MissionId = missionId,
                RunTokenId = caller.RunTokenId,
                EmployeeId = caller.EmployeeId ?? mission?.EmployeeId,
                LineageId = lineageId,
                RetentionDays = request.RetentionDays,
                ExpiresUtc = request.RetentionDays.HasValue ? now.AddDays(request.RetentionDays.Value) : null,
                WrittenByAgent = byAgent || !String.IsNullOrEmpty(caller.RunTokenId) || !String.IsNullOrEmpty(caller.EmployeeId),
                CreatedUtc = now
            };
            if (artifact.MediaType.Length > 255) throw new ArgumentException("MediaType is longer than 255 characters.", nameof(request));
            if (!artifact.MediaType.Contains('/') || artifact.MediaType.Any(c => c < ' ' || c > '~')) throw new ArgumentException("MediaType is not a media type such as text/markdown.", nameof(request));

            List<ArtifactAttachment> attachments = new List<ArtifactAttachment>();
            if (!String.IsNullOrEmpty(missionId)) attachments.Add(new ArtifactAttachment { ArtifactId = artifact.Id, TenantId = tenantId, Kind = ArtifactAttachmentKindEnum.Mission, TargetId = missionId, CreatedUtc = now });
            if (taskId != null) attachments.Add(new ArtifactAttachment { ArtifactId = artifact.Id, TenantId = tenantId, Kind = ArtifactAttachmentKindEnum.A2AFilePart, TargetId = taskId, CreatedUtc = now });
            else if (request.AttachTo.HasValue)
            {
                if (String.IsNullOrWhiteSpace(request.AttachToId)) throw new ArgumentException("AttachToId is required with AttachTo.", nameof(request));
                await RequireTargetAsync(caller, tenantId, request.AttachTo.Value, request.AttachToId!.Trim(), lineageId, token).ConfigureAwait(false);
                if (!attachments.Any(a => a.Kind == request.AttachTo.Value && a.TargetId == request.AttachToId))
                    attachments.Add(new ArtifactAttachment { ArtifactId = artifact.Id, TenantId = tenantId, Kind = request.AttachTo.Value, TargetId = request.AttachToId!.Trim(), CreatedUtc = now });
            }

            BlackBoxStorageTargetEnum target = _Stores == null ? BlackBoxStorageTargetEnum.Database : _Settings.BlackBox.Storage.Target;
            if (target == BlackBoxStorageTargetEnum.Unknown) target = BlackBoxStorageTargetEnum.Database;
            artifact.StorageTarget = target;
            byte[]? inline = data;
            if (target != BlackBoxStorageTargetEnum.Database)
            {
                artifact.StorageKey = KeyFor(artifact);
                IBlackBoxStore store = _Stores!.Get(target);
                await store.WriteAsync(new BlackBoxObjectWrite
                {
                    Reference = Reference(artifact),
                    ContentType = artifact.MediaType,
                    Data = data,
                    Sha256 = artifact.Sha256
                }, token).ConfigureAwait(false);
                inline = null;
            }

            try
            {
                artifact = await _Database.Artifacts.CreateAsync(artifact, attachments, inline, token).ConfigureAwait(false);
            }
            catch
            {
                if (inline == null) await DeleteStoredAsync(artifact, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            artifact.Attachments = attachments;
            ArmadaMetrics.ArtifactsStored.Add(1, new KeyValuePair<string, object?>("origin", TelemetryLabel.Name(origin)));
            ArmadaMetrics.ArtifactBytesStored.Add(data.LongLength, new KeyValuePair<string, object?>("origin", TelemetryLabel.Name(origin)));
            await AnnounceAsync(artifact).ConfigureAwait(false);
            _Logging.Info(_Header + "stored " + artifact.Id + " (" + artifact.Name + ", " + artifact.SizeBytes + " bytes, " + target + ") in tenant " + tenantId);
            return artifact;
        }

        /// <summary>
        /// Record on the mission or turn whose run reads an artifact that it read untrusted input (AG-6.11). Any other reader records nothing.
        /// </summary>
        /// <param name="caller">Who reads it.</param>
        /// <param name="artifact">Artifact read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or artifact is null.</exception>
        public async Task RecordReadAsync(AuthContext caller, Artifact artifact, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(artifact);
            if (String.IsNullOrEmpty(caller.RunTokenId)) return;
            if (String.IsNullOrEmpty(caller.MissionId))
            {
                Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false);
                if (turn != null) await UntrustedInputRecorder.RecordAsync(_Database, _Logging, turn, "artifact", new List<string> { artifact.Id }, token).ConfigureAwait(false);
                return;
            }

            Mission? mission = await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false);
            if (mission != null) await UntrustedInputRecorder.RecordAsync(_Database, _Logging, mission, "artifact", new List<string> { artifact.Id }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(string? tenantId, string artifactId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(artifactId)) return false;
            return await _Database.Artifacts.ReadAsync(String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId, artifactId, token).ConfigureAwait(false) != null;
        }

        /// <summary>
        /// Read an artifact's record with its attachments. A run reads the artifacts of its own lineage and those
        /// attached to its mission; anyone else reads within their tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Artifact id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or id is null.</exception>
        public async Task<Artifact?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            Artifact? artifact = await _Database.Artifacts.ReadAsync(ScopeOf(caller), id, token).ConfigureAwait(false);
            if (artifact == null) return null;
            artifact.Attachments = await _Database.Artifacts.ReadAttachmentsAsync(artifact.Id, token).ConfigureAwait(false);
            if (!await RunMayReadAsync(caller, artifact, token).ConfigureAwait(false)) return null;
            return artifact;
        }

        /// <summary>
        /// Read an artifact's bytes.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Artifact id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact and its bytes, or null when it is not there for the caller.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or id is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the stored bytes are gone.</exception>
        public async Task<ArtifactContent?> ReadContentAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            Artifact? artifact = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (artifact == null) return null;
            byte[] data = await ReadBytesAsync(artifact, token).ConfigureAwait(false);
            return new ArtifactContent { Artifact = artifact, Data = data };
        }

        /// <summary>
        /// Read an artifact's bytes without a caller (the Admiral's own reads, for example seeding a scratch workspace).
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The bytes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when artifact is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the stored bytes are gone.</exception>
        public async Task<byte[]> ReadBytesAsync(Artifact artifact, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            if (artifact.StorageTarget == BlackBoxStorageTargetEnum.Database || _Stores == null)
                return await _Database.Artifacts.ReadContentAsync(artifact.Id, token).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("The bytes of artifact " + artifact.Id + " are gone.");
            IBlackBoxStore store = _Stores.Get(artifact.StorageTarget);
            using Stream stream = await store.OpenReadAsync(Reference(artifact), 0, null, token).ConfigureAwait(false);
            using MemoryStream buffer = new MemoryStream();
            await stream.CopyToAsync(buffer, token).ConfigureAwait(false);
            return buffer.ToArray();
        }

        /// <summary>
        /// Enumerate the caller's tenant's artifacts, one page. A run sees its lineage's artifacts.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Query (MissionId: produced by or attached to it; Employee).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public async Task<EnumerationResult<Artifact>> EnumerateAsync(AuthContext caller, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            string? lineageId = null;
            if (!String.IsNullOrEmpty(caller.RunTokenId))
            {
                // A run lists what its own mission has, or its lineage's artifacts, and nothing else of the tenant.
                if (String.IsNullOrEmpty(query.MissionId) && String.IsNullOrEmpty(caller.LineageId)) query.MissionId = caller.MissionId;
                if (String.IsNullOrEmpty(caller.MissionId) || !String.Equals(query.MissionId, caller.MissionId, StringComparison.Ordinal)) lineageId = caller.LineageId ?? "";
            }
            return await _Database.Artifacts.EnumerateAsync(query, ScopeOf(caller), lineageId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Attach an artifact to a mission, turn, report, finding or A2A file part.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Artifact id.</param>
        /// <param name="kind">What it is attached to.</param>
        /// <param name="targetId">The target's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The artifact with its attachments.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the artifact or its target is not found, or the target is not the run's to attach to.</exception>
        public async Task<Artifact> AttachAsync(AuthContext caller, string id, ArtifactAttachmentKindEnum kind, string targetId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(targetId)) throw new ArgumentNullException(nameof(targetId));
            Artifact artifact = await ReadAsync(caller, id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Artifact " + id + " not found.");
            await RequireTargetAsync(caller, artifact.TenantId ?? Constants.DefaultTenantId, kind, targetId.Trim(), caller.LineageId, token).ConfigureAwait(false);
            await _Database.Artifacts.AttachAsync(new ArtifactAttachment { ArtifactId = artifact.Id, TenantId = artifact.TenantId ?? Constants.DefaultTenantId, Kind = kind, TargetId = targetId.Trim(), CreatedUtc = _Time.GetUtcNow().UtcDateTime }, token).ConfigureAwait(false);
            artifact.Attachments = await _Database.Artifacts.ReadAttachmentsAsync(artifact.Id, token).ConfigureAwait(false);
            return artifact;
        }

        /// <summary>
        /// Delete an artifact and its bytes. A run cannot delete.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Artifact id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was deleted.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when a run tries to delete.</exception>
        public async Task<bool> DeleteAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!String.IsNullOrEmpty(caller.RunTokenId)) throw new UnauthorizedAccessException("A run cannot delete artifacts.");
            Artifact? artifact = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (artifact == null) return false;
            if (!caller.IsAdmin && !caller.IsTenantAdmin && !String.IsNullOrEmpty(artifact.UserId) && !String.Equals(artifact.UserId, caller.UserId, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("Only the person who stored the artifact, or an administrator, may delete it.");
            return await DeleteCoreAsync(artifact, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete artifacts whose retention ended. Called by the maintenance loop.
        /// </summary>
        /// <param name="limit">Most to delete in one pass.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were deleted.</returns>
        public async Task<int> SweepExpiredAsync(int limit = 200, CancellationToken token = default)
        {
            int deleted = 0;
            foreach (Artifact artifact in await _Database.Artifacts.EnumerateExpiredAsync(_Time.GetUtcNow().UtcDateTime, limit, token).ConfigureAwait(false))
            {
                try
                {
                    if (await DeleteCoreAsync(artifact, token).ConfigureAwait(false)) deleted++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "could not delete expired artifact " + artifact.Id + ": " + ex.Message);
                }
            }
            return deleted;
        }

        /// <summary>
        /// The media type a file name suggests, or application/octet-stream.
        /// </summary>
        /// <param name="name">File name.</param>
        /// <returns>The media type.</returns>
        public static string GuessMediaType(string? name)
        {
            string extension = String.IsNullOrEmpty(name) ? String.Empty : Path.GetExtension(name);
            return _MediaTypes.TryGetValue(extension, out string? type) ? type : "application/octet-stream";
        }

        #endregion

        #region Private-Methods

        // A global admin of an Admiral its owner runs reads every tenant's. A run and everyone else read their own.
        private string? ScopeOf(AuthContext caller)
        {
            return caller.IsAdmin && !_Settings.HostedMode && String.IsNullOrEmpty(caller.RunTokenId) ? null : TenantOf(caller);
        }

        /// <summary>
        /// The first redaction rule that finds a secret in a text, or null. Scanned in overlapping windows, because a rule has a time limit per call and one
        /// that ran out on a large file would pass it unread. A window that still runs out is refused, under the rule's name
        /// with Timeout, so nothing is stored unscanned.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>Name of the rule, or null.</returns>
        public string? FindSecret(string text)
        {
            for (int start = 0; start < text.Length; start += _ScanWindow - _ScanOverlap)
            {
                BlackBoxRedaction report = new BlackBoxRedaction();
                _Redactor.Redact(text.Substring(start, Math.Min(_ScanWindow, text.Length - start)), report);
                BlackBoxRedactionRuleCount? hit = report.RulesApplied.FirstOrDefault(r => r.Count > 0);
                if (hit != null) return hit.Rule;
                if (start + _ScanWindow >= text.Length) break;
            }

            return null;
        }

        private static string ValidateName(string? name)
        {
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
            string trimmed = name.Trim();
            if (trimmed.Length > Artifact.MaxNameLength) throw new ArgumentException("Name is longer than " + Artifact.MaxNameLength + " characters.", nameof(name));
            if (trimmed.Any(c => Char.IsControl(c))) throw new ArgumentException("Name holds a control character.", nameof(name));
            return trimmed;
        }

        private static byte[] Decode(ArtifactPutRequest request)
        {
            bool hasText = request.Text != null;
            bool hasBytes = !String.IsNullOrEmpty(request.ContentBase64);
            if (hasText == hasBytes) throw new ArgumentException("Give exactly one of Text and ContentBase64.", nameof(request));
            if (hasText) return Encoding.UTF8.GetBytes(request.Text!);
            try
            {
                return Convert.FromBase64String(request.ContentBase64!);
            }
            catch (FormatException)
            {
                throw new ArgumentException("ContentBase64 is not valid base64.", nameof(request));
            }
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private static ArtifactOriginEnum OriginOf(AuthContext caller)
        {
            if (!String.IsNullOrEmpty(caller.TurnId)) return ArtifactOriginEnum.Turn;
            if (!String.IsNullOrEmpty(caller.MissionId) || !String.IsNullOrEmpty(caller.RunTokenId)) return ArtifactOriginEnum.Mission;
            return ArtifactOriginEnum.Person;
        }

        private async Task<bool> RunMayReadAsync(AuthContext caller, Artifact artifact, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.RunTokenId)) return true;
            if (!String.IsNullOrEmpty(caller.LineageId) && String.Equals(caller.LineageId, artifact.LineageId, StringComparison.Ordinal)) return true;
            if (!String.IsNullOrEmpty(caller.MissionId))
            {
                if (String.Equals(caller.MissionId, artifact.MissionId, StringComparison.Ordinal)) return true;
                if (artifact.Attachments != null && artifact.Attachments.Any(a => a.Kind == ArtifactAttachmentKindEnum.Mission && a.TargetId == caller.MissionId)) return true;
                Mission? mission = await _Database.Missions.ReadAsync(artifact.TenantId, caller.MissionId, token).ConfigureAwait(false);
                if (mission != null && !String.IsNullOrEmpty(mission.LineageId) && String.Equals(mission.LineageId, artifact.LineageId, StringComparison.Ordinal)) return true;
            }

            // A file that came with an A2A task is for the run that does the task.
            foreach (ArtifactAttachment attachment in artifact.Attachments ?? new List<ArtifactAttachment>())
            {
                if (attachment.Kind == ArtifactAttachmentKindEnum.A2AFilePart && await DoesTaskAsync(caller, artifact.TenantId, attachment.TargetId, token).ConfigureAwait(false)) return true;
                // Evidence attached to a finding is for its author, its addressee and the runs of its lineage.
                if (attachment.Kind == ArtifactAttachmentKindEnum.Finding && await _Findings.MayReadAsync(caller, artifact.TenantId, attachment.TargetId, token).ConfigureAwait(false)) return true;
                if (attachment.Kind != ArtifactAttachmentKindEnum.Report) continue;
                // What a report below it refers to is for the manager that reads the report.
                Report? report = await _Database.Reports.ReadAsync(attachment.TargetId, token).ConfigureAwait(false);
                if (report != null && String.Equals(report.TenantId, artifact.TenantId, StringComparison.Ordinal) && await Reports.CanReadAsync(caller, report, token).ConfigureAwait(false)) return true;
            }

            return false;
        }

        private async Task RequireTargetAsync(AuthContext caller, string tenantId, ArtifactAttachmentKindEnum kind, string targetId, string? lineageId, CancellationToken token)
        {
            bool isRun = !String.IsNullOrEmpty(caller.RunTokenId);
            switch (kind)
            {
                case ArtifactAttachmentKindEnum.Mission:
                    await RequireMissionTargetAsync(caller, tenantId, targetId, lineageId, token).ConfigureAwait(false);
                    break;
                case ArtifactAttachmentKindEnum.A2AFilePart:
                    await RequireTaskTargetAsync(caller, tenantId, targetId, token).ConfigureAwait(false);
                    break;
                case ArtifactAttachmentKindEnum.Turn:
                    if (isRun && !String.Equals(caller.TurnId, targetId, StringComparison.Ordinal)) throw new KeyNotFoundException("Turn " + targetId + " is not the one this run is.");
                    if (await _Database.Turns.ReadAsync(tenantId, targetId, token).ConfigureAwait(false) == null) throw new KeyNotFoundException("Turn " + targetId + " not found.");
                    break;
                case ArtifactAttachmentKindEnum.Finding:
                    if (!await _Findings.MayReadAsync(caller, tenantId, targetId, token).ConfigureAwait(false)) throw new KeyNotFoundException("Finding " + targetId + " not found.");
                    break;
                case ArtifactAttachmentKindEnum.Report:
                    // A manager reads what a report refers to, so an employee attaches only to what it filed itself.
                    Report? report = await _Database.Reports.ReadAsync(targetId, token).ConfigureAwait(false);
                    if (report == null || !String.Equals(report.TenantId, tenantId, StringComparison.Ordinal)
                        || (isRun ? !String.Equals(report.EmployeeId, caller.EmployeeId, StringComparison.Ordinal) : !await Reports.CanReadAsync(caller, report, token).ConfigureAwait(false)))
                        throw new KeyNotFoundException("Report " + targetId + " not found.");
                    break;
            }
        }

        // What is attached to a task goes back to whoever asked for it, so a run may attach only to the task it does.
        private async Task RequireTaskTargetAsync(AuthContext caller, string tenantId, string taskId, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(caller.RunTokenId))
            {
                if (!await DoesTaskAsync(caller, tenantId, taskId, token).ConfigureAwait(false)) throw new KeyNotFoundException("Task " + taskId + " is not the one this run does.");
                return;
            }

            AgentTask? task = await _Database.AgentTasks.ReadAsync(taskId, token).ConfigureAwait(false);
            if (task == null || !String.Equals(task.TenantId ?? Constants.DefaultTenantId, tenantId, StringComparison.Ordinal)) throw new KeyNotFoundException("Task " + taskId + " not found.");
        }

        private async Task<bool> DoesTaskAsync(AuthContext caller, string? tenantId, string taskId, CancellationToken token)
        {
            AgentTask? task = await _Database.AgentTasks.ReadAsync(taskId, token).ConfigureAwait(false);
            if (task == null || !String.Equals(task.TenantId ?? Constants.DefaultTenantId, tenantId ?? Constants.DefaultTenantId, StringComparison.Ordinal)) return false;
            if (!String.IsNullOrEmpty(caller.ConversationId) && String.Equals(caller.ConversationId, task.ConversationId, StringComparison.Ordinal)) return true;
            if (String.IsNullOrEmpty(caller.MissionId)) return false;
            if (String.Equals(caller.MissionId, task.MissionId, StringComparison.Ordinal)) return true;
            if (String.IsNullOrEmpty(task.VoyageId)) return false;
            Mission? mission = await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false);
            return mission != null && String.Equals(mission.VoyageId, task.VoyageId, StringComparison.Ordinal);
        }

        // A mission gets its artifacts in its instructions, so a run may attach only within its own lineage: otherwise one
        // agent could put content in front of any other agent of the tenant.
        private async Task RequireMissionTargetAsync(AuthContext caller, string tenantId, string missionId, string? lineageId, CancellationToken token)
        {
            Mission target = await _Database.Missions.ReadAsync(tenantId, missionId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Mission " + missionId + " not found.");
            if (String.IsNullOrEmpty(caller.RunTokenId) || String.Equals(target.Id, caller.MissionId, StringComparison.Ordinal)) return;
            if (String.IsNullOrEmpty(lineageId) || !String.Equals(target.LineageId, lineageId, StringComparison.Ordinal))
                throw new KeyNotFoundException("Mission " + missionId + " not found in this run's lineage.");
        }

        private async Task CheckLimitsAsync(string tenantId, string? lineageId, long size, CancellationToken token)
        {
            long perArtifact = _Settings.Artifacts.MaxBytes;
            if (size > perArtifact) Refuse(new StorageLimitExceededException("Artifact", perArtifact, 0, size));
            if (!String.IsNullOrEmpty(lineageId))
            {
                long used = await _Database.Artifacts.SumBytesByLineageAsync(lineageId, token).ConfigureAwait(false);
                if (used + size > _Settings.Artifacts.MaxBytesPerLineage) Refuse(new StorageLimitExceededException("Lineage", _Settings.Artifacts.MaxBytesPerLineage, used, size));
            }
            TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenantId, token).ConfigureAwait(false);
            if (entitlements?.MaxArtifactStorageBytes != null)
            {
                long used = await _Database.Artifacts.SumBytesByTenantAsync(tenantId, token).ConfigureAwait(false);
                if (used + size > entitlements.MaxArtifactStorageBytes.Value) Refuse(new StorageLimitExceededException("TenantArtifacts", entitlements.MaxArtifactStorageBytes.Value, used, size));
            }
        }

        private static void Refuse(StorageLimitExceededException ex)
        {
            ArmadaMetrics.ArtifactsRefused.Add(1, new KeyValuePair<string, object?>("reason", StorageLimitExceededException.ErrorCode));
            throw ex;
        }

        private string KeyFor(Artifact artifact)
        {
            // Beside the black box prefix, never under it: the black box's orphan sweep deletes unknown keys under its own.
            string prefix = _Settings.BlackBox.Storage.KeyPrefix.Trim('/') + "-artifacts";
            return BlackBoxKeyLayout.BuildKey(BlackBoxKeyLayout.BuildEntryPrefix(prefix, artifact.TenantId, null, artifact.CreatedUtc, artifact.Id), "content");
        }

        private static BlackBoxObjectRef Reference(Artifact artifact)
        {
            return new BlackBoxObjectRef { Target = artifact.StorageTarget, EntryId = artifact.Id, ObjectId = artifact.Id, Name = artifact.Name, StorageKey = artifact.StorageKey };
        }

        private async Task<bool> DeleteCoreAsync(Artifact artifact, CancellationToken token)
        {
            bool deleted = await _Database.Artifacts.DeleteAsync(artifact.Id, token).ConfigureAwait(false);
            if (deleted) await DeleteStoredAsync(artifact, token).ConfigureAwait(false);
            return deleted;
        }

        private async Task DeleteStoredAsync(Artifact artifact, CancellationToken token)
        {
            if (artifact.StorageTarget == BlackBoxStorageTargetEnum.Database || _Stores == null || String.IsNullOrEmpty(artifact.StorageKey)) return;
            try
            {
                await _Stores.Get(artifact.StorageTarget).DeleteAsync(Reference(artifact), token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not delete the stored bytes of artifact " + artifact.Id + ": " + ex.Message);
            }
        }

        private async Task AnnounceAsync(Artifact artifact)
        {
            ArmadaEvent evt = new ArmadaEvent(Artifact.CreatedEventType, "Artifact " + artifact.Name + " (" + artifact.SizeBytes + " bytes) was stored.")
            {
                TenantId = artifact.TenantId,
                UserId = artifact.UserId,
                EntityType = "artifact",
                EntityId = artifact.Id,
                MissionId = artifact.MissionId,
                EmployeeId = artifact.EmployeeId,
                LineageId = artifact.LineageId
            };
            try
            {
                await _Database.Events.CreateAsync(evt).ConfigureAwait(false);
                OnEvent?.Invoke(evt);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not announce artifact " + artifact.Id + ": " + ex.Message);
            }
        }

        #endregion
    }
}
