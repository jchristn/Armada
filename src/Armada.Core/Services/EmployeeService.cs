namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The one owner of writes to employees: create, update (which also moves an employee), retire and roll back. Every
    /// surface calls it, so each applies the same scoping, the same checks and the same revision rules. A change to the
    /// definition writes a revision. A change to the name, the title, the place in the tree or the scope does not.
    /// Thread-safe once configured.
    /// </summary>
    public class EmployeeService
    {
        #region Public-Members

        /// <summary>
        /// Times a write is prepared again after another writer changed the employee first. The default is 20 and the
        /// minimum is 1.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1.</exception>
        public int MaxWriteAttempts
        {
            get => _MaxWriteAttempts;
            set => _MaxWriteAttempts = value >= 1 ? value : throw new ArgumentOutOfRangeException(nameof(MaxWriteAttempts), value, "MaxWriteAttempts must be 1 or more.");
        }

        /// <summary>
        /// The organization tree, with the depth limit writes are held to.
        /// </summary>
        public OrganizationTreeService Tree => _Tree;

        /// <summary>
        /// The health the org chart shows on each employee.
        /// </summary>
        public OrganizationHealth Health { get; }

        /// <summary>
        /// Called after each stored change, for example to send employee.changed over the WebSocket. Null calls nothing. It
        /// must not throw: the change is already stored. A retirement is one change, and the reports it moves raise none.
        /// </summary>
        public Action<EmployeeChange>? OnEmployeeChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly OrganizationTreeService _Tree;
        private readonly CaptainReferenceValidator _References;
        private readonly SemaphoreSlim _HireLock = new SemaphoreSlim(1, 1);
        private int _MaxWriteAttempts = 20;
        private const int _TemplatePageSize = 200;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tree">Organization tree, which holds the depth limit.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeService(DatabaseDriver database, OrganizationTreeService tree)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Tree = tree ?? throw new ArgumentNullException(nameof(tree));
            Health = new OrganizationHealth(database);
            _References = new CaptainReferenceValidator(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a revision may hold the text of a template. Template names resolve across tenants and owners, and
        /// whoever sees an employee reads its revisions, so a template private to another tenant or person is left out.
        /// </summary>
        /// <param name="employeeTenantId">Tenant of the employee.</param>
        /// <param name="employeeUserId">Person the employee belongs to, or null.</param>
        /// <param name="templateTenantId">Tenant of the template, or null for a template Armada ships.</param>
        /// <param name="templateUserId">Person the template belongs to, or null.</param>
        /// <param name="templateScope">Scope of the template.</param>
        /// <returns>True when the text may be copied into a revision.</returns>
        internal static bool MayHold(string? employeeTenantId, string? employeeUserId, string? templateTenantId, string? templateUserId, ScopeEnum templateScope)
        {
            if (String.IsNullOrEmpty(templateTenantId)) return true;
            if (!String.Equals(employeeTenantId, templateTenantId, StringComparison.Ordinal)) return false;
            return templateScope == ScopeEnum.TenantWide || String.Equals(employeeUserId, templateUserId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Read an employee the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<Employee?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrEmpty(id)) return null;
            Employee? employee = await _Database.Employees.ReadAsync(id, token).ConfigureAwait(false);
            return employee != null && CanView(caller, employee) ? employee : null;
        }

        /// <summary>
        /// Read an employee of the caller's tenant by name.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="name">Employee name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<Employee?> ReadByNameAsync(AuthContext caller, string name, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrEmpty(name)) return null;
            Employee? employee = await EmployeeNameLookup.ReadAsync(_Database, TenantOf(caller), name, token).ConfigureAwait(false);
            return employee != null && CanView(caller, employee) ? employee : null;
        }

        /// <summary>
        /// One page of the employees the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="criteria">Which employees, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public Task<EnumerationResult<Employee>> EnumerateAsync(AuthContext caller, EnumerationQuery query, EmployeeCriteria? criteria = null, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return _Database.Employees.EnumeratePageAsync(query, ScopedEnumerationFilter.ForEmployees(caller), criteria, token);
        }

        /// <summary>
        /// One page of an employee's revisions, newest first unless the query asks for the other order.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, or null when the caller sees no such employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public async Task<EnumerationResult<EmployeeRevision>?> EnumerateRevisionsAsync(AuthContext caller, string employeeId, EnumerationQuery query, CancellationToken token = default)
        {
            Employee? employee = await ReadAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee == null) return null;
            return await _Database.EmployeeRevisions.EnumerateAsync(employee.TenantId!, employee.Id, query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read the track record of an employee the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The track record, or null when the employee was not found.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public async Task<EmployeeTrackRecordReport?> ReadTrackRecordAsync(AuthContext caller, string employeeId, CancellationToken token = default)
        {
            Employee? employee = await ReadAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee == null) return null;
            return await new ReviewerDetectionService(_Database).ReadAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one revision of an employee the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="number">Revision number.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revision, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<EmployeeRevision?> ReadRevisionAsync(AuthContext caller, string employeeId, int number, CancellationToken token = default)
        {
            Employee? employee = await ReadAsync(caller, employeeId, token).ConfigureAwait(false);
            if (employee == null) return null;
            return await _Database.EmployeeRevisions.ReadByNumberAsync(employee.TenantId!, employee.Id, number, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create an employee in the caller's tenant, with revision 1. The server sets the owner, the creator, the status,
        /// the runtime kind, the exposure, and the built-in and office flags, whatever the caller sent for them. A caller
        /// who is no admin creates a user-specific employee. With no duty named, the employee gets General.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">Employee. OwnerUserId applies to a root and defaults to the caller.</param>
        /// <param name="note">What the caller says about the change, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or employee is null.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when a list is too long.</exception>
        /// <exception cref="TenantLimitExceededException">Thrown when the tenant has as many employees, or executives, as it may.</exception>
        public Task<EmployeeWriteResult> CreateAsync(AuthContext caller, Employee employee, EmployeeChangeNote? note = null, CancellationToken token = default)
        {
            return CreateAsync(caller, employee, note, null, token);
        }

        // With authority, even an empty list, the employee gets an office. ExecutiveCreationService checks who may do that.
        internal async Task<EmployeeWriteResult> CreateAsync(AuthContext caller, Employee employee, EmployeeChangeNote? note, List<AuthorityItem>? office, CancellationToken token,
            EmployeeRuntimeKindEnum runtimeKind = EmployeeRuntimeKindEnum.Local)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            EmployeeWriteResult? refused = RefuseMission(caller) ?? RefuseShared(caller, employee.Shared);
            if (refused != null) return refused;

            employee.TenantId = TenantOf(caller);
            employee.UserId = caller.UserId;
            employee.Scope = ScopedVisibility.ResolveCreateScope(caller, employee.Scope);
            employee.CreatedByUserId = caller.UserId;
            employee.CreatedByEmployeeId = null;
            employee.IsBuiltIn = false;
            employee.HasOffice = office != null;
            employee.Exposure = EmployeeExposureEnum.None;
            employee.RuntimeKind = runtimeKind;
            refused = await PlaceAsync(caller, employee, employee.ParentEmployeeId, employee.OwnerUserId, token).ConfigureAwait(false)
                ?? await CheckDefaultCaptainAsync(caller, employee, token).ConfigureAwait(false);
            if (refused != null) return refused;
            return await StoreNewAsync(employee, text => NewRevision(caller, employee, note, text), office, token).ConfigureAwait(false);
        }

        // A hire by an employee (AG-3.1). HiringService has checked the authority, the guards and the manager; the hirer is recorded
        // on the employee and on revision 1, the authority is stored with it, and a hire never has an office or is shared.
        internal async Task<EmployeeWriteResult> CreateHireAsync(AuthContext caller, Employee employee, Hiring.HireRevisionNote hire, List<AuthorityItem> authority, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(hire);
            ArgumentNullException.ThrowIfNull(authority);
            employee.TenantId = TenantOf(caller);
            employee.UserId = caller.UserId;
            employee.Scope = ScopedVisibility.ResolveCreateScope(caller, employee.Scope);
            employee.Shared = false;
            employee.CreatedByUserId = caller.UserId;
            employee.CreatedByEmployeeId = hire.HirerEmployeeId;
            employee.IsBuiltIn = false;
            employee.HasOffice = false;
            employee.Exposure = EmployeeExposureEnum.None;
            employee.RuntimeKind = EmployeeRuntimeKindEnum.Local;
            EmployeeWriteResult? refused = await PlaceAsync(caller, employee, employee.ParentEmployeeId, null, token).ConfigureAwait(false)
                ?? await CheckDefaultCaptainAsync(caller, employee, token).ConfigureAwait(false);
            if (refused != null) return refused;
            CollectionLimits.RequireConfigItems(hire.Evidence, "Evidence");
            return await StoreNewAsync(employee, text =>
            {
                if (employee.Duties.Count == 0) employee.Duties.Add(DutyEnum.General);
                return new EmployeeRevision(employee, hire.Origin, text)
                {
                    AuthorEmployeeId = hire.HirerEmployeeId,
                    DirectedByUserId = hire.DirectedByUserId,
                    Reason = String.IsNullOrWhiteSpace(hire.Reason) ? null : hire.Reason.Trim(),
                    Evidence = hire.Evidence
                };
            }, authority, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a built-in employee on the server's own behalf, with revision 1 of origin Upgrade. The checks on the
        /// definition and on the tree are the same as for a caller. Never call it for a request.
        /// </summary>
        /// <param name="employee">Employee. TenantId is required, and every other field is stored as given.</param>
        /// <param name="reason">Why it is created.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee or its tenant id is null.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when a list is too long.</exception>
        public Task<EmployeeWriteResult> CreateBuiltInAsync(Employee employee, string? reason = null, CancellationToken token = default)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            if (String.IsNullOrEmpty(employee.TenantId)) throw new ArgumentNullException(nameof(employee), "The employee has no tenant id.");
            employee.IsBuiltIn = true;
            if (employee.Duties.Count == 0) employee.Duties.Add(DutyEnum.General);
            return StoreNewAsync(employee, text => new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade, text) { Reason = reason }, null, token);
        }

        /// <summary>
        /// Change an employee. When the definition changed, the new one becomes the active revision. Two callers that change
        /// different fields at once both keep their change.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="update">Change.</param>
        /// <param name="note">What the caller says about the change, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or update is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the change names another owner or manager for an executive and the caller is not a signed-in person.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when a list is too long.</exception>
        public Task<EmployeeWriteResult> UpdateAsync(AuthContext caller, string id, EmployeeUpdateRequest update, EmployeeChangeNote? note = null, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (update == null) throw new ArgumentNullException(nameof(update));
            CollectionBounds.Validate(update);
            return WriteAsync(caller, id, async employee =>
            {
                string? owner = employee.OwnerUserId;
                string? manager = employee.ParentEmployeeId;
                string before = EmployeeDefinition.From(employee, await TemplateTextAsync(employee, token).ConfigureAwait(false)).ComputeHash();
                EmployeeWriteResult? refused = await ApplyAsync(caller, employee, update, token).ConfigureAwait(false);
                if (refused != null) return refused;

                // Moving an executive changes whom it answers to, so a person does it however the change is written.
                bool moved = !String.Equals(owner, employee.OwnerUserId, StringComparison.Ordinal) || !String.Equals(manager, employee.ParentEmployeeId, StringComparison.Ordinal);
                if (employee.HasOffice && moved) PersonProof.Require(caller, "change whom an executive answers to");
                EmployeeRevision revision = NewRevision(caller, employee, note, await TemplateTextAsync(employee, token).ConfigureAwait(false));

                // A retune by an employee states its evidence and passes the locks and the guards, so it has one way in.
                if (!String.IsNullOrEmpty(caller.EmployeeId) && !String.Equals(before, revision.ContentHash, StringComparison.Ordinal))
                    return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "An employee changes the definition of another with retune_employee, which checks the evidence, the locks and the guards.");
                return EmployeeWriteResult.Success(employee, revision);
            }, EmployeeChangeKindEnum.Updated, token);
        }

        /// <summary>
        /// Make an earlier definition the active one again, as a new revision with the same content. The revision it replaces
        /// becomes RolledBack. The name, the title, the place in the tree and the scope stay as they are.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="number">Number of the revision to restore.</param>
        /// <param name="note">What the caller says about the change, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result. Invalid when that definition is the active one already, or names a captain or login that is gone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public Task<EmployeeWriteResult> RollbackAsync(AuthContext caller, string id, int number, EmployeeChangeNote? note = null, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return WriteAsync(caller, id, async employee =>
            {
                EmployeeRevision? target = await _Database.EmployeeRevisions.ReadByNumberAsync(employee.TenantId!, employee.Id, number, token).ConfigureAwait(false);
                if (target == null) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, employee.Name + " has no revision " + number + ". List its revisions to see the numbers.");
                if (target.State == EmployeeRevisionStateEnum.Draft) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Invalid, "Revision " + number + " is a draft and was never in use.");
                EmployeeDefinition current = EmployeeDefinition.From(employee, await TemplateTextAsync(employee, token).ConfigureAwait(false));
                string before = current.ComputeHash();
                if (String.Equals(before, target.ContentHash, StringComparison.Ordinal))
                    return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Invalid, "The definition of revision " + number + " is already in use.");
                EmployeeWriteResult? mayNot = await CheckRunRollbackAsync(caller, employee, current, target, token).ConfigureAwait(false);
                if (mayNot != null) return mayNot;
                target.Definition.ApplyTo(employee);
                EmployeeWriteResult? refused = await CheckDefaultCaptainAsync(caller, employee, token).ConfigureAwait(false)
                    ?? await CheckMatchersAsync(employee, token).ConfigureAwait(false);
                if (refused != null) return refused;
                EmployeeRevision revision = NewRevision(caller, employee, note, await TemplateTextAsync(employee, token).ConfigureAwait(false));

                // The text belongs to the template, which other employees may share, so a rollback never writes it.
                if (String.Equals(before, revision.ContentHash, StringComparison.Ordinal))
                    return Invalid("Revision " + number + " differs from the definition in use only in the text of prompt template '" + employee.PromptTemplateName + "'. Edit the template to bring that text back.");
                revision.RestoredRevisionId = target.Id;
                if (!String.IsNullOrEmpty(caller.EmployeeId))
                {
                    revision.Origin = EmployeeRevisionOriginEnum.SelfInitiated;
                    revision.AuthorEmployeeId = caller.EmployeeId;
                    revision.AuthorUserId = null;
                    revision.DirectedByUserId = null;
                }

                revision.Reason ??= "Rolled back to revision " + number + ".";
                return EmployeeWriteResult.Success(employee, revision);
            }, EmployeeChangeKindEnum.RolledBack, token);
        }

        /// <summary>
        /// Retire an employee. The record, its revisions and its history stay, and its name stays taken. Its direct reports
        /// move to the successor, or to its manager when none is named.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="successorId">Employee that takes over the direct reports, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<EmployeeWriteResult> RetireAsync(AuthContext caller, string id, string? successorId = null, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            EmployeeWriteResult? refused = RefuseMission(caller);
            if (refused != null) return refused;
            string? successor = String.IsNullOrEmpty(successorId) ? null : successorId;
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                Employee? employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
                refused = RefuseEdit(caller, employee, id);
                if (refused != null) return refused;
                if (employee!.IsBuiltIn) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Invalid, "A built-in employee cannot be retired. To stop using it, name another employee in your pipelines.");
                if (successor != null && await ReadAsync(caller, successor, token).ConfigureAwait(false) == null) return ManagerNotFound(successor);
                try
                {
                    if (await _Database.Employees.RetireAsync(employee, successor, _Tree.MaxDepth, token).ConfigureAwait(false)) return Stored(EmployeeWriteResult.Success(employee, null), EmployeeChangeKindEnum.Retired);
                }
                catch (OrganizationTreeException ex)
                {
                    return TreeRefused(ex);
                }
            }

            return Conflict(id);
        }

        /// <summary>
        /// Apply a change to a copy of an employee without storing it: the employee as it would be and the revision it would
        /// get. Retuning previews and trials use it.
        /// </summary>
        internal async Task<EmployeeWriteResult> PrepareAsync(AuthContext caller, string id, EmployeeUpdateRequest update, EmployeeChangeNote? note, CancellationToken token)
        {
            EmployeeWriteResult? refused = RefuseMission(caller);
            if (refused != null) return refused;
            Employee? employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
            refused = RefuseEdit(caller, employee, id);
            if (refused != null) return refused;
            refused = await ApplyAsync(caller, employee!, update, token).ConfigureAwait(false);
            if (refused != null) return refused;
            return EmployeeWriteResult.Success(employee!, NewRevision(caller, employee!, note, await TemplateTextAsync(employee!, token).ConfigureAwait(false)));
        }

        /// <summary>
        /// Store a change as UpdateAsync does, letting the caller stamp the revision first: its origin, author and evidence,
        /// as the retune service derived them.
        /// </summary>
        internal Task<EmployeeWriteResult> UpdateStampedAsync(AuthContext caller, string id, EmployeeUpdateRequest update, EmployeeChangeNote? note, Action<EmployeeRevision> stamp, CancellationToken token)
        {
            if (stamp == null) throw new ArgumentNullException(nameof(stamp));
            CollectionBounds.Validate(update);
            return WriteAsync(caller, id, async employee =>
            {
                EmployeeWriteResult? refused = await ApplyAsync(caller, employee, update, token).ConfigureAwait(false);
                if (refused != null) return refused;
                EmployeeRevision revision = NewRevision(caller, employee, note, await TemplateTextAsync(employee, token).ConfigureAwait(false));
                stamp(revision);
                return EmployeeWriteResult.Success(employee, revision);
            }, EmployeeChangeKindEnum.Updated, token);
        }

        /// <summary>
        /// Make a stored revision that is not in use (one under trial) the active one: its definition is applied to the
        /// employee and its row becomes Active, keeping its number. A trial that ends Better or a person-directed one that
        /// ends Inconclusive promotes its revision this way.
        /// </summary>
        internal async Task<EmployeeWriteResult> ActivateStoredRevisionAsync(string tenantId, string employeeId, string revisionId, CancellationToken token)
        {
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                Employee? employee = await _Database.Employees.ReadAsync(tenantId, employeeId, token).ConfigureAwait(false);
                if (employee == null) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ".");
                if (employee.Status == EmployeeStatusEnum.Retired) return Invalid(employee.Name + " is retired.");
                EmployeeRevision? revision = await _Database.EmployeeRevisions.ReadAsync(tenantId, revisionId, token).ConfigureAwait(false);
                if (revision == null || !String.Equals(revision.EmployeeId, employeeId, StringComparison.Ordinal))
                    return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, "Revision " + revisionId + " of " + employee.Name + " was not found.");
                revision.Definition.ApplyTo(employee);
                try
                {
                    if (await _Database.Employees.UpdateAsync(employee, revision, _Tree.MaxDepth, token).ConfigureAwait(false))
                        return Stored(EmployeeWriteResult.Success(employee, revision), EmployeeChangeKindEnum.Updated);
                }
                catch (OrganizationTreeException ex)
                {
                    return TreeRefused(ex);
                }
            }

            return Conflict(employeeId);
        }

        /// <summary>
        /// Bring a retired employee back under a manager, or as a root answering to a person. Its definition, revisions and
        /// history are as it left them. Counts against the tenant's MaxEmployees like a hire.
        /// </summary>
        internal async Task<EmployeeWriteResult> RestoreAsync(AuthContext caller, string id, string? managerId, string? ownerUserId, CancellationToken token)
        {
            EmployeeWriteResult? refused = RefuseMission(caller);
            if (refused != null) return refused;
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                Employee? employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
                if (employee == null) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + id + ". List the employees with includeRetired to see retired ones.");
                if (!ScopedVisibility.CanEdit(caller, employee.Scope, employee.TenantId, employee.UserId))
                    return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "You may only restore your own employees; a tenant-wide employee requires a tenant admin.");
                if (employee.Status != EmployeeStatusEnum.Retired) return Invalid(employee.Name + " is not retired.");
                string? manager = String.IsNullOrEmpty(managerId) ? employee.ParentEmployeeId : managerId;
                if (manager != null)
                {
                    Employee? above = await ReadAsync(caller, manager, token).ConfigureAwait(false);
                    if (above == null || !String.Equals(above.TenantId, employee.TenantId, StringComparison.Ordinal)) return ManagerNotFound(manager);
                    if (above.Status == EmployeeStatusEnum.Retired)
                    {
                        if (!String.IsNullOrEmpty(managerId)) return TreeRefused(new OrganizationTreeException(OrganizationTreeRefusalEnum.ManagerRetired, above.Name + " is retired. Name an active manager."));
                        manager = null;
                    }
                }

                refused = await PlaceAsync(caller, employee, manager, manager == null ? ownerUserId : null, token).ConfigureAwait(false);
                if (refused != null) return refused;
                employee.Status = EmployeeStatusEnum.Active;
                await _HireLock.WaitAsync(token).ConfigureAwait(false);
                try
                {
                    await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, employee.TenantId, TenantLimitKindEnum.Employees, token).ConfigureAwait(false);
                    if (employee.HasOffice) await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, employee.TenantId, TenantLimitKindEnum.Executives, token).ConfigureAwait(false);
                    if (await _Database.Employees.UpdateAsync(employee, null, _Tree.MaxDepth, token).ConfigureAwait(false))
                        return Stored(EmployeeWriteResult.Success(employee, null), EmployeeChangeKindEnum.Restored);
                }
                catch (OrganizationTreeException ex)
                {
                    return TreeRefused(ex);
                }
                finally
                {
                    _HireLock.Release();
                }
            }

            return Conflict(id);
        }

        /// <summary>
        /// Put an employee that has no manager under one, as the seeding of the built-in organization does. A tenant-wide
        /// employee becomes shared. Does nothing when the employee is gone or has a manager by now. Writes no revision,
        /// because its place is not part of its definition.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="managerId">Id of the manager, in the same tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result. Refused when the tree does not allow the place.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is missing.</exception>
        public async Task<EmployeeWriteResult> AdoptAsync(string employeeId, string managerId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (String.IsNullOrEmpty(managerId)) throw new ArgumentNullException(nameof(managerId));
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                Employee? employee = await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
                if (employee == null) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ". List the employees to see their names and ids.");
                if (employee.ParentEmployeeId != null) return EmployeeWriteResult.Success(employee, null);
                employee.ParentEmployeeId = managerId;
                employee.OwnerUserId = null;
                employee.Shared = employee.Scope == ScopeEnum.TenantWide;
                try
                {
                    if (await _Database.Employees.UpdateAsync(employee, null, _Tree.MaxDepth, token).ConfigureAwait(false)) return EmployeeWriteResult.Success(employee, null);
                }
                catch (OrganizationTreeException ex)
                {
                    return TreeRefused(ex);
                }
            }

            return Conflict(employeeId);
        }

        /// <summary>
        /// Give a built-in employee its place in the company structure: the name and title of its role, the role's description
        /// and, for the executive, its duties, and a manager when it has none. A title, a description or duties that a person
        /// set stay. A change of its definition writes a revision with the reason. The caller decides whether it may: the
        /// seeding of a tenant that comes from 1.x, or <see cref="Organization.CompanyReorganizationService"/> for a person.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="role">Role whose name and texts it takes, or null to keep its own.</param>
        /// <param name="managerId">Manager to place it under when it has none, or null.</param>
        /// <param name="author">The person who decided it, or null for Armada itself.</param>
        /// <param name="reason">Why, recorded on the revision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result. NotFound when the employee is gone or not built in; refused when the tree does not allow the place.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the employee id is missing.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when another employee of the tenant has the new name.</exception>
        public async Task<EmployeeWriteResult> ReshapeBuiltInAsync(string employeeId, CompanyRole? role, string? managerId, AuthContext? author, string reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                Employee? employee = await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
                if (employee == null || !employee.IsBuiltIn) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ". List the employees to see their names and ids.");
                string? template = await TemplateTextAsync(employee, token).ConfigureAwait(false);
                string before = EmployeeDefinition.From(employee, template).ComputeHash();
                if (role != null)
                {
                    if (!String.Equals(employee.Name, role.Name, StringComparison.Ordinal))
                    {
                        employee.Name = role.Name;
                        await DuplicateEntityGuard.EnsureEmployeeNameAvailableAsync(_Database, employee, token).ConfigureAwait(false);
                    }

                    if (String.IsNullOrWhiteSpace(employee.Title)) employee.Title = role.Title;
                    if (String.IsNullOrWhiteSpace(employee.Description) || role.WasDescribedAs(employee.Description)) employee.Description = role.Description;
                    if (role.IsExecutive && employee.Duties.All(d => d == DutyEnum.General)) employee.Duties = role.Duties.ToList();
                }

                if (managerId != null && employee.ParentEmployeeId == null)
                {
                    employee.ParentEmployeeId = managerId;
                    employee.OwnerUserId = null;
                    employee.Shared = employee.Scope == ScopeEnum.TenantWide;
                }

                EmployeeRevision? revision = new EmployeeRevision(employee, author == null ? EmployeeRevisionOriginEnum.Upgrade : EmployeeRevisionOriginEnum.Person, template)
                {
                    AuthorUserId = author?.UserId,
                    Reason = reason
                };
                if (String.Equals(revision.ContentHash, before, StringComparison.Ordinal)) revision = null;
                try
                {
                    if (await _Database.Employees.UpdateAsync(employee, revision, _Tree.MaxDepth, token).ConfigureAwait(false))
                        return Stored(EmployeeWriteResult.Success(employee, revision), EmployeeChangeKindEnum.Updated);
                }
                catch (OrganizationTreeException ex)
                {
                    return TreeRefused(ex);
                }
            }

            return Conflict(employeeId);
        }

        /// <summary>
        /// Give the built-in employee that holds a role a duty the role has now, after the duties it has, and the role's
        /// description when it still has an earlier one of Armada's. Writes a revision, which is how
        /// <see cref="EmployeeSeedService"/> knows later that the employee had the duty and a person took it away.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="role">Role it holds.</param>
        /// <param name="duty">Duty to add.</param>
        /// <param name="reason">Why, recorded on the revision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result. NotFound when the employee is gone or not built in; Ok with no revision when it has the duty already.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the employee id or the role is missing.</exception>
        public async Task<EmployeeWriteResult> AddBuiltInDutyAsync(string employeeId, CompanyRole role, DutyEnum duty, string reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            ArgumentNullException.ThrowIfNull(role);
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                Employee? employee = await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
                if (employee == null || !employee.IsBuiltIn) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + employeeId + ". List the employees to see their names and ids.");
                if (employee.Duties.Contains(duty)) return EmployeeWriteResult.Success(employee, null);
                employee.Duties = new List<DutyEnum>(employee.Duties) { duty };
                if (role.WasDescribedAs(employee.Description)) employee.Description = role.Description;
                EmployeeRevision revision = new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade, await TemplateTextAsync(employee, token).ConfigureAwait(false)) { Reason = reason };
                if (await _Database.Employees.UpdateAsync(employee, revision, _Tree.MaxDepth, token).ConfigureAwait(false))
                    return Stored(EmployeeWriteResult.Success(employee, revision), EmployeeChangeKindEnum.Updated);
            }

            return Conflict(employeeId);
        }

        /// <summary>
        /// Write a revision for each employee that names a prompt template and whose current revision holds another text of
        /// it. Call it after every write to a template. One edit writes at most one revision per employee, and none when the
        /// text did not change. Retired employees are left out. An interrupted run is finished by the next call or by
        /// <see cref="RecordAllTemplateTextsAsync"/>.
        /// </summary>
        /// <param name="caller">Who edited the template, or null for Armada itself.</param>
        /// <param name="templateName">Template name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Revisions written.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the name is missing.</exception>
        public async Task<int> RecordTemplateTextAsync(AuthContext? caller, string templateName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(templateName)) throw new ArgumentNullException(nameof(templateName));
            PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(templateName, token).ConfigureAwait(false);
            if (template == null) return 0;
            string hash = EmployeeDefinition.HashText(template.Content);
            int written = 0;
            string after = "";
            while (true)
            {
                List<string> ids = await _Database.Employees.EnumerateTemplateDriftAsync(templateName, hash, after, _TemplatePageSize, token).ConfigureAwait(false);
                foreach (string id in ids)
                    if (await RecordTemplateTextOfAsync(caller, id, templateName, token).ConfigureAwait(false)) written++;
                if (ids.Count < _TemplatePageSize) return written;
                after = ids[ids.Count - 1];
            }
        }

        /// <summary>
        /// Run <see cref="RecordTemplateTextAsync"/> for every template an employee names. The Admiral calls it at startup,
        /// after the built-in templates were brought up to date.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Revisions written.</returns>
        public async Task<int> RecordAllTemplateTextsAsync(CancellationToken token = default)
        {
            int written = 0;
            foreach (string name in await _Database.Employees.EnumerateTemplateNamesAsync(token).ConfigureAwait(false))
                written += await RecordTemplateTextAsync(null, name, token).ConfigureAwait(false);
            return written;
        }

        #endregion

        #region Private-Methods

        private async Task<bool> RecordTemplateTextOfAsync(AuthContext? caller, string id, string templateName, CancellationToken token)
        {
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                // The employee is read before the text: when another edit of the template gets in between, its own run
                // changes the employee and this write starts over.
                Employee? employee = await _Database.Employees.ReadAsync(id, token).ConfigureAwait(false);
                if (employee == null || employee.Status == EmployeeStatusEnum.Retired || !String.Equals(employee.PromptTemplateName, templateName, StringComparison.Ordinal)) return false;
                string? text = await TemplateTextAsync(employee, token).ConfigureAwait(false);
                EmployeeRevision? current = employee.CurrentRevisionId == null ? null
                    : await _Database.EmployeeRevisions.ReadAsync(employee.TenantId!, employee.CurrentRevisionId, token).ConfigureAwait(false);
                if (current != null && String.Equals(current.Definition.PromptTemplateContent, text, StringComparison.Ordinal)) return false;
                string reason = "The text of prompt template '" + templateName + "' changed.";
                EmployeeRevision revision = caller == null
                    ? new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade, text) { Reason = reason }
                    : NewRevision(caller, employee, new EmployeeChangeNote { Reason = reason }, text);
                if (await _Database.Employees.UpdateAsync(employee, revision, null, token).ConfigureAwait(false)) return true;
            }

            return false;
        }

        // The text a revision of the employee holds.
        private async Task<string?> TemplateTextAsync(Employee employee, CancellationToken token)
        {
            if (String.IsNullOrEmpty(employee.PromptTemplateName)) return null;
            PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(employee.PromptTemplateName, token).ConfigureAwait(false);
            return template != null && MayHold(employee.TenantId, employee.UserId, template.TenantId, template.UserId, template.Scope) ? template.Content : null;
        }

        // Reads the employee, lets prepare change it, and stores it. Starts over when another writer was first.
        private async Task<EmployeeWriteResult> WriteAsync(AuthContext caller, string id, Func<Employee, Task<EmployeeWriteResult>> prepare, EmployeeChangeKindEnum kind, CancellationToken token)
        {
            EmployeeWriteResult? refused = RefuseMission(caller);
            if (refused != null) return refused;
            for (int attempt = 0; attempt < MaxWriteAttempts; attempt++)
            {
                Employee? employee = await ReadAsync(caller, id, token).ConfigureAwait(false);
                refused = RefuseEdit(caller, employee, id);
                if (refused != null) return refused;
                string before = EmployeeDefinition.From(employee!, await TemplateTextAsync(employee!, token).ConfigureAwait(false)).ComputeHash();
                string? managerBefore = employee!.ParentEmployeeId;
                EmployeeWriteResult prepared = await prepare(employee!).ConfigureAwait(false);
                if (prepared.Status != EmployeeWriteStatusEnum.Ok) return prepared;
                if (String.Equals(prepared.Revision!.ContentHash, before, StringComparison.Ordinal)) prepared.Revision = null;
                // A new manager is a move, which the employee.changed event reports as such.
                EmployeeChangeKindEnum stored = kind == EmployeeChangeKindEnum.Updated && !String.Equals(managerBefore, employee.ParentEmployeeId, StringComparison.Ordinal)
                    ? EmployeeChangeKindEnum.Moved : kind;
                try
                {
                    if (await _Database.Employees.UpdateAsync(employee!, prepared.Revision, _Tree.MaxDepth, token).ConfigureAwait(false)) return Stored(prepared, stored);
                }
                catch (OrganizationTreeException ex)
                {
                    return TreeRefused(ex);
                }
            }

            return Conflict(id);
        }

        private async Task<EmployeeWriteResult> StoreNewAsync(Employee employee, Func<string?, EmployeeRevision> newRevision, List<AuthorityItem>? authority, CancellationToken token)
        {
            employee.Status = EmployeeStatusEnum.Active;
            employee.ChangeNumber = 0;
            EmployeeWriteResult? refused = CheckDefinition(employee) ?? await CheckTemplateAsync(employee, token).ConfigureAwait(false) ?? await CheckMatchersAsync(employee, token).ConfigureAwait(false);
            if (refused != null) return refused;
            await DuplicateEntityGuard.EnsureEmployeeNameAvailableAsync(_Database, employee, token).ConfigureAwait(false);
            EmployeeRevision revision = newRevision(await TemplateTextAsync(employee, token).ConfigureAwait(false));
            // Counting and creating are one step, so that two hires at once cannot both take the last place.
            await _HireLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (!employee.IsBuiltIn)
                {
                    await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, employee.TenantId, TenantLimitKindEnum.Employees, token).ConfigureAwait(false);
                    if (employee.HasOffice) await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, employee.TenantId, TenantLimitKindEnum.Executives, token).ConfigureAwait(false);
                }

                await _Database.Employees.CreateAsync(employee, revision, authority ?? new List<AuthorityItem>(), _Tree.MaxDepth, token).ConfigureAwait(false);
            }
            catch (OrganizationTreeException ex)
            {
                return TreeRefused(ex);
            }
            finally
            {
                _HireLock.Release();
            }

            return Stored(EmployeeWriteResult.Success(employee, revision), EmployeeChangeKindEnum.Created);
        }

        private EmployeeWriteResult Stored(EmployeeWriteResult result, EmployeeChangeKindEnum kind)
        {
            OnEmployeeChanged?.Invoke(new EmployeeChange(result.Employee!, kind));
            return result;
        }

        private async Task<EmployeeWriteResult?> ApplyAsync(AuthContext caller, Employee employee, EmployeeUpdateRequest update, CancellationToken token)
        {
            bool admin = caller.IsAdmin || caller.IsTenantAdmin;
            if (update.Name != null && !String.Equals(update.Name, employee.Name, StringComparison.Ordinal))
            {
                if (String.IsNullOrWhiteSpace(update.Name)) return Invalid("Name cannot be empty");
                if (employee.IsBuiltIn) return Invalid("A built-in employee cannot be renamed.");
                employee.Name = update.Name;
                await DuplicateEntityGuard.EnsureEmployeeNameAvailableAsync(_Database, employee, token).ConfigureAwait(false);
            }

            if (update.PromptTemplateName != null && String.IsNullOrWhiteSpace(update.PromptTemplateName)) return Invalid("PromptTemplateName cannot be empty");
            if (update.Duties != null && update.Duties.Count == 0) return Invalid("Duties needs at least one duty");
            if (update.Title != null) employee.Title = update.Title.Length == 0 ? null : update.Title;
            if (update.Description != null) employee.Description = update.Description.Length == 0 ? null : update.Description;
            if (update.PromptTemplateName != null && !String.Equals(update.PromptTemplateName, employee.PromptTemplateName, StringComparison.Ordinal))
            {
                employee.PromptTemplateName = update.PromptTemplateName;
                EmployeeWriteResult? templateRefused = await CheckTemplateAsync(employee, token).ConfigureAwait(false);
                if (templateRefused != null) return templateRefused;
            }

            if (update.Duties != null) employee.Duties = update.Duties.Distinct().ToList();
            if (admin && update.Scope.HasValue) employee.Scope = update.Scope.Value;
            if (update.Shared.HasValue)
            {
                EmployeeWriteResult? sharedRefused = RefuseShared(caller, update.Shared.Value && !employee.Shared);
                if (sharedRefused != null) return sharedRefused;
                employee.Shared = update.Shared.Value;
            }

            if (update.CaptainPriorities != null) employee.CaptainPriorities = update.CaptainPriorities;
            if (update.Ladder != null) employee.Ladder = update.Ladder;
            if (update.SelectionStrategy.HasValue || update.SelectionStrategyPresent) employee.SelectionStrategy = update.SelectionStrategy;
            if (update.PriorityAvailability.HasValue) employee.PriorityAvailability = update.PriorityAvailability.Value;
            if (update.PriorityExhaustion.HasValue) employee.PriorityExhaustion = update.PriorityExhaustion.Value;
            if (update.OverrunAction.HasValue || update.OverrunActionPresent) employee.OverrunAction = update.OverrunAction;
            if (update.TurnSettings != null || update.TurnSettingsPresent) employee.TurnSettings = ExecutiveTurnSettings.CopyOf(update.TurnSettings);
            if (update.InputSchema != null) employee.InputSchema = String.IsNullOrWhiteSpace(update.InputSchema) ? null : update.InputSchema;
            if (update.ResultSchema != null) employee.ResultSchema = String.IsNullOrWhiteSpace(update.ResultSchema) ? null : update.ResultSchema;
            if (update.OutputChecks != null) employee.OutputChecks = new List<StageOutputCheck>(update.OutputChecks);
            try
            {
                if (update.FirstResponseTimeoutMs.HasValue || update.FirstResponseTimeoutMsPresent) employee.FirstResponseTimeoutMs = update.FirstResponseTimeoutMs;
                if (update.StageBudgetMinutes.HasValue || update.StageBudgetMinutesPresent) employee.StageBudgetMinutes = update.StageBudgetMinutes;
            }
            catch (ArgumentOutOfRangeException)
            {
                return Invalid("FirstResponseTimeoutMs must be between 1000 and 1800000 and StageBudgetMinutes between 1 and 1440");
            }

            EmployeeWriteResult? refused = CheckDefinition(employee);
            if (refused != null) return refused;

            // Only what this change sets is looked up: a captain deleted since must not block a new title.
            if (update.DefaultCaptainId != null || update.DefaultCaptainIdPresent)
            {
                employee.DefaultCaptainId = String.IsNullOrEmpty(update.DefaultCaptainId) ? null : update.DefaultCaptainId;
                refused = await CheckDefaultCaptainAsync(caller, employee, token).ConfigureAwait(false);
                if (refused != null) return refused;
            }

            if (update.CaptainPriorities != null || update.Ladder != null)
            {
                refused = await CheckMatchersAsync(employee, token).ConfigureAwait(false);
                if (refused != null) return refused;
            }

            bool moves = update.ParentEmployeeId != null || update.ParentEmployeeIdPresent;
            if (!moves && update.OwnerUserId == null) return null;
            string? managerId = moves ? update.ParentEmployeeId : employee.ParentEmployeeId;
            return await PlaceAsync(caller, employee, managerId, update.OwnerUserId, token).ConfigureAwait(false);
        }

        // Sets the manager and, for a root, the person it answers to. The database checks the tree itself as it writes.
        private async Task<EmployeeWriteResult?> PlaceAsync(AuthContext caller, Employee employee, string? managerId, string? ownerUserId, CancellationToken token)
        {
            string? owner = String.IsNullOrEmpty(ownerUserId) ? null : ownerUserId;
            if (!String.IsNullOrEmpty(managerId))
            {
                if (owner != null) return Invalid("OwnerUserId applies only to an employee with no manager");
                Employee? manager = await ReadAsync(caller, managerId, token).ConfigureAwait(false);
                if (manager == null || !String.Equals(manager.TenantId, employee.TenantId, StringComparison.Ordinal)) return ManagerNotFound(managerId);

                // A remote employee is an agent outside Armada: it manages no one (AG-4.13).
                if (manager.RuntimeKind == EmployeeRuntimeKindEnum.Remote) return Invalid(manager.Name + " is a remote employee, and a remote employee manages no one.");
                employee.ParentEmployeeId = managerId;
                employee.OwnerUserId = null;
                return null;
            }

            employee.ParentEmployeeId = null;
            if (owner == null)
            {
                bool sameTenant = String.Equals(caller.TenantId, employee.TenantId, StringComparison.Ordinal);
                if (!employee.IsBuiltIn) employee.OwnerUserId ??= sameTenant ? caller.UserId : employee.UserId;
                return null;
            }

            if (!caller.IsAdmin && !caller.IsTenantAdmin && !String.Equals(owner, caller.UserId, StringComparison.Ordinal))
                return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "Only an admin may name another person as the owner.");
            if (await _Database.Users.ReadAsync(employee.TenantId!, owner, token).ConfigureAwait(false) == null) return Invalid("OwnerUserId: user '" + owner + "' was not found in this tenant.");
            employee.OwnerUserId = owner;
            return null;
        }

        private static EmployeeWriteResult? CheckDefinition(Employee employee)
        {
            CollectionBounds.Validate(employee);
            if (String.IsNullOrWhiteSpace(employee.Name)) return Invalid("Name is required");
            if (String.IsNullOrWhiteSpace(employee.PromptTemplateName)) return Invalid("PromptTemplateName is required");
            if (employee.Duties.Any(d => !Enum.IsDefined(d))) return Invalid("Duties holds an unknown duty");
            if (!Enum.IsDefined(employee.Scope)) return Invalid("Scope is invalid");
            if (employee.OverrunAction.HasValue && !Enum.IsDefined(employee.OverrunAction.Value)) return Invalid("OverrunAction is invalid");
            if (employee.Shared && employee.Scope != ScopeEnum.TenantWide) return Invalid("A shared employee must be tenant-wide");
            string? turnError = employee.TurnSettings?.Validate();
            if (turnError != null) return Invalid(turnError);
            string? contractError = EmployeeResultContract.Validate(employee);
            if (contractError != null) return Invalid(contractError);
            string? routingError = EmployeeCaptainPrioritySelector.Validate(employee);
            return routingError == null ? null : Invalid(routingError);
        }

        // The templates of the duties always exist: they are seeded, and a missing row falls back to the text Armada ships.
        private async Task<EmployeeWriteResult?> CheckTemplateAsync(Employee employee, CancellationToken token)
        {
            if (employee.IsBuiltIn) return null;
            string name = employee.PromptTemplateName;
            if (DutyCatalog.Rows.Any(d => String.Equals(d.PromptTemplateName, name, StringComparison.Ordinal))) return null;
            PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (template != null && MayHold(employee.TenantId, employee.UserId, template.TenantId, template.UserId, template.Scope)) return null;
            return Invalid("Prompt template '" + name + "' was not found. List the prompt templates to see their names, or leave it out to use the template of the first duty.");
        }

        private async Task<EmployeeWriteResult?> CheckMatchersAsync(Employee employee, CancellationToken token)
        {
            string? error = await _References.CheckMatchersAsync(employee.TenantId, employee.CaptainPriorities, "CaptainPriorities", token).ConfigureAwait(false)
                ?? await _References.CheckMatchersAsync(employee.TenantId, employee.Ladder, "Ladder", token).ConfigureAwait(false);
            return error == null ? null : Invalid(error);
        }

        private async Task<EmployeeWriteResult?> CheckDefaultCaptainAsync(AuthContext caller, Employee employee, CancellationToken token)
        {
            if (String.IsNullOrEmpty(employee.DefaultCaptainId)) return null;
            Captain? captain = caller.IsAdmin || caller.IsTenantAdmin
                ? await _Database.Captains.ReadAsync(employee.TenantId!, employee.DefaultCaptainId, token).ConfigureAwait(false)
                : await _Database.Captains.ReadAsync(employee.TenantId!, caller.UserId!, employee.DefaultCaptainId, token).ConfigureAwait(false);
            return captain != null ? null : Invalid("Default captain '" + employee.DefaultCaptainId + "' not found");
        }

        private static EmployeeRevision NewRevision(AuthContext caller, Employee employee, EmployeeChangeNote? note, string? templateText)
        {
            CollectionLimits.RequireConfigItems(note?.Evidence, "Evidence");
            if (employee.Duties.Count == 0) employee.Duties.Add(DutyEnum.General);

            // In a conversation the agent writes and the person directs. Everywhere else a person wrote it, unless a manifest did.
            bool directed = !String.IsNullOrEmpty(caller.ConversationId);
            EmployeeRevisionOriginEnum origin = note?.FromManifest == true ? EmployeeRevisionOriginEnum.Manifest
                : directed ? EmployeeRevisionOriginEnum.PersonDirected : EmployeeRevisionOriginEnum.Person;
            return new EmployeeRevision(employee, origin, templateText)
            {
                AuthorEmployeeId = note?.FromManifest == true ? caller.EmployeeId : null,
                AuthorUserId = directed ? null : caller.UserId,
                DirectedByUserId = directed ? caller.UserId : null,
                Reason = String.IsNullOrWhiteSpace(note?.Reason) ? null : note!.Reason,
                Evidence = note?.Evidence ?? new List<string>()
            };
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        // A manager takes a retune back, once. A field a person locked stays, and going back and forth needs a person.
        private async Task<EmployeeWriteResult?> CheckRunRollbackAsync(AuthContext caller, Employee employee, EmployeeDefinition current, EmployeeRevision target, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.EmployeeId)) return null;
            List<EmployeeLock> locks = await _Database.EmployeeLocks.EnumerateAsync(employee.TenantId!, employee.Id, token).ConfigureAwait(false);
            List<string> changed = DefinitionDiff.Compare(current, target.Definition).Select(c => c.Field).ToList();
            if (locks.Any(l => l.Field == EmployeeLock.WholeDefinition || changed.Contains(l.Field)))
                return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "A person locked what this rollback changes on " + employee.Name + ". Ask the person to unlock it or to roll it back.");
            if (target.State != EmployeeRevisionStateEnum.Superseded)
                return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "Revision " + target.Number + " was tried or rolled back. Bringing it back needs a person, or another retune with a trial.");
            EmployeeRevision? inUse = employee.CurrentRevisionId == null ? null : await _Database.EmployeeRevisions.ReadAsync(employee.TenantId!, employee.CurrentRevisionId, token).ConfigureAwait(false);
            if (inUse?.RestoredRevisionId != null && inUse.Origin == EmployeeRevisionOriginEnum.SelfInitiated)
                return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, employee.Name + " was rolled back by an employee already. Going back and forth needs a person: ask one to make the change.");
            return null;
        }

        private static bool CanView(AuthContext caller, Employee employee)
        {
            return ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId);
        }

        private static EmployeeWriteResult? RefuseEdit(AuthContext caller, Employee? employee, string id)
        {
            if (employee == null) return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.NotFound, "Employee not found: " + id + ". List the employees to see their names and ids.");
            if (!ScopedVisibility.CanEdit(caller, employee.Scope, employee.TenantId, employee.UserId))
                return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "You may only change your own employees; a tenant-wide employee requires a tenant admin.");
            return employee.Status == EmployeeStatusEnum.Retired ? Invalid(employee.Name + " is retired.") : null;
        }

        private static EmployeeWriteResult? RefuseMission(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.MissionId) ? null : EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "A mission cannot change employees.");
        }

        private static EmployeeWriteResult? RefuseShared(AuthContext caller, bool shares)
        {
            return !shares || caller.IsAdmin || caller.IsTenantAdmin ? null : EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Forbidden, "Only an admin may share an employee.");
        }

        private static EmployeeWriteResult Invalid(string message)
        {
            return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Invalid, message);
        }

        private static EmployeeWriteResult Conflict(string id)
        {
            return EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.Conflict, "Employee " + id + " kept changing while it was written. Read it again and retry.");
        }

        private static EmployeeWriteResult ManagerNotFound(string id)
        {
            return TreeRefused(new OrganizationTreeException(OrganizationTreeRefusalEnum.ManagerNotFound, "Employee " + id + " was not found in this tenant."));
        }

        private static EmployeeWriteResult TreeRefused(OrganizationTreeException refusal)
        {
            EmployeeWriteResult result = EmployeeWriteResult.Fail(EmployeeWriteStatusEnum.TreeRefused, refusal.Message);
            result.TreeRefusal = refusal.Refusal;
            return result;
        }

        #endregion
    }
}
