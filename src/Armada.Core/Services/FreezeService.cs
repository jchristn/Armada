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
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Places, previews and releases freezes for a caller, and stops the running work in the reach of one that cancels (AG-2.20).
    /// Who may freeze: a person who belongs to the office of an executive (its owner or a member) freezes that executive and any
    /// employee, subtree or lineage under it, a person freezes a lineage of their own direct dispatch, a tenant admin anything in
    /// the tenant, a global admin the server, and an employee freezes below itself. Who may release: the approver set of the
    /// frozen scope (AG-2.21: the owner of its executive, the members of the office who may approve, the tenant admins), the
    /// people a lineage with no executive runs for, a tenant admin for the tenant and a global admin for the server. No run ever
    /// releases, and the freeze of a guard takes a signed-in person (PersonOnlyActs ReleaseGuardFreeze).
    /// </summary>
    public sealed class FreezeService
    {
        private const int _MaxListed = 100;

        /// <summary>
        /// Called when a release may let work start, or null.
        /// </summary>
        public Action? DispatchRequested { get; set; } = null;

        /// <summary>
        /// Changes the status of missions that are cancelled with their lineage. The Admiral sets its own, which tells clients.
        /// </summary>
        public MissionTransitions Transitions { get; set; }

        private readonly string _Header = "[FreezeService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly LineageContext _Lineages;
        private readonly FreezeGate _Gate;
        private readonly List<IFreezableWork> _Work = new List<IFreezableWork>();
        private readonly SemaphoreSlim _CancelLock = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="lineages">Lineages, which hold the store of freezes.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public FreezeService(DatabaseDriver database, LoggingModule logging, LineageContext lineages)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Gate = new FreezeGate(database);
            Transitions = new MissionTransitions(database);
        }

        /// <summary>
        /// Add a kind of work that freezes hold and stop. Call it at startup.
        /// </summary>
        /// <param name="work">The kind.</param>
        /// <exception cref="ArgumentNullException">work is null.</exception>
        /// <exception cref="InvalidOperationException">The kind is registered already.</exception>
        public void Register(IFreezableWork work)
        {
            ArgumentNullException.ThrowIfNull(work);
            if (_Work.Any(w => w.Kind == work.Kind)) throw new InvalidOperationException(work.Kind + " is registered already.");
            _Work.Add(work);
        }

        /// <summary>
        /// What a freeze would hold and stop. Nothing changes.
        /// </summary>
        /// <param name="caller">Caller. It must be allowed to place the freeze.</param>
        /// <param name="request">The freeze.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">The scope and its id do not go together.</exception>
        /// <exception cref="KeyNotFoundException">The employee or lineage does not exist or is not visible.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not place it.</exception>
        public async Task<FreezePreview> PreviewAsync(AuthContext caller, FreezeRequest request, CancellationToken token = default)
        {
            Freeze freeze = await BuildAsync(caller, request, token).ConfigureAwait(false);
            return new FreezePreview { Scope = freeze.Scope, ScopeId = freeze.ScopeId, TenantId = freeze.TenantId, Cancel = freeze.Cancel, Work = Summarize(await ListAsync(freeze, token).ConfigureAwait(false)) };
        }

        /// <summary>
        /// Place a freeze and, when it says so, cancel the running work in its reach. When the same scope already has one like it
        /// that a person or a manager placed, that one is returned and its cancel runs again.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The freeze, with a reason.</param>
        /// <param name="from">Client it comes from.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze with the work it holds.</returns>
        /// <exception cref="ArgumentNullException">caller or request is null.</exception>
        /// <exception cref="ArgumentException">There is no reason, or the scope and its id do not go together.</exception>
        /// <exception cref="KeyNotFoundException">The employee or lineage does not exist or is not visible.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not place it.</exception>
        public async Task<FreezeDetail> PlaceAsync(AuthContext caller, FreezeRequest request, string? from, CancellationToken token = default)
        {
            Freeze freeze = await BuildAsync(caller, request, token).ConfigureAwait(false);
            if (freeze.Reason.Length == 0) throw new ArgumentException("Say why in Reason.", nameof(request));
            freeze.PlacedFrom = from;
            Freeze? existing = (await _Database.Freezes.EnumerateActiveAsync(freeze.TenantId, token).ConfigureAwait(false))
                .FirstOrDefault(f => f.Scope == freeze.Scope && f.ScopeId == freeze.ScopeId && f.TenantId == freeze.TenantId && f.PlacedBy != FreezePlacerEnum.Guard && (f.Cancel || !freeze.Cancel));
            freeze = existing ?? await _Lineages.Freezes.PlaceAsync(freeze, token).ConfigureAwait(false);
            FreezeDetail detail = new FreezeDetail { Freeze = freeze };
            await NameAsync(caller, freeze, token).ConfigureAwait(false);
            await MarkReleasableAsync(caller, freeze, token).ConfigureAwait(false);
            if (freeze.Cancel) detail.Failures = await CancelRunningAsync(freeze, token).ConfigureAwait(false);
            detail.Work = Summarize(await ListAsync(freeze, token).ConfigureAwait(false));
            return detail;
        }

        /// <summary>
        /// Release a freeze. The work it held starts again, unless another freeze holds it too.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Freeze id.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="from">Client it comes from.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze.</returns>
        /// <exception cref="ArgumentNullException">caller is null or id is empty.</exception>
        /// <exception cref="KeyNotFoundException">The freeze does not exist or is not visible.</exception>
        /// <exception cref="PersonOnlyException">A run asks, or a guard placed it and the caller is not a signed-in person.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller is not in the approver set of the frozen scope.</exception>
        public Task<Freeze> ReleaseAsync(AuthContext caller, string id, string? reason, string? from, CancellationToken token = default)
        {
            return SettleAsync(caller, id, new FreezeReleaseRequest { Reason = reason }, from, token);
        }

        /// <summary>
        /// Release a freeze, or decide what becomes of the lineage that a guard froze: release it with a higher limit for this
        /// lineage only, or close it and cancel its work (AG-7.12).
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Freeze id.</param>
        /// <param name="request">The reason, and for a guard's freeze of a lineage the limit or the close.</param>
        /// <param name="from">Client it comes from.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze.</returns>
        /// <exception cref="ArgumentNullException">caller or request is null, or id is empty.</exception>
        /// <exception cref="ArgumentException">A limit or a close was asked for a freeze that takes neither, or the limit lets nothing through.</exception>
        /// <exception cref="KeyNotFoundException">The freeze does not exist or is not visible.</exception>
        /// <exception cref="PersonOnlyException">A run asks, or a guard placed it and the caller is not a signed-in person.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller is not in the approver set of the frozen scope.</exception>
        /// <exception cref="InvalidOperationException">The freeze was released before, or work in the lineage did not confirm that it stopped.</exception>
        public async Task<Freeze> SettleAsync(AuthContext caller, string id, FreezeReleaseRequest request, string? from, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            Freeze freeze = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            if (IsRun(caller) || caller.ConversationId != null) throw new PersonOnlyException("Only a person can release a freeze. An agent cannot release one, not even its own.");
            string? refusal = await new FreezeApprovers(_Database).WhyNotAsync(caller, freeze, token).ConfigureAwait(false);
            if (refusal != null) throw new UnauthorizedAccessException(refusal);
            if (freeze.PlacedBy == FreezePlacerEnum.Guard && !IsSession(caller))
                throw new PersonOnlyException("A guard placed this freeze, so only a person signed in to Armada can release it. A token cannot. Sign in and release it there.");
            bool close = request.Action == FreezeReleaseActionEnum.CloseLineage;
            if (close || request.Limit.HasValue) await CheckDecisionAsync(freeze, request, token).ConfigureAwait(false);
            LineageCloser closer = new LineageCloser(_Database, _Lineages, Transitions);
            List<Lineage> closing = new List<Lineage>();
            if (close)
            {
                await EmptyAsync(freeze, caller.UserId, token).ConfigureAwait(false);
                closing = await closer.CancelWaitingAsync(freeze, token).ConfigureAwait(false);
            }

            bool released = await _Lineages.Freezes.ReleaseAsync(freeze, caller.UserId, from, request.Reason, token).ConfigureAwait(false);
            if (released && request.Limit.HasValue) await _Lineages.Guard.ExtendAsync(freeze, request.Limit.Value, caller.UserId, token).ConfigureAwait(false);
            else if (released && !close) await _Lineages.Guard.AllowAsMuchAgainAsync(freeze, caller.UserId, token).ConfigureAwait(false);
            await closer.CloseAsync(closing, caller.UserId, token).ConfigureAwait(false);
            if (released) DispatchRequested?.Invoke();
            return await _Database.Freezes.ReadAsync(freeze.Id, token).ConfigureAwait(false) ?? freeze;
        }

        /// <summary>
        /// Read a freeze with the work it holds.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Freeze id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze.</returns>
        /// <exception cref="ArgumentNullException">caller is null or id is empty.</exception>
        /// <exception cref="KeyNotFoundException">The freeze does not exist or is not visible.</exception>
        public async Task<FreezeDetail> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            Freeze freeze = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            await MarkReleasableAsync(caller, freeze, token).ConfigureAwait(false);
            FreezeDetail detail = new FreezeDetail { Freeze = freeze };
            if (freeze.State == FreezeStateEnum.Active) detail.Work = Summarize(await ListAsync(freeze, token).ConfigureAwait(false), caller.IsAdmin || freeze.Scope != FreezeScopeEnum.Server);
            return detail;
        }

        /// <summary>
        /// Read a page of freezes, each with how much work it holds.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging and order.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">caller or query is null.</exception>
        public async Task<EnumerationResult<Freeze>> EnumerateAsync(AuthContext caller, EnumerationQuery query, FreezeCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            ScopedEnumerationFilter filter = caller.IsAdmin ? new ScopedEnumerationFilter() : ScopedEnumerationFilter.ForTenant(caller.TenantId);
            EnumerationResult<Freeze> page = await _Database.Freezes.EnumeratePageAsync(query, filter, criteria, token).ConfigureAwait(false);
            foreach (Freeze freeze in page.Objects)
            {
                await NameAsync(caller, freeze, token).ConfigureAwait(false);
                await MarkReleasableAsync(caller, freeze, token).ConfigureAwait(false);
            }

            foreach (Freeze freeze in page.Objects.Where(f => f.State == FreezeStateEnum.Active && (caller.IsAdmin || f.Scope != FreezeScopeEnum.Server)))
            {
                List<FreezableWorkItem> work = await ListAsync(freeze, token).ConfigureAwait(false);
                freeze.HeldCount = work.Count(w => !w.Running);
                freeze.RunningCount = work.Count(w => w.Running);
            }
            return page;
        }

        /// <summary>
        /// Cancel what still runs under the freezes that cancel: work that was starting while the freeze was placed, a run that did
        /// not confirm it stopped, and what an Admiral that stopped in between left. The health check calls it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task EnforceAsync(CancellationToken token = default)
        {
            foreach (Freeze freeze in (await _Database.Freezes.EnumerateActiveAsync(null, token).ConfigureAwait(false)).Where(f => f.Cancel)) await CancelRunningAsync(freeze, token).ConfigureAwait(false);
        }

        // A lineage has no name of its own: the first thing it was asked to do tells two frozen ones apart. Only for those who may
        // open the lineage, since a title can say what somebody else works on.
        private async Task NameAsync(AuthContext caller, Freeze freeze, CancellationToken token)
        {
            if (freeze.Scope != FreezeScopeEnum.Lineage || String.IsNullOrEmpty(freeze.ScopeId)) return;
            if (!caller.IsAdmin && !caller.IsTenantAdmin)
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(freeze.ScopeId, token).ConfigureAwait(false);
                if (lineage == null || !lineage.People.Any(p => p.UserId == caller.UserId)) return;
            }

            LineageMission? first = (await _Database.Lineages.EnumerateMissionsAsync(freeze.ScopeId, 1, token).ConfigureAwait(false)).FirstOrDefault();
            if (first == null) return;
            Voyage? voyage = first.VoyageId == null ? null : await _Database.Voyages.ReadAsync(first.VoyageId, token).ConfigureAwait(false);
            freeze.SubjectTitle = voyage?.Title ?? first.Title;
        }

        private async Task CheckDecisionAsync(Freeze freeze, FreezeReleaseRequest request, CancellationToken token)
        {
            if (freeze.PlacedBy != FreezePlacerEnum.Guard || freeze.Scope != FreezeScopeEnum.Lineage || freeze.Guard == null)
                throw new ArgumentException("Limit and CloseLineage are for a lineage that a guard froze. Release this freeze as it is.", nameof(request));
            if (freeze.Guard == GuardEnum.Budget && request.Limit.HasValue) throw new ArgumentException("A budget placed this freeze, and its limit is the budget itself. Raise the budget, or release the freeze to allow as much again.", nameof(request));
            if (freeze.State != FreezeStateEnum.Active) throw new InvalidOperationException("This freeze was released already.");
            if (!request.Limit.HasValue) return;
            if (request.Action == FreezeReleaseActionEnum.CloseLineage) throw new ArgumentException("Give a Limit to let the lineage go on, or close it. Not both.", nameof(request));
            long smallest = await _Lineages.Guard.SmallestExtensionAsync(freeze, token).ConfigureAwait(false);
            if (request.Limit.Value < smallest) throw new ArgumentException("The lineage already used that much. Limit must be at least " + smallest + ".", nameof(request));
            if (request.Limit.Value > Int32.MaxValue) throw new ArgumentException("Limit is at most " + Int32.MaxValue + ".", nameof(request));
        }

        // Stop what runs and cancel what waits under the root, while the freeze still keeps new work from starting.
        private async Task EmptyAsync(Freeze freeze, string? userId, CancellationToken token)
        {
            Freeze stop = new Freeze
            {
                Id = freeze.Id, TenantId = freeze.TenantId, Scope = freeze.Scope, ScopeId = freeze.ScopeId, Reason = freeze.Reason, Cancel = true, PlacedBy = freeze.PlacedBy, Guard = freeze.Guard, PlacedByUserId = userId, CreatedUtc = freeze.CreatedUtc
            };
            List<string> failures = await CancelRunningAsync(stop, token, true).ConfigureAwait(false);
            if (failures.Count > 0) throw new InvalidOperationException("The lineage is still frozen, because some of its work did not stop: " + String.Join(" ", failures) + " Try again when it has.");
        }

        // The same three questions as SettleAsync, so that no client offers a release that is refused.
        private async Task MarkReleasableAsync(AuthContext caller, Freeze freeze, CancellationToken token)
        {
            if (freeze.State != FreezeStateEnum.Active) return;
            freeze.MayRelease = !IsRun(caller) && caller.ConversationId == null
                && (freeze.PlacedBy != FreezePlacerEnum.Guard || IsSession(caller))
                && await new FreezeApprovers(_Database).WhyNotAsync(caller, freeze, token).ConfigureAwait(false) == null;
        }

        private static bool IsRun(AuthContext caller)
        {
            return caller.EmployeeId != null || caller.RunTokenId != null || caller.TurnId != null || caller.MissionId != null;
        }

        private static bool IsSession(AuthContext caller)
        {
            return CallerKinds.IsPerson(caller);
        }

        private static FreezeWork Summarize(List<FreezableWorkItem> items, bool listed = true)
        {
            List<FreezableWorkItem> held = items.Where(i => !i.Running).ToList();
            List<FreezableWorkItem> running = items.Where(i => i.Running).ToList();
            FreezeWork work = new FreezeWork();
            // A member of one tenant does not see the work of the others through a freeze of the server.
            if (!listed) return work;
            work.HeldCount = held.Count;
            work.RunningCount = running.Count;
            work.Held = held.Take(_MaxListed).ToList();
            work.Running = running.Take(_MaxListed).ToList();
            return work;
        }

        private async Task<Freeze> ReadVisibleAsync(AuthContext caller, string id, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            Freeze? freeze = await _Database.Freezes.ReadAsync(id, token).ConfigureAwait(false);
            if (freeze == null || (!caller.IsAdmin && freeze.TenantId != null && freeze.TenantId != caller.TenantId)) throw new KeyNotFoundException("Freeze not found: " + id);
            return freeze;
        }

        private async Task<List<FreezableWorkItem>> ListAsync(Freeze freeze, CancellationToken token)
        {
            FreezeReach reach = await _Gate.ReachAsync(freeze, token).ConfigureAwait(false);
            List<FreezableWorkItem> items = new List<FreezableWorkItem>();
            foreach (IFreezableWork work in _Work) items.AddRange(await work.ListAsync(reach, token).ConfigureAwait(false));
            return items;
        }

        private async Task<List<string>> CancelRunningAsync(Freeze freeze, CancellationToken token, bool waiting = false)
        {
            List<string> failures = new List<string>();
            await _CancelLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                // Battery and fleet action runs stop first, so that they start nothing while their missions are stopped.
                FreezeReach reach = await _Gate.ReachAsync(freeze, token).ConfigureAwait(false);
                foreach (IFreezableWork work in _Work.OrderByDescending(w => w.Kind))
                {
                    foreach (FreezableWorkItem item in (await work.ListAsync(reach, token).ConfigureAwait(false)).Where(i => i.Running || waiting))
                    {
                        try
                        {
                            await work.CancelAsync(item, freeze, token).ConfigureAwait(false);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            _Logging.Warn(_Header + "freeze " + freeze.Id + " could not stop " + item.Kind + " " + item.Id + ": " + ex.Message);
                            failures.Add(item.Kind + " " + item.Id + " did not confirm it stopped.");
                        }
                    }
                }
            }
            finally
            {
                _CancelLock.Release();
            }
            return failures;
        }

        private async Task<Freeze> BuildAsync(AuthContext caller, FreezeRequest request, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            bool needsId = request.Scope == FreezeScopeEnum.Employee || request.Scope == FreezeScopeEnum.Subtree || request.Scope == FreezeScopeEnum.Lineage;
            string? scopeId = String.IsNullOrWhiteSpace(request.ScopeId) ? null : request.ScopeId.Trim();
            string? namedTenant = String.IsNullOrWhiteSpace(request.TenantId) ? null : request.TenantId.Trim();
            if (needsId && scopeId == null) throw new ArgumentException("A freeze of scope " + request.Scope + " needs ScopeId.", nameof(request));
            if (!needsId && scopeId != null) throw new ArgumentException("A freeze of scope " + request.Scope + " takes no ScopeId.", nameof(request));
            if (namedTenant != null && request.Scope != FreezeScopeEnum.Tenant) throw new ArgumentException("TenantId goes with the scope Tenant only.", nameof(request));
            if (namedTenant != null && namedTenant != caller.TenantId && !caller.IsAdmin) throw new UnauthorizedAccessException("Only a global admin freezes another tenant.");

            Freeze freeze = new Freeze { Scope = request.Scope, ScopeId = scopeId, TenantId = caller.TenantId, Reason = request.Reason?.Trim() ?? "", Cancel = request.Cancel, PlacedByUserId = caller.UserId };
            if (request.Scope == FreezeScopeEnum.Tenant)
            {
                if (namedTenant != null && await _Database.Tenants.ReadAsync(namedTenant, token).ConfigureAwait(false) == null) throw new KeyNotFoundException("Tenant not found: " + namedTenant);
                freeze.TenantId = namedTenant ?? caller.TenantId;
            }
            if (freeze.Scope == FreezeScopeEnum.Server) freeze.TenantId = null;

            Employee? executive = null;
            Lineage? lineage = null;
            List<Employee> chain = new List<Employee>();
            if (needsId)
            {
                string? employeeId = scopeId;
                if (request.Scope == FreezeScopeEnum.Lineage)
                {
                    lineage = await _Database.Lineages.ReadAsync(scopeId!, token).ConfigureAwait(false);
                    if (lineage == null || (!caller.IsAdmin && lineage.TenantId != caller.TenantId)) throw new KeyNotFoundException("Lineage not found: " + scopeId);
                    freeze.TenantId = lineage.TenantId;
                    employeeId = lineage.RootEmployeeId;
                }
                else
                {
                    Employee? employee = await _Database.Employees.ReadAsync(scopeId!, token).ConfigureAwait(false);
                    if (employee == null || (!caller.IsAdmin && employee.TenantId != caller.TenantId)) throw new KeyNotFoundException("Employee not found: " + scopeId);
                    freeze.TenantId = employee.TenantId;
                }
                if (employeeId != null) chain = await _Database.Employees.EnumerateChainAsync(freeze.TenantId!, employeeId, token).ConfigureAwait(false);
                executive = chain.FirstOrDefault(e => e.ParentEmployeeId == null);
            }

            if (IsRun(caller))
            {
                string? actor = caller.EmployeeId ?? (caller.MissionId == null ? null : (await _Database.Missions.ReadAsync(caller.MissionId, token).ConfigureAwait(false))?.EmployeeId);
                bool below = actor != null && chain.Any(e => e.Id == actor) && (lineage != null ? lineage.RootEmployeeId != actor : scopeId != actor);
                if (!below) throw new UnauthorizedAccessException("An employee freezes only the employees below it and their lineages.");
                freeze.PlacedBy = FreezePlacerEnum.Manager;
                freeze.PlacedByEmployeeId = actor;
                return freeze;
            }

            if (caller.IsAdmin) return freeze;
            if (freeze.Scope == FreezeScopeEnum.Server) throw new UnauthorizedAccessException("Only a global admin can freeze the whole server.");
            if (caller.IsTenantAdmin) return freeze;
            if (freeze.Scope == FreezeScopeEnum.Tenant) throw new UnauthorizedAccessException("Only a tenant admin can freeze the whole tenant. Freeze the executive or the employee instead.");
            if (lineage != null && lineage.RootEmployeeId == null)
            {
                if (RunsFor(lineage, caller)) return freeze;
                throw new UnauthorizedAccessException("This lineage is someone else's direct work. Only the people it runs for and the tenant admins can freeze it.");
            }

            if (await BelongsToAnOfficeAsync(caller, chain, token).ConfigureAwait(false)) return freeze;
            throw new UnauthorizedAccessException("You can freeze only an executive whose office you belong to, and the employees and lineages under it. "
                + "Ask " + (executive == null ? "a tenant admin" : "the owner of " + executive.Name + " or a tenant admin") + " to add you to the office, or to freeze it for you.");
        }

        private static bool RunsFor(Lineage lineage, AuthContext caller)
        {
            return !String.IsNullOrEmpty(caller.UserId) && lineage.People.Any(p => p.UserId == caller.UserId);
        }

        // The owner of any employee in the chain, or a member of the office of any executive in it.
        internal async Task<bool> BelongsToAnOfficeAsync(AuthContext caller, List<Employee> chain, CancellationToken token)
        {
            if (String.IsNullOrEmpty(caller.UserId)) return false;
            if (chain.Any(e => e.OwnerUserId == caller.UserId)) return true;
            foreach (Employee executive in chain.Where(e => e.HasOffice && e.TenantId != null))
            {
                if (await _Database.OfficeMembers.ReadAsync(executive.TenantId!, executive.Id, caller.UserId, token).ConfigureAwait(false) != null) return true;
            }

            return false;
        }

        // Null when the caller is in the approver set of the frozen scope, or else the refusal in plain words.
    }
}
