namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Employee memory (AG-5.1): notes scoped to an employee, to its team and to its organization beside the tenant memories of
    /// 1.x. A run reads what <see cref="MemoryAccess"/> gives its employee and writes only its own notes; a person reads and
    /// edits the notes of every employee they can see. Every update names the version it read. Each employee has a small pinned
    /// set that its prompts carry (<see cref="EmployeeNotesSection"/>). Thread safe.
    /// </summary>
    public sealed class EmployeeMemoryService
    {
        #region Private-Members

        private readonly string _Header = "[EmployeeMemoryService] ";
        // Newest messages of an employee's own thread that are looked through for a person's.
        private const int OwnThreadMessages = 200;

        // A run writes notes with nobody asked, so what one employee can store that way ends.
        internal const int MaxRunNoteBytes = 32768;
        internal const int MaxRunNotes = 1000;

        private readonly DatabaseDriver _Database;
        private readonly MemorySettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly IFreezeGate _Freezes;
        private readonly MemoryService _Tenant;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Memory settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="freezes">Freeze gate, or null to read freezes from the database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database, settings or logging is null.</exception>
        public EmployeeMemoryService(DatabaseDriver database, MemorySettings settings, LoggingModule logging, IFreezeGate? freezes = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Freezes = freezes ?? new FreezeGate(database);
            _Tenant = new MemoryService(database, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of the notes on an employee's page: the notes that belong to it, and with <paramref name="reads"/> what its
        /// runs read as well. A run sees only what its own employee reads.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">The employee.</param>
        /// <param name="request">Filters and paging; null for defaults.</param>
        /// <param name="reads">Whether to include its managers' team notes and its organization's notes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of notes, pinned first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null or employeeId is empty.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller cannot see the employee.</exception>
        public async Task<EnumerationResult<Memory>> EnumerateAsync(AuthContext caller, string employeeId, MemoryEnumerateRequest? request, bool reads, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            request ??= new MemoryEnumerateRequest();
            Employee owner = await ReadOwnerAsync(caller, employeeId.Trim(), token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = await TreeAsync(owner.TenantId, token).ConfigureAwait(false);
            if (IsRun(caller) && !OrganizationLines.InSubtree(byId, owner.Id, caller.EmployeeId!))
                throw new KeyNotFoundException("Employee not found: " + employeeId);

            MemoryReach reach = MemoryAccess.PageOf(byId, owner.Id, reads);
            if (IsRun(caller)) reach = Intersect(reach, MemoryAccess.ReachOf(byId, caller.EmployeeId!, false));
            request.Reach = reach;
            request.EmployeeId = null;
            request.ApplyDefaultSort(false);
            return await _Database.Memories.EnumerateAsync(request, owner.TenantId ?? Constants.DefaultTenantId, null, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Search memory as <c>search_memory</c> does. A run searches the tenant memories it could read in 1.x and every note
        /// its employee reads. A person searches tenant memories, or one employee's notes and what it reads when
        /// <paramref name="employeeId"/> names one.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Filters and paging; null for defaults.</param>
        /// <param name="employeeId">For a person, the employee whose notes to search; ignored for a run.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of memories.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the person cannot see the employee named.</exception>
        public async Task<EnumerationResult<Memory>> SearchAsync(AuthContext caller, MemoryEnumerateRequest? request, string? employeeId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            request ??= new MemoryEnumerateRequest();
            if (IsRun(caller))
            {
                Dictionary<string, Employee> byId = await TreeAsync(caller.TenantId, token).ConfigureAwait(false);
                request.Reach = byId.ContainsKey(caller.EmployeeId!) ? MemoryAccess.ReachOf(byId, caller.EmployeeId!, true) : MemoryReach.TenantOnly;
                return await _Tenant.EnumerateAsync(caller, request, token).ConfigureAwait(false);
            }

            if (!String.IsNullOrWhiteSpace(employeeId)) return await EnumerateAsync(caller, employeeId, request, true, token).ConfigureAwait(false);
            request.Reach = MemoryReach.TenantOnly;
            return await _Tenant.EnumerateAsync(caller, request, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read a memory, tenant memory or note, when the caller may.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Memory id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The memory, or null when it does not exist or the caller may not read it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null or id is empty.</exception>
        public async Task<Memory?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            Memory? memory = await _Database.Memories.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            if (memory == null) return null;
            if (memory.MemoryScope == MemoryScopeEnum.Tenant) return await _Tenant.ReadAsync(caller, memory.Id, token).ConfigureAwait(false);
            return await CanReadNoteAsync(caller, memory, token).ConfigureAwait(false) ? memory : null;
        }

        /// <summary>
        /// Write a note into an employee's memory. A note with the key of one the owner already has in that scope replaces it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">The employee the note belongs to: itself, the manager of the team, or the root.</param>
        /// <param name="request">The note.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored note.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or employeeId is empty.</exception>
        /// <exception cref="ArgumentException">Thrown when the content is empty or the scope is Tenant.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller cannot see the employee.</exception>
        /// <exception cref="MemoryRefusedException">Thrown when the rules refuse the write, the pin or the version.</exception>
        /// <exception cref="FrozenException">Thrown when a freeze holds the run.</exception>
        public async Task<Memory> CreateAsync(AuthContext caller, string employeeId, MemoryNoteRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrWhiteSpace(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (String.IsNullOrWhiteSpace(request.Content)) throw new ArgumentException("Note content is required.");
            MemoryScopeEnum scope = request.MemoryScope ?? MemoryScopeEnum.Employee;
            if (scope == MemoryScopeEnum.Tenant) throw new ArgumentException("A note belongs to an employee: use Employee, Team or Organization. Tenant memories are written at /api/v1/memories.");

            Employee owner = await ReadOwnerAsync(caller, employeeId.Trim(), token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = await TreeAsync(owner.TenantId, token).ConfigureAwait(false);
            await CheckWriteAsync(caller, byId, owner, scope, token).ConfigureAwait(false);

            Memory note = new Memory
            {
                TenantId = owner.TenantId,
                UserId = caller.UserId,
                Scope = ScopeEnum.TenantWide,
                MemoryScope = scope,
                EmployeeId = owner.Id,
                Content = request.Content!,
                SourceKind = IsRun(caller) ? MemorySourceKindEnum.Conversation : MemorySourceKindEnum.Manual
            };
            Apply(note, request);
            CheckRunSize(caller, note);
            await CheckOwnerReportAsync(caller, token).ConfigureAwait(false);
            await StampAsync(caller, note, request.FromUntrusted == true, token).ConfigureAwait(false);
            Memory? existing = String.IsNullOrWhiteSpace(note.Key) ? null : await FindByKeyAsync(_Database, owner, scope, note.Key!, token).ConfigureAwait(false);
            if (IsRun(caller) && existing != null && existing.FromUntrusted) note.FromUntrusted = true;
            if (IsRun(caller) && note.Pinned && note.FromUntrusted)
                throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, "The note came from untrusted content; only a person or a manager above " + owner.Name + " may pin it. Write it unpinned.");

            if (existing != null)
            {
                if (request.ExpectedVersion.HasValue && request.ExpectedVersion.Value != existing.Version)
                    throw new MemoryRefusedException(MemoryRefusedException.VersionConflict, "The note with key " + note.Key + " is at version " + existing.Version + ", not " + request.ExpectedVersion.Value + ". Read it again, then decide.", existing.Version);
                note.Id = existing.Id;
                note.CreatedUtc = existing.CreatedUtc;
                note.Version = existing.Version + 1;
                note.LastUpdateUtc = DateTime.UtcNow;
                if (note.Pinned) await CheckPinRoomAsync(owner, note, token).ConfigureAwait(false);
                if (!await _Database.Memories.TryUpdateAsync(note, existing.Version, token).ConfigureAwait(false))
                    throw new MemoryRefusedException(MemoryRefusedException.VersionConflict, "The note with key " + note.Key + " changed while it was being replaced. Read it again, then decide.");
                Count(note, caller);
                return note;
            }

            if (IsRun(caller)) await CheckRunRoomAsync(owner, token).ConfigureAwait(false);
            if (note.Pinned) await CheckPinRoomAsync(owner, note, token).ConfigureAwait(false);
            note.Version = 1;
            note.CreatedUtc = DateTime.UtcNow;
            note.LastUpdateUtc = note.CreatedUtc;
            await _Database.Memories.CreateAsync(note, token).ConfigureAwait(false);
            _Logging.Info(_Header + "wrote " + scope + " note " + note.Id + " for " + owner.Id);
            Count(note, caller);
            return note;
        }

        /// <summary>
        /// Change a note. The caller names the version it read; a note that has moved on since is refused. A tenant memory is
        /// changed as in 1.x, and its version is checked when one is given.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Memory id.</param>
        /// <param name="request">The changes and the expected version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The changed memory.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or id is empty.</exception>
        /// <exception cref="ArgumentException">Thrown when a note's update has no expected version.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the memory does not exist or the caller cannot read it.</exception>
        /// <exception cref="MemoryRefusedException">Thrown when the rules refuse the change, the pin or the version.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not change a tenant memory.</exception>
        /// <exception cref="FrozenException">Thrown when a freeze holds the run.</exception>
        public async Task<Memory> UpdateAsync(AuthContext caller, string id, MemoryNoteRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            Memory current = await ReadAsync(caller, id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Memory not found: " + id);
            if (current.MemoryScope == MemoryScopeEnum.Tenant)
            {
                if (request.ExpectedVersion.HasValue && request.ExpectedVersion.Value != current.Version)
                    throw new MemoryRefusedException(MemoryRefusedException.VersionConflict, "The memory is at version " + current.Version + ", not " + request.ExpectedVersion.Value + ". Read it again, then decide.", current.Version);
                Apply(current, request);
                return await _Tenant.UpdateAsync(caller, current, token).ConfigureAwait(false);
            }

            if (!request.ExpectedVersion.HasValue) throw new ArgumentException("expectedVersion is required: name the version of the note you read.");
            if (request.ExpectedVersion.Value != current.Version)
                throw new MemoryRefusedException(MemoryRefusedException.VersionConflict, "The note is at version " + current.Version + ", not " + request.ExpectedVersion.Value + ". Read it again, then decide.", current.Version);

            Employee owner = await ReadOwnerAsync(caller, current.EmployeeId!, token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = await TreeAsync(owner.TenantId, token).ConfigureAwait(false);
            bool pinOnly = OnlyPin(request);
            bool pinning = request.Pinned == true && !current.Pinned;
            if (IsRun(caller) && pinOnly)
            {
                await CheckRunAsync(caller, token).ConfigureAwait(false);
                string? problem = MemoryAccess.RunPinProblem(byId, caller.EmployeeId!, current);
                if (problem != null) throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, problem);
            }
            else
            {
                await CheckWriteAsync(caller, byId, owner, current.MemoryScope, token).ConfigureAwait(false);
                if (IsRun(caller) && pinning)
                {
                    string? problem = MemoryAccess.RunPinProblem(byId, caller.EmployeeId!, current);
                    if (problem != null) throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, problem);
                }
            }

            Apply(current, request);
            CheckRunSize(caller, current);
            if (!pinOnly) await CheckOwnerReportAsync(caller, token).ConfigureAwait(false);
            if (request.FromUntrusted == true || UntrustedContent.HasBlock(current.Content) || UntrustedContent.HasBlock(current.Summary)) current.FromUntrusted = true;
            if (IsRun(caller) && !pinOnly && !current.FromUntrusted) current.FromUntrusted = await HasReadUntrustedAsync(caller, token).ConfigureAwait(false);
            if (IsRun(caller) && current.Pinned && current.FromUntrusted && MemoryAccess.RunPinProblem(byId, caller.EmployeeId!, current) != null)
                throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, "The note now holds untrusted content; only a person or a manager above " + owner.Name + " may keep it pinned.");
            if (current.Pinned) await CheckPinRoomAsync(owner, current, token).ConfigureAwait(false);

            int expected = current.Version;
            current.Version = expected + 1;
            current.LastUpdateUtc = DateTime.UtcNow;
            if (!await _Database.Memories.TryUpdateAsync(current, expected, token).ConfigureAwait(false))
            {
                Memory? now = await _Database.Memories.ReadAsync(current.Id, token).ConfigureAwait(false);
                throw new MemoryRefusedException(MemoryRefusedException.VersionConflict, "The note changed while it was being saved. Read it again, then decide.", now?.Version);
            }

            Count(current, caller);
            return current;
        }

        /// <summary>
        /// Delete a memory, tenant memory or note, that the caller may change.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Memory id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null or id is empty.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the memory does not exist or the caller cannot read it.</exception>
        /// <exception cref="MemoryRefusedException">Thrown when the caller may not delete the note.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not delete a tenant memory.</exception>
        /// <exception cref="FrozenException">Thrown when a freeze holds the run.</exception>
        public async Task DeleteAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Memory current = await ReadAsync(caller, id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Memory not found: " + id);
            if (current.MemoryScope == MemoryScopeEnum.Tenant)
            {
                await _Tenant.DeleteAsync(caller, current.Id, token).ConfigureAwait(false);
                return;
            }

            Employee owner = await ReadOwnerAsync(caller, current.EmployeeId!, token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = await TreeAsync(owner.TenantId, token).ConfigureAwait(false);
            await CheckWriteAsync(caller, byId, owner, current.MemoryScope, token).ConfigureAwait(false);
            await _Database.Memories.DeleteAsync(current.Id, token).ConfigureAwait(false);
            _Logging.Info(_Header + "deleted note " + current.Id + " of " + owner.Id);
        }

        /// <summary>
        /// The pinned notes an employee's prompts carry, its own first, then its managers' team notes nearest first, then its
        /// organization's, each group by salience and then newest.
        /// </summary>
        /// <param name="tenantId">Tenant of the employee.</param>
        /// <param name="employeeId">The employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The notes, in the order a prompt shows them.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employeeId is empty.</exception>
        public async Task<List<Memory>> ReadPinnedAsync(string? tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            Dictionary<string, Employee> byId = await TreeAsync(tenantId, token).ConfigureAwait(false);
            if (!byId.ContainsKey(employeeId)) return new List<Memory>();
            List<string> managers = OrganizationLines.Managers(byId, employeeId).Select(m => m.Id).ToList();
            MemoryReach reach = new MemoryReach();
            reach.Employee.Add(employeeId);
            reach.Team.Add(employeeId);
            reach.Team.AddRange(managers);
            reach.Organization.Add(OrganizationLines.RootOf(byId, employeeId));
            MemoryEnumerateRequest request = new MemoryEnumerateRequest { Reach = reach, Pinned = true, SortBy = MemorySortEnum.Salience, Order = EnumerationOrderEnum.CreatedDescending };
            request.MaxResults = Math.Min(200, _Settings.PinnedNotesPerEmployee * (managers.Count + 3));
            EnumerationResult<Memory> page = await _Database.Memories.EnumerateAsync(request, tenantId ?? Constants.DefaultTenantId, null, null, token).ConfigureAwait(false);
            List<string> order = new List<string> { employeeId };
            order.AddRange(managers);
            return page.Objects
                .OrderBy(m => m.MemoryScope == MemoryScopeEnum.Organization ? 2 : (m.MemoryScope == MemoryScopeEnum.Employee ? 0 : 1))
                .ThenBy(m => Math.Max(0, order.IndexOf(m.EmployeeId ?? "")))
                .ThenByDescending(m => m.Salience)
                .ThenByDescending(m => m.LastUpdateUtc)
                .ToList();
        }

        /// <summary>
        /// Write a lesson as Armada (the Recorder) into an employee's own notes, replacing the lesson with the same key.
        /// </summary>
        /// <param name="owner">The employee that learns it.</param>
        /// <param name="key">Stable key of the lesson.</param>
        /// <param name="summary">One line.</param>
        /// <param name="content">The lesson.</param>
        /// <param name="lineageId">The lineage it was learned in.</param>
        /// <param name="recorderEmployeeId">The Recorder employee, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored lesson and whether it replaced one.</returns>
        /// <exception cref="ArgumentNullException">Thrown when owner is null or key or content is empty.</exception>
        public async Task<Memory> WriteLessonAsync(Employee owner, string key, string summary, string content, string lineageId, string? recorderEmployeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(owner);
            if (String.IsNullOrWhiteSpace(key)) throw new ArgumentNullException(nameof(key));
            if (String.IsNullOrWhiteSpace(content)) throw new ArgumentNullException(nameof(content));
            Memory note = new Memory
            {
                TenantId = owner.TenantId,
                Scope = ScopeEnum.TenantWide,
                MemoryScope = MemoryScopeEnum.Employee,
                EmployeeId = owner.Id,
                Type = MemoryTypeEnum.Procedural,
                Topic = "lessons",
                Key = key,
                Summary = summary,
                Content = Clip(content, _Settings.LessonMaxBytes),
                Salience = 0.6,
                SourceKind = MemorySourceKindEnum.Lesson,
                SourceDetail = "Lineage " + lineageId,
                LineageId = lineageId,
                WrittenByEmployeeId = recorderEmployeeId,
                Tags = new List<string> { "lesson" }
            };

            for (int attempt = 0; attempt < 3; attempt++)
            {
                Memory? existing = await FindByKeyAsync(_Database, owner, MemoryScopeEnum.Employee, key, token).ConfigureAwait(false);
                if (existing == null)
                {
                    note.CreatedUtc = DateTime.UtcNow;
                    note.LastUpdateUtc = note.CreatedUtc;
                    await _Database.Memories.CreateAsync(note, token).ConfigureAwait(false);
                    MemoryTelemetry.Written(note.MemoryScope, MemoryTelemetry.OriginLesson);
                    return note;
                }

                if (String.Equals(existing.Content, note.Content, StringComparison.Ordinal) && String.Equals(existing.Summary, note.Summary, StringComparison.Ordinal)) return existing;
                note.Id = existing.Id;
                note.CreatedUtc = existing.CreatedUtc;
                note.Pinned = existing.Pinned;
                note.Version = existing.Version + 1;
                note.LastUpdateUtc = DateTime.UtcNow;
                if (await _Database.Memories.TryUpdateAsync(note, existing.Version, token).ConfigureAwait(false))
                {
                    MemoryTelemetry.Written(note.MemoryScope, MemoryTelemetry.OriginLesson);
                    return note;
                }
            }

            throw new InvalidOperationException("The lesson " + key + " of " + owner.Id + " kept changing while it was being replaced.");
        }

        #endregion

        #region Private-Methods

        private static bool IsRun(AuthContext caller)
        {
            return !String.IsNullOrEmpty(caller.EmployeeId);
        }

        private async Task<Employee> ReadOwnerAsync(AuthContext caller, string employeeId, CancellationToken token)
        {
            Employee? owner = await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            if (owner == null) throw new KeyNotFoundException("Employee not found: " + employeeId);
            if (!caller.IsAdmin && !String.Equals(owner.TenantId ?? Constants.DefaultTenantId, caller.TenantId ?? Constants.DefaultTenantId, StringComparison.Ordinal))
                throw new KeyNotFoundException("Employee not found: " + employeeId);
            if (!IsRun(caller) && !ScopedVisibility.CanView(caller, owner.Scope, owner.TenantId, owner.UserId))
                throw new KeyNotFoundException("Employee not found: " + employeeId);
            return owner;
        }

        private async Task<Dictionary<string, Employee>> TreeAsync(string? tenantId, CancellationToken token)
        {
            List<Employee> all = await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId ?? Constants.DefaultTenantId), null, token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = new Dictionary<string, Employee>(StringComparer.Ordinal);
            foreach (Employee employee in all) byId[employee.Id] = employee;
            return byId;
        }

        private async Task<bool> CanReadNoteAsync(AuthContext caller, Memory note, CancellationToken token)
        {
            if (String.IsNullOrEmpty(note.EmployeeId)) return false;
            if (!caller.IsAdmin && !String.Equals(note.TenantId ?? Constants.DefaultTenantId, caller.TenantId ?? Constants.DefaultTenantId, StringComparison.Ordinal)) return false;
            if (IsRun(caller))
            {
                Dictionary<string, Employee> byId = await TreeAsync(note.TenantId, token).ConfigureAwait(false);
                return MemoryAccess.RunCanRead(byId, caller.EmployeeId!, note);
            }

            Employee? owner = await _Database.Employees.ReadAsync(note.EmployeeId, token).ConfigureAwait(false);
            return owner != null && ScopedVisibility.CanView(caller, owner.Scope, owner.TenantId, owner.UserId);
        }

        private async Task CheckWriteAsync(AuthContext caller, Dictionary<string, Employee> byId, Employee owner, MemoryScopeEnum scope, CancellationToken token)
        {
            if (IsRun(caller))
            {
                await CheckRunAsync(caller, token).ConfigureAwait(false);
                string? problem = MemoryAccess.RunWriteProblem(byId, caller.EmployeeId!, scope, owner);
                if (problem != null) throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, problem);
                return;
            }

            string? shape = MemoryAccess.ShapeProblem(byId, scope, owner);
            if (shape != null) throw new ArgumentException(shape);
        }

        private async Task CheckRunAsync(AuthContext caller, CancellationToken token)
        {
            FreezeHold? hold = await _Freezes.FindHoldAsync(caller.TenantId ?? "", caller.EmployeeId, caller.LineageId, token).ConfigureAwait(false);
            if (hold != null) throw new FrozenException(hold);

            // AG-2.12: nothing from a private conversation is written to the executive's shared memory.
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false);
            if (turn != null && !String.IsNullOrEmpty(turn.ConversationId))
            {
                Conversation? conversation = await _Database.Conversations.ReadByIdAsync(turn.ConversationId, token).ConfigureAwait(false);
                if (conversation != null && !conversation.Shared && !await IsOwnWorkAsync(turn, conversation, token).ConfigureAwait(false))
                    throw new MemoryRefusedException(MemoryRefusedException.PrivateConversation, "This conversation is private, so nothing from it goes into notes, and no later wake or mission of yours would know it. When your later work needs it, ask the person to share this conversation and to say it again; when it is only about them, keep it with a user-specific tenant memory.");
            }
        }

        // The thread in which an employee gets its wakes and assignments is nobody's private conversation, until a person writes in it.
        private async Task<bool> IsOwnWorkAsync(Turn turn, Conversation conversation, CancellationToken token)
        {
            if (turn.Kind == TurnKindEnum.Message || String.IsNullOrEmpty(turn.EmployeeId)) return false;
            if (await _Database.AgentTasks.ReadThreadAsync(turn.EmployeeId, token).ConfigureAwait(false) != conversation.Id) return false;
            ConversationMessagePage page = await _Database.ConversationMessages.EnumerateAsync(turn.TenantId, conversation.Id, null, OwnThreadMessages, token).ConfigureAwait(false);
            return page.Messages.All(m => m.Role != ConversationMessageRoleEnum.User);
        }

        private async Task StampAsync(AuthContext caller, Memory note, bool untrusted, CancellationToken token)
        {
            note.WrittenByEmployeeId = IsRun(caller) ? caller.EmployeeId : null;
            note.WrittenByUserId = IsRun(caller) ? null : caller.UserId;
            note.LineageId = caller.LineageId;
            note.FromUntrusted = untrusted || UntrustedContent.HasBlock(note.Content) || UntrustedContent.HasBlock(note.Summary);
            if (!IsRun(caller)) return;

            if (!note.FromUntrusted) note.FromUntrusted = await HasReadUntrustedAsync(caller, token).ConfigureAwait(false);

            // AG-2.14: a note written because a member asked stores that member.
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(caller.TurnId, token).ConfigureAwait(false);
            if (turn != null && turn.Kind == TurnKindEnum.Message && !String.IsNullOrEmpty(turn.UserId)) note.RequestedByUserId = turn.UserId;
        }

        // A run says in its own words what it read, so the note is judged by the run and not by its text: its mission, its
        // conversation and the kind of its lineage, as a post to the outside is (AG-8.18).
        private async Task<bool> HasReadUntrustedAsync(AuthContext caller, CancellationToken token)
        {
            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            Mission? mission = String.IsNullOrEmpty(caller.MissionId) ? null : await _Database.Missions.ReadAsync(tenantId, caller.MissionId, token).ConfigureAwait(false);
            if (mission != null && (UntrustedContent.HasBlock(mission.Title) || UntrustedContent.HasBlock(mission.Description))) return true;
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(tenantId, caller.TurnId, token).ConfigureAwait(false);
            AuthorityActor actor = new AuthorityActor
            {
                TenantId = tenantId,
                MissionId = caller.MissionId,
                ConversationId = caller.ConversationId ?? turn?.ConversationId,
                LineageId = caller.LineageId ?? mission?.LineageId ?? turn?.LineageId
            };
            return await new OutwardLimits(_Database).HasReadUntrustedAsync(actor, token).ConfigureAwait(false);
        }

        // A note is read by managers, by the team and by the people who see the employee; a report for an owner is for one person.
        private async Task CheckOwnerReportAsync(AuthContext caller, CancellationToken token)
        {
            if (IsRun(caller) && await OwnerReportReads.HasAsync(_Database, caller.TenantId, caller.TurnId, caller.MissionId, token).ConfigureAwait(false))
                throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, "This run read a report written for an owner, and others read notes. File what matters as a report: it goes to the owner only.");
        }

        private static void CheckRunSize(AuthContext caller, Memory note)
        {
            if (IsRun(caller) && Bytes(note) > MaxRunNoteBytes)
                throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, "The note is " + Bytes(note) + " bytes, over the " + MaxRunNoteBytes + " an employee may write. Keep the part that matters.");
        }

        private async Task CheckRunRoomAsync(Employee owner, CancellationToken token)
        {
            MemoryReach reach = new MemoryReach();
            reach.Employee.Add(owner.Id);
            reach.Team.Add(owner.Id);
            reach.Organization.Add(owner.Id);
            MemoryEnumerateRequest request = new MemoryEnumerateRequest { Reach = reach, MaxResults = 1 };
            EnumerationResult<Memory> page = await _Database.Memories.EnumerateAsync(request, owner.TenantId ?? Constants.DefaultTenantId, null, null, token).ConfigureAwait(false);
            if (page.TotalRecords >= MaxRunNotes)
                throw new MemoryRefusedException(MemoryRefusedException.NotAllowed, owner.Name + " already has " + page.TotalRecords + " notes, the most it may add to by itself. Change or delete one of its own first.");
        }

        internal static async Task<Memory?> FindByKeyAsync(DatabaseDriver database, Employee owner, MemoryScopeEnum scope, string key, CancellationToken token)
        {
            MemoryReach reach = new MemoryReach();
            if (scope == MemoryScopeEnum.Employee) reach.Employee.Add(owner.Id);
            else if (scope == MemoryScopeEnum.Team) reach.Team.Add(owner.Id);
            else reach.Organization.Add(owner.Id);
            MemoryEnumerateRequest request = new MemoryEnumerateRequest { Reach = reach, Key = key.Trim(), MaxResults = 1 };
            EnumerationResult<Memory> page = await database.Memories.EnumerateAsync(request, owner.TenantId ?? Constants.DefaultTenantId, null, null, token).ConfigureAwait(false);
            return page.Objects.FirstOrDefault();
        }

        private async Task CheckPinRoomAsync(Employee owner, Memory note, CancellationToken token)
        {
            MemoryReach reach = new MemoryReach();
            reach.Employee.Add(owner.Id);
            reach.Team.Add(owner.Id);
            reach.Organization.Add(owner.Id);
            MemoryEnumerateRequest request = new MemoryEnumerateRequest { Reach = reach, Pinned = true, MaxResults = 1000 };
            EnumerationResult<Memory> page = await _Database.Memories.EnumerateAsync(request, owner.TenantId ?? Constants.DefaultTenantId, null, null, token).ConfigureAwait(false);
            List<Memory> others = page.Objects.Where(m => !String.Equals(m.Id, note.Id, StringComparison.Ordinal)).ToList();
            if (others.Count + 1 > _Settings.PinnedNotesPerEmployee)
                throw new MemoryRefusedException(MemoryRefusedException.PinLimit, owner.Name + " already has " + others.Count + " pinned notes, the most it may have. Unpin one first.");
            int bytes = others.Sum(Bytes) + Bytes(note);
            if (bytes > _Settings.PinnedBytesPerEmployee)
                throw new MemoryRefusedException(MemoryRefusedException.PinLimit, "Pinning this note would make " + owner.Name + "'s pinned notes " + bytes + " bytes, over the " + _Settings.PinnedBytesPerEmployee + " allowed. Shorten it or unpin another.");
        }

        private static int Bytes(Memory note)
        {
            return Encoding.UTF8.GetByteCount(note.Content ?? "") + Encoding.UTF8.GetByteCount(note.Summary ?? "");
        }

        private static void Apply(Memory memory, MemoryNoteRequest request)
        {
            if (request.Type.HasValue) memory.Type = request.Type.Value;
            if (request.Topic != null) memory.Topic = request.Topic;
            if (request.Key != null) memory.Key = String.IsNullOrWhiteSpace(request.Key) ? null : request.Key.Trim();
            if (request.Summary != null) memory.Summary = request.Summary;
            if (request.Content != null) memory.Content = request.Content;
            if (request.Salience.HasValue) memory.Salience = request.Salience.Value;
            if (request.Tags != null) memory.Tags = request.Tags;
            if (request.Pinned.HasValue) memory.Pinned = request.Pinned.Value;
            if (request.VesselId != null) memory.VesselId = String.IsNullOrWhiteSpace(request.VesselId) ? null : request.VesselId.Trim();
            if (request.SourceDetail != null) memory.SourceDetail = request.SourceDetail;
            CollectionBounds.Validate(memory);
        }

        private static bool OnlyPin(MemoryNoteRequest request)
        {
            return request.Pinned.HasValue && request.Type == null && request.Topic == null && request.Key == null && request.Summary == null && request.Content == null
                && request.Salience == null && request.Tags == null && request.VesselId == null && request.SourceDetail == null && request.FromUntrusted == null;
        }

        private static MemoryReach Intersect(MemoryReach page, MemoryReach run)
        {
            return new MemoryReach
            {
                Tenant = page.Tenant && run.Tenant,
                Employee = page.Employee.Intersect(run.Employee, StringComparer.Ordinal).ToList(),
                Team = page.Team.Intersect(run.Team, StringComparer.Ordinal).ToList(),
                Organization = page.Organization.Intersect(run.Organization, StringComparer.Ordinal).ToList()
            };
        }

        private static void Count(Memory note, AuthContext caller)
        {
            MemoryTelemetry.Written(note.MemoryScope, IsRun(caller) ? MemoryTelemetry.OriginRun : MemoryTelemetry.OriginPerson);
        }

        private static string Clip(string text, int maxBytes)
        {
            if (Encoding.UTF8.GetByteCount(text) <= maxBytes) return text;
            StringBuilder builder = new StringBuilder();
            int used = 0;
            foreach (char c in text)
            {
                int size = Encoding.UTF8.GetByteCount(new[] { c });
                if (used + size > maxBytes - 3) break;
                builder.Append(c);
                used += size;
            }

            return builder.ToString().TrimEnd() + "...";
        }

        #endregion
    }
}
