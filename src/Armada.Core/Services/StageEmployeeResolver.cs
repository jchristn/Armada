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

    /// <summary>
    /// The single owner of "who does this stage": the employee the mission or voyage assigns, else the one the stage
    /// names, else (AG-3.14, when an employee dispatches) the nearest employee below it with the duty, then a shared employee
    /// with the duty, else the shared built-in employee for the stage's duty. Which captain then runs the work is decided by
    /// <see cref="CaptainTargetResolver"/> and the router.
    /// </summary>
    public sealed class StageEmployeeResolver
    {
        #region Private-Members

        private static readonly IReadOnlyList<StageEmployeeRule> _Rules = new List<StageEmployeeRule>
        {
            new StageEmployeeRule(StageEmployeeSourceEnum.Assignment, "assigned by the mission or voyage",
                f => f.Assigned != null, f => f.Assigned, f => f.Assigned!.Name, f => f.AssignedDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.BuiltIn, "the name assigned stands for the duty of this built-in employee",
                f => f.AssignedName != null && f.BuiltIn != null, f => f.BuiltIn, f => f.BuiltIn!.Name, f => f.AssignedDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.None, "no employee has the name assigned",
                f => f.AssignedName != null, f => null, f => LegacyPersonaDuties.NormalizeName(f.AssignedName), f => f.AssignedDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.Stage, "named by the pipeline stage",
                f => !f.AssignedDuty.HasValue && f.StageEmployee != null && !f.StageEmployee.IsBuiltIn, f => f.StageEmployee, f => f.StageEmployee!.Name, f => f.StageDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.Subtree, "the nearest employee with the duty below the employee that dispatches",
                f => f.Nearest != null, f => f.Nearest, f => f.Nearest!.Name, f => f.AssignedDuty ?? f.StageDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.Shared, "a shared employee with the duty",
                f => f.Shared != null, f => f.Shared, f => f.Shared!.Name, f => f.AssignedDuty ?? f.StageDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.BuiltIn, "the built-in employee for the duty assigned",
                f => f.AssignedDuty.HasValue && f.BuiltIn != null, f => f.BuiltIn, f => f.BuiltIn!.Name, f => f.AssignedDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.None, "no employee holds the duty assigned",
                f => f.AssignedDuty.HasValue, f => null, f => DutyCatalog.For(f.AssignedDuty!.Value).BuiltInEmployeeName, f => f.AssignedDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.Stage, "named by the pipeline stage",
                f => f.StageEmployee != null, f => f.StageEmployee, f => f.StageEmployee!.Name, f => f.StageDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.BuiltIn, "the built-in employee for the duty of the stage",
                f => f.StageDuty.HasValue && f.BuiltIn != null, f => f.BuiltIn, f => f.BuiltIn!.Name, f => f.StageDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.None, "no employee has the name the stage gives",
                f => f.StageName != null, f => null, f => f.StageName, f => f.StageDuty),
            new StageEmployeeRule(StageEmployeeSourceEnum.None, "the work names no employee",
                f => true, f => null, f => null, f => null)
        }.AsReadOnly();

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public StageEmployeeResolver(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Decide who does a stage.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision. A built-in name that matches no employee is kept as a name, with no employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when no employee has the id or name assigned, the employee assigned is retired, or
        /// it does not have the duty asked for.</exception>
        /// <exception cref="NoEmployeeForDutyException">Thrown when the duty has no built-in employee and nobody who could be chosen has it.</exception>
        public async Task<StageEmployeeResolution> ResolveAsync(StageEmployeeRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Duty.HasValue && Enum.IsDefined(request.Duty.Value) && DutyCatalog.For(request.Duty.Value).RunsAs == DutyRunKindEnum.Turn)
                throw new ArgumentException("The duty " + request.Duty.Value + " runs as turns of its employee, never as a mission or a stage. Assign the work to the employee with assign_work instead.", nameof(request));
            StageEmployeeFacts facts = new StageEmployeeFacts
            {
                AssignedName = String.IsNullOrWhiteSpace(request.Employee) ? null : request.Employee.Trim(),
                AssignedDuty = request.Duty
            };
            if (facts.AssignedName != null)
            {
                facts.Assigned = await EmployeeScopeLookup.ReadAsync(_Database, request.TenantId, facts.AssignedName, request.UserId, token).ConfigureAwait(false);
                // A built-in name still stands for its duty. Any other name nobody has would run as General, with no check on the result.
                if (facts.Assigned == null && (EmployeeScopeLookup.IsId(facts.AssignedName) || DutyResolver.OfName(facts.AssignedName) == DutyEnum.General))
                    throw new ArgumentException("Employee " + facts.AssignedName + " was not found. List the employees to see their names and ids.", nameof(request));
                if (facts.Assigned?.Status == EmployeeStatusEnum.Retired)
                    throw new ArgumentException("Employee " + facts.Assigned.Name + " is retired and takes no new work. Choose another employee.", nameof(request));
                if (facts.Assigned != null && request.Duty.HasValue && !facts.Assigned.Duties.Contains(request.Duty.Value))
                    throw new ArgumentException("Employee " + facts.Assigned.Name + " does not have the duty " + request.Duty.Value + ". It has " + String.Join(", ", facts.Assigned.Duties) + ". Choose one of those, another employee, or add the duty to this one.", nameof(request));
                facts.AssignedDuty ??= DutyOf(facts.AssignedName, facts.Assigned);
            }
            else if (request.Stage != null && !request.Duty.HasValue)
            {
                await ReadStageAsync(request, request.Stage, facts, token).ConfigureAwait(false);
            }

            DutyEnum? duty = facts.AssignedDuty ?? facts.StageDuty;
            if (facts.AssignedName == null && (facts.AssignedDuty.HasValue || facts.StageEmployee == null || facts.StageEmployee.IsBuiltIn) && duty.HasValue && !String.IsNullOrEmpty(request.DispatchingEmployeeId))
                await ReadOrganizationAsync(request, duty.Value, facts, token).ConfigureAwait(false);
            if (facts.Assigned == null && facts.StageEmployee == null && duty.HasValue)
                facts.BuiltIn = await EmployeeScopeLookup.ReadBuiltInAsync(_Database, request.TenantId, duty.Value, token).ConfigureAwait(false);
            // Research and Triage have no built-in employee to fall back to, so a person's work looks for a shared one too, and
            // work that still finds nobody is refused instead of running as no one.
            bool ownOnly = duty.HasValue && duty.Value != DutyEnum.General && Enum.IsDefined(duty.Value) && DutyCatalog.For(duty.Value).BuiltInEmployeeName == null;
            if (ownOnly && facts.Assigned == null && facts.StageEmployee == null && facts.Nearest == null && facts.Shared == null && String.IsNullOrEmpty(request.DispatchingEmployeeId))
            {
                string tenantId = String.IsNullOrEmpty(request.TenantId) ? Constants.DefaultTenantId : request.TenantId;
                List<Employee> shared = await SharedAsync(tenantId, null, duty!.Value, request.UserId, token).ConfigureAwait(false);
                if (shared.Count > 0) facts.Shared = (await RankAsync(tenantId, shared, duty.Value, token).ConfigureAwait(false))[0];
            }

            StageEmployeeResolution decided = Decide(facts);
            if (ownOnly && decided.Employee == null) throw new NoEmployeeForDutyException(duty!.Value);
            return decided;
        }

        /// <summary>
        /// Every employee that stood for the work when <paramref name="resolved"/> was found for its duty, that one first: the
        /// others as near below the employee that dispatches, or the other shared ones. Only the resolved one when it was
        /// named, is built in, or nobody dispatches.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">User the work belongs to.</param>
        /// <param name="dispatchingEmployeeId">Employee that dispatches, or null.</param>
        /// <param name="duty">Duty.</param>
        /// <param name="resolved">The employee found.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employees, at least one.</returns>
        /// <exception cref="ArgumentNullException">Thrown when resolved is null.</exception>
        public async Task<List<Employee>> EnumerateConsideredAsync(string? tenantId, string? userId, string? dispatchingEmployeeId, DutyEnum duty, Employee resolved, CancellationToken token = default)
        {
            if (resolved == null) throw new ArgumentNullException(nameof(resolved));
            List<Employee> considered = new List<Employee> { resolved };
            if (resolved.IsBuiltIn || String.IsNullOrEmpty(tenantId) || String.IsNullOrEmpty(dispatchingEmployeeId)) return considered;
            List<Employee> group = Closest(await _Database.Employees.EnumerateSubtreeAsync(tenantId, dispatchingEmployeeId, token).ConfigureAwait(false), dispatchingEmployeeId, duty, userId);
            if (group.Count == 0) group = await SharedAsync(tenantId, dispatchingEmployeeId, duty, userId, token).ConfigureAwait(false);
            if (!group.Any(e => e.Id == resolved.Id)) return considered;
            considered.AddRange((await RankAsync(tenantId, group, duty, token).ConfigureAwait(false)).Where(e => e.Id != resolved.Id));
            return considered;
        }

        /// <summary>
        /// Read the employee a mission already names: by id, else by the recorded name, else the built-in employee for its
        /// duty. A mission that names no one counts as Build work. A retired employee keeps the work it has.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null when the mission's tenant has none that fits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<Employee?> ReadForMissionAsync(Mission mission, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            Employee? employee = null;
            if (!String.IsNullOrEmpty(mission.EmployeeId))
                employee = await EmployeeScopeLookup.ReadAsync(_Database, mission.TenantId, mission.EmployeeId, mission.UserId, token).ConfigureAwait(false);
            if (employee == null && !String.IsNullOrWhiteSpace(mission.EmployeeName))
                employee = await EmployeeScopeLookup.ReadAsync(_Database, mission.TenantId, mission.EmployeeName, mission.UserId, token).ConfigureAwait(false);
            return employee ?? await EmployeeScopeLookup.ReadBuiltInAsync(_Database, mission.TenantId, DutyResolver.OfOrBuild(mission), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Give a mission the employee and duty a caller asked for. With neither, the mission names no one.
        /// </summary>
        /// <param name="mission">Mission. Its tenant and user are read.</param>
        /// <param name="employee">Employee id or name, or null.</param>
        /// <param name="duty">Duty, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="ArgumentException">Thrown for an employee the work cannot be given to; see <see cref="ResolveAsync"/>.</exception>
        public async Task AssignRequestedAsync(Mission mission, string? employee, DutyEnum? duty, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            StageEmployeeResolution resolution = await ResolveAsync(new StageEmployeeRequest { TenantId = mission.TenantId, UserId = mission.UserId, Employee = employee, Duty = duty }, token).ConfigureAwait(false);
            resolution.ApplyTo(mission);
        }

        /// <summary>
        /// Change who does a stored mission, as an update asks. With neither an employee nor a duty nothing changes. A duty
        /// alone goes to the built-in employee for it, unless the mission has that duty already. Once the mission has
        /// started its employee and duty stay: its instructions, tools and output contract were made for them, and the
        /// track record of the employee counts the run.
        /// </summary>
        /// <param name="mission">Mission. Its tenant and user are read.</param>
        /// <param name="employee">Employee id or name, or null.</param>
        /// <param name="duty">Duty, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="ArgumentException">Thrown for an employee the work cannot be given to; see <see cref="ResolveAsync"/>.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the mission has started and the update names another employee or duty.</exception>
        public async Task ReassignAsync(Mission mission, string? employee, DutyEnum? duty, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (employee == null && !duty.HasValue) return;
            string? idBefore = mission.EmployeeId;
            string? nameBefore = mission.EmployeeName;
            DutyEnum? dutyBefore = mission.Duty;
            await AssignRequestedAsync(mission, employee ?? (duty == mission.Duty ? mission.EmployeeId ?? mission.EmployeeName : null), duty, token).ConfigureAwait(false);
            if (WorkerEnvelopeRules.CanChangeMissionEnvelope(mission)) return;
            bool sameEmployee = idBefore != null ? idBefore == mission.EmployeeId : String.Equals(nameBefore, mission.EmployeeName, StringComparison.OrdinalIgnoreCase);
            if (sameEmployee && (dutyBefore == null || dutyBefore == mission.Duty)) return;
            throw new InvalidOperationException("The employee and the duty can only change while the mission is Pending or Assigned and not started; mission "
                + mission.Id + " is " + mission.Status + ".");
        }

        /// <summary>
        /// Give a mission the built-in employee for a duty, as rework, rescue and review missions have.
        /// </summary>
        /// <param name="mission">Mission. Its tenant and user are read.</param>
        /// <param name="duty">Duty.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task AssignDutyAsync(Mission mission, DutyEnum duty, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            StageEmployeeResolution resolution = await ResolveAsync(new StageEmployeeRequest { TenantId = mission.TenantId, UserId = mission.UserId, Duty = duty }, token).ConfigureAwait(false);
            resolution.ApplyTo(mission);
        }

        /// <summary>
        /// Give a mission the employee that did the build work it continues, or the built-in Build employee when the source
        /// names no one or did other work.
        /// </summary>
        /// <param name="mission">Mission. Its tenant and user are read.</param>
        /// <param name="source">Mission whose work it continues.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission or source is null.</exception>
        public async Task AssignBuildAsync(Mission mission, Mission source, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!String.IsNullOrWhiteSpace(source.EmployeeName) && DutyResolver.Of(source) == DutyEnum.Build) mission.CopyEmployeeFrom(source);
            else await AssignDutyAsync(mission, DutyEnum.Build, token).ConfigureAwait(false);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The decision for facts already read.
        /// </summary>
        internal static StageEmployeeResolution Decide(StageEmployeeFacts facts)
        {
            StageEmployeeRule rule = _Rules.First(r => r.Applies(facts));
            StageEmployeeResolution resolution = new StageEmployeeResolution
            {
                Employee = rule.Employee(facts),
                EmployeeName = rule.Name(facts),
                Duty = rule.Duty(facts),
                Source = rule.Source
            };
            resolution.Explanation = (resolution.EmployeeName ?? "Nobody") + (resolution.Duty.HasValue ? " (" + resolution.Duty.Value + ")" : "") + ": " + rule.Reason
                + (rule.Source == StageEmployeeSourceEnum.Subtree && facts.NearestReason != null ? ", " + facts.NearestReason : "") + ".";
            return resolution;
        }

        /// <summary>
        /// The duty of work given to an employee by name: the one the name stands for when the employee has it, else the
        /// employee's first.
        /// </summary>
        internal static DutyEnum DutyOf(string name, Employee? employee)
        {
            DutyEnum named = DutyResolver.OfName(employee?.Name ?? name);
            if (employee == null || employee.Duties.Count == 0 || employee.Duties.Contains(named)) return named;
            return employee.Duties[0];
        }

        /// <summary>
        /// The duty of a pipeline stage. A stage saved with a name of no built-in employee and no duty was stored as General, so
        /// General counts only for an employee that has it; any other takes the duty of the employee.
        /// </summary>
        internal static DutyEnum DutyOfStage(PipelineStage stage, Employee? employee)
        {
            bool stored = stage.Duty.HasValue && (stage.Duty.Value != DutyEnum.General || employee == null || employee.Duties.Count == 0 || employee.Duties.Contains(DutyEnum.General));
            return stored ? stage.Duty!.Value : DutyOf(employee?.Name ?? stage.EmployeeName, employee);
        }

        #endregion

        #region Private-Methods

        // The nearest employee below the one that dispatches with the duty (by levels, then track record, then open work), else a
        // shared one with the duty. Built-in employees and executives are left to the later rules.
        private async Task ReadOrganizationAsync(StageEmployeeRequest request, DutyEnum duty, StageEmployeeFacts facts, CancellationToken token)
        {
            if (String.IsNullOrEmpty(request.TenantId)) return;
            Employee? dispatcher = await _Database.Employees.ReadAsync(request.TenantId, request.DispatchingEmployeeId!, token).ConfigureAwait(false);
            if (dispatcher == null) return;
            List<Employee> below = await _Database.Employees.EnumerateSubtreeAsync(request.TenantId, dispatcher.Id, token).ConfigureAwait(false);
            List<Employee> closest = Closest(below, dispatcher.Id, duty, request.UserId);
            if (closest.Count > 0)
            {
                int nearest = Levels(closest[0], dispatcher.Id, below.ToDictionary(e => e.Id, e => e, StringComparer.Ordinal));
                facts.Nearest = (await RankAsync(request.TenantId, closest, duty, token).ConfigureAwait(false))[0];
                facts.NearestReason = nearest + (nearest == 1 ? " level" : " levels") + " below " + dispatcher.Name
                    + (closest.Count > 1 ? ", ahead of " + (closest.Count - 1) + " as near by track record and open work" : "");
                return;
            }

            List<Employee> shared = await SharedAsync(request.TenantId, dispatcher.Id, duty, request.UserId, token).ConfigureAwait(false);
            if (shared.Count > 0) facts.Shared = (await RankAsync(request.TenantId, shared, duty, token).ConfigureAwait(false))[0];
        }

        private static List<Employee> Closest(List<Employee> below, string dispatcherId, DutyEnum duty, string? userId)
        {
            Dictionary<string, Employee> byId = below.ToDictionary(e => e.Id, e => e, StringComparer.Ordinal);
            List<Employee> candidates = below.Where(e => e.Id != dispatcherId && Fits(e, duty, userId)).ToList();
            if (candidates.Count == 0) return candidates;
            int nearest = candidates.Min(e => Levels(e, dispatcherId, byId));
            return candidates.Where(e => Levels(e, dispatcherId, byId) == nearest).ToList();
        }

        private async Task<List<Employee>> SharedAsync(string tenantId, string? dispatcherId, DutyEnum duty, string? userId, CancellationToken token)
        {
            return (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { Shared = true, Duty = duty, ExcludeRetired = true }, token).ConfigureAwait(false))
                .Where(e => e.Id != dispatcherId && Fits(e, duty, userId)).ToList();
        }

        // A remote employee is sent the diff and the handoff of the stage before it, so it does a stage only when a mission, a
        // pipeline or a person names it. ConsultOutside is asked for then (RemoteStageRunner), as for any other work sent to it.
        private static bool Fits(Employee employee, DutyEnum duty, string? userId)
        {
            return employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote && employee.Status != EmployeeStatusEnum.Retired && !employee.IsBuiltIn && !employee.HasOffice && employee.Duties.Contains(duty) && EmployeeScopeLookup.Visible(employee, userId);
        }

        private static int Levels(Employee employee, string topId, Dictionary<string, Employee> byId)
        {
            int levels = 0;
            Employee? current = employee;
            while (current != null && current.Id != topId && levels <= byId.Count)
            {
                levels++;
                current = current.ParentEmployeeId != null && byId.TryGetValue(current.ParentEmployeeId, out Employee? above) ? above : null;
            }

            return levels;
        }

        // Track record (share of successful stages of the duty, weighted as the record weighs them) first, then the least open work, then the name.
        private async Task<List<Employee>> RankAsync(string tenantId, List<Employee> candidates, DutyEnum duty, CancellationToken token)
        {
            if (candidates.Count == 1) return candidates;
            Dictionary<string, double> record = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (Employee candidate in candidates)
            {
                List<EmployeeTrackRecord> rows = (await _Database.EmployeeTrackRecords.EnumerateAsync(tenantId, candidate.Id, token).ConfigureAwait(false)).Where(r => r.Duty == duty).ToList();
                double weight = rows.Sum(r => r.SampleWeight);
                record[candidate.Id] = weight <= 0 ? 0.5 : rows.Sum(r => r.SuccessWeight) / weight;
            }

            Dictionary<string, int> open = await _Database.Organization.CountOpenMissionsAsync(tenantId, candidates.Select(c => c.Id).ToList(), token).ConfigureAwait(false);
            return candidates.OrderByDescending(c => record[c.Id]).ThenBy(c => open.TryGetValue(c.Id, out int n) ? n : 0).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private async Task ReadStageAsync(StageEmployeeRequest request, PipelineStage stage, StageEmployeeFacts facts, CancellationToken token)
        {
            facts.StageName = LegacyPersonaDuties.NormalizeName(stage.EmployeeName);
            Employee? employee = String.IsNullOrEmpty(stage.EmployeeId) ? null
                : await EmployeeScopeLookup.ReadAsync(_Database, request.TenantId, stage.EmployeeId, request.UserId, token).ConfigureAwait(false);
            employee ??= await EmployeeScopeLookup.ReadAsync(_Database, request.TenantId, stage.EmployeeName, request.UserId, token).ConfigureAwait(false);
            facts.StageDuty = DutyOfStage(stage, employee);
            facts.StageEmployee = employee?.Status == EmployeeStatusEnum.Retired ? null : employee;
        }

        #endregion
    }
}
