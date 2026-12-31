namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Routing;

    /// <summary>
    /// The plan validator's organization checks and the fit check (AG-6.2, AG-6.3, AG-6.15). For each slice it finds the
    /// employee (named, or the one the stage would get), checks that it exists and holds the duty, that the verifier is
    /// someone else, that a named captain or tier is inside the dispatching executive's ChooseCaptain scope, and then
    /// compares the estimate with the effective limit and the captains' model profiles (<see cref="SliceFitChecker"/>).
    /// The same check runs on a draft (<see cref="PreviewAsync"/>), on a Plan stage's plan before fan-out, and on a
    /// dispatch whose missions carry estimates or verifiers.
    /// </summary>
    public class PlanFitService
    {
        #region Public-Members

        /// <summary>
        /// Event type recorded when a plan of a Plan stage is checked.
        /// </summary>
        public const string PlanFitEvent = "plan.fit";

        internal const string DispatchedOutcome = "Dispatched";
        internal const string SentBackOutcome = "SentBack";
        internal const string EscalatedOutcome = "Escalated";

        /// <summary>
        /// Called with each plan.fit event after it is stored. Set it to broadcast the event.
        /// </summary>
        public Action<ArmadaEvent>? OnPlanFit { get; set; } = null;

        /// <summary>
        /// The inbox a plan that did not fit twice is escalated through, which starts a turn of the executive. Null files the
        /// escalation for the executive's next turn.
        /// </summary>
        public EmployeeInboxService? Inbox { get; set; } = null;

        /// <summary>
        /// The routing check of a dispatch, so that a preview of slices a dispatch would reroute fits them to the employee they go to.
        /// Null leaves them with the default.
        /// </summary>
        public Armada.Core.Services.Routing.DispatchRouter? Router { get; set; } = null;

        /// <summary>
        /// The envelope service the check reads employee envelopes through.
        /// </summary>
        public EmployeeEnvelopeService Envelopes { get; }

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly DatabaseDriver _Database;
        private readonly int _MaxHierarchyDepth;
        private readonly EmployeeReferenceReader _Employees;
        private readonly StageEmployeeResolver _Resolver;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="maxHierarchyDepth">Deepest allowed plan parent chain.</param>
        /// <param name="envelopes">Envelope service, or null for one of its own.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public PlanFitService(DatabaseDriver database, int maxHierarchyDepth = Constants.DefaultMaxHierarchyDepth, EmployeeEnvelopeService? envelopes = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _MaxHierarchyDepth = maxHierarchyDepth < 1 ? Constants.DefaultMaxHierarchyDepth : maxHierarchyDepth;
            _Employees = new EmployeeReferenceReader(database);
            _Resolver = new StageEmployeeResolver(database);
            Envelopes = envelopes ?? new EmployeeEnvelopeService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run the validator and the fit check on a draft plan, changing nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The draft, the vessel and the executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request holds no plan.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the vessel or the executive is not one the caller may see.</exception>
        public async Task<PlanFitReport> PreviewAsync(AuthContext caller, PlanFitPreviewRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Plan == null) throw new ArgumentException("Plan is required: the plan as an Architect submits it, with contractVersion 5.");
            CollectionBounds.Validate(request.Plan);
            PlanFitScope scope = new PlanFitScope { TenantId = EmployeeReferenceReader.TenantOf(caller), OwnerUserId = caller.UserId };
            if (!String.IsNullOrWhiteSpace(request.VesselId))
            {
                scope.Vessel = await _Database.Vessels.ReadAsync(scope.TenantId, request.VesselId.Trim(), token).ConfigureAwait(false);
                if (scope.Vessel == null) throw new KeyNotFoundException("Vessel not found: " + request.VesselId);
            }

            if (!String.IsNullOrWhiteSpace(request.Executive)) scope.ExecutiveId = (await _Employees.RequireVisibleAsync(caller, request.Executive, token).ConfigureAwait(false)).Id;
            else if (CallerKinds.IsRun(caller)) scope.ExecutiveId = caller.EmployeeId;

            // The slices of a Plan stage fan out as planned; those of a conversation are dispatched, and a dispatch may reroute one.
            if (String.IsNullOrEmpty(caller.MissionId) && Router != null && scope.Vessel != null) await RouteSlicesAsync(scope, request.Plan, token).ConfigureAwait(false);
            PlanFitReport report = await CheckAsync(scope, request.Plan, token).ConfigureAwait(false);
            AddContractErrors(request.Plan, report);
            Summarize(report);
            PlanFitTelemetry.Checked(report.Result, report.Fits, "preview", report.Slices.Count);
            return report;
        }

        /// <summary>
        /// The fit of a Plan stage's plan now, with the choices people and executives made for its slices. Changes nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="planId">The plan: its Plan stage mission (msn_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan's fit.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the mission is not a Plan stage.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the plan is not one the caller may see.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the Plan stage has no plan yet.</exception>
        public async Task<PlanFitReport> ReadAsync(AuthContext caller, string planId, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Mission planMission = await ReadPlanMissionAsync(caller, planId, token).ConfigureAwait(false);
            ArchitectPlan plan = RequirePlan(planMission);
            PlanFitScope scope = await ArchitectScopeAsync(planMission, token).ConfigureAwait(false);
            PlanFitReport report = await CheckAsync(scope, plan, token).ConfigureAwait(false);
            Summarize(report);
            return report;
        }

        /// <summary>
        /// Change a slice's employee, captain or tier before its plan is dispatched. The authority gate asks an executive's run
        /// for ChooseCaptain reaching what it names before the call gets here. Returns the plan's fit with the change.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="planId">The plan: its Plan stage mission (msn_ prefix).</param>
        /// <param name="sliceNumber">The slice, from 1.</param>
        /// <param name="request">What to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan's fit.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request changes nothing, the slice does not exist, or the employee cannot take the slice.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the plan or the employee is not one the caller may see.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the plan is dispatched already or has no plan yet.</exception>
        public async Task<PlanFitReport> SetSliceTargetAsync(AuthContext caller, string planId, int sliceNumber, SliceTargetRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.Employee) && request.CaptainTarget == null && !request.Tier.HasValue)
                throw new ArgumentException("Name an Employee, a CaptainTarget or a Tier for the slice.");
            string tenantId = EmployeeReferenceReader.TenantOf(caller);
            Mission planMission = await ReadPlanMissionAsync(caller, planId, token).ConfigureAwait(false);
            if (planMission.FanOutCompletedUtc.HasValue)
                throw new InvalidOperationException("Plan " + planMission.Id + " is dispatched already. Change the slice's mission instead.");
            if (planMission.Status == MissionStatusEnum.Failed || planMission.Status == MissionStatusEnum.Cancelled)
                throw new InvalidOperationException("Plan " + planMission.Id + " is " + planMission.Status + " and will not be dispatched.");
            ArchitectPlan plan = RequirePlan(planMission);
            if (sliceNumber < 1 || sliceNumber > plan.Missions.Count || plan.Missions[sliceNumber - 1] == null)
                throw new ArgumentException("The plan has slices 1 to " + plan.Missions.Count + "; there is no slice " + sliceNumber + ".");

            ArchitectPlanMission planned = plan.Missions[sliceNumber - 1];
            DutyEnum duty = PlanSliceRules.DutyOf(planned.Duty) ?? DutyEnum.Build;
            Employee? employee = null;
            if (!String.IsNullOrWhiteSpace(request.Employee))
            {
                employee = await _Employees.RequireVisibleAsync(caller, request.Employee, token).ConfigureAwait(false);
                if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired. Choose an active employee.");
                if (!employee.Duties.Contains(duty)) throw new ArgumentException(employee.Name + " does not hold the " + duty + " duty of slice " + sliceNumber + ".");
            }

            if (request.CaptainTarget != null)
            {
                request.CaptainTarget.Validate();
                string? targetError = await new CaptainReferenceValidator(_Database).CheckTargetAsync(tenantId, request.CaptainTarget, "CaptainTarget", token).ConfigureAwait(false);
                if (targetError != null) throw new ArgumentException(targetError);
            }

            bool executive = !String.IsNullOrEmpty(caller.EmployeeId);
            PlanSlice? existing = await _Database.PlanSlices.ReadAsync(planMission.Id, sliceNumber, token).ConfigureAwait(false);
            // What the last check stored for a slice nobody has set is the plan's and the check's own choice; it starts again from the plan.
            bool chosenBefore = existing != null && (existing.ChosenBy == SliceChoiceSourceEnum.Person || existing.ChosenBy == SliceChoiceSourceEnum.Executive);
            PlanSlice slice = chosenBefore ? existing! : new PlanSlice { PlanId = planMission.Id, SliceNumber = sliceNumber, CreatedUtc = existing?.CreatedUtc ?? DateTime.UtcNow };
            slice.TenantId = planMission.TenantId ?? tenantId;
            slice.Title = planned.Title;
            slice.Duty = duty;
            slice.Estimate = planned.Estimate;
            slice.Verifier = planned.Verifier;
            if (employee != null)
            {
                slice.EmployeeId = employee.Id;
                slice.EmployeeName = employee.Name;
            }

            if (request.CaptainTarget != null) slice.CaptainTarget = request.CaptainTarget.Copy();
            if (request.Tier.HasValue) slice.Tier = request.Tier;
            slice.ChosenBy = executive ? SliceChoiceSourceEnum.Executive : SliceChoiceSourceEnum.Person;
            slice.ChosenByUserId = executive ? null : caller.UserId;
            slice.ChosenByEmployeeId = executive ? caller.EmployeeId : null;
            slice.Reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            slice.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PlanSlices.UpsertAsync(slice, token).ConfigureAwait(false);

            PlanFitScope scope = await ArchitectScopeAsync(planMission, token).ConfigureAwait(false);
            PlanFitReport report = await CheckAsync(scope, plan, token).ConfigureAwait(false);
            Summarize(report);
            SliceFit? fit = report.Slices.FirstOrDefault(s => s.Slice == sliceNumber);
            if (fit != null)
            {
                slice.FitResult = fit.Result;
                await _Database.PlanSlices.UpsertAsync(slice, token).ConfigureAwait(false);
            }

            return report;
        }

        /// <summary>
        /// What a plan that does not fit is sent back to its planner with: every finding, each naming the slice and the
        /// field.
        /// </summary>
        /// <param name="report">The report.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public static string RepairNote(PlanFitReport report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            StringBuilder text = new StringBuilder("The plan does not fit, so no slice was dispatched. Fix each finding and submit the whole plan again: "
                + "split a slice that is too large, or give it to an employee or tier whose envelope fits.");
            foreach (PlanSliceFinding finding in report.Findings) text.Append("\n- ").Append(finding.ToString());
            return text.ToString();
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Check the plan of a Plan stage before fan-out, store each slice with its fit, and record plan.fit. Null when the
        /// plan sets no slice field and no slice target was set, which dispatches as a v4 plan does.
        /// </summary>
        internal async Task<PlanFitReport?> CheckArchitectPlanAsync(Mission architect, ArchitectPlan plan, CancellationToken token)
        {
            PlanFitScope scope = await ArchitectScopeAsync(architect, token).ConfigureAwait(false);
            if (!plan.Missions.Any(PlanSliceRules.HasSliceFields) && scope.Overrides.Count == 0) return null;
            PlanFitReport report = await CheckAsync(scope, plan, token).ConfigureAwait(false);
            Summarize(report);
            PlanFitTelemetry.Checked(report.Result, report.Fits, "plan", report.Slices.Count);
            foreach (SliceFit fit in report.Slices)
            {
                scope.Overrides.TryGetValue(fit.Slice, out PlanSlice? existing);
                PlanSlice row = existing ?? new PlanSlice { PlanId = architect.Id, SliceNumber = fit.Slice };
                row.TenantId = architect.TenantId;
                row.Title = fit.Title;
                row.Duty = fit.Duty;
                row.EmployeeId = fit.EmployeeId;
                row.EmployeeName = fit.EmployeeName;
                row.CaptainTarget = fit.CaptainTarget;
                row.Tier = fit.Tier;
                row.Estimate = fit.Estimate;
                row.Verifier = fit.Verifier;
                row.FitResult = fit.Result;
                row.ChosenBy = fit.ChosenBy;
                row.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PlanSlices.UpsertAsync(row, token).ConfigureAwait(false);
            }

            return report;
        }

        /// <summary>
        /// The stored slices of a plan, by slice number.
        /// </summary>
        internal async Task<Dictionary<int, PlanSlice>> ReadSlicesAsync(string planId, CancellationToken token)
        {
            return (await _Database.PlanSlices.EnumerateByPlanAsync(planId, token).ConfigureAwait(false)).ToDictionary(s => s.SliceNumber);
        }

        /// <summary>
        /// Whether the plan of this Plan stage was already sent back by the fit check.
        /// </summary>
        internal async Task<bool> WasSentBackAsync(Mission architect, CancellationToken token)
        {
            List<ArmadaEvent> events = await _Database.Events.EnumerateByMissionAsync(architect.Id, 200, token).ConfigureAwait(false);
            foreach (ArmadaEvent recorded in events.Where(e => e.EventType == PlanFitEvent && !String.IsNullOrEmpty(e.Payload)))
            {
                PlanFitEventPayload? payload = JsonSerializer.Deserialize<PlanFitEventPayload>(recorded.Payload!, _Json);
                if (payload?.Outcome == SentBackOutcome) return true;
            }

            return false;
        }

        /// <summary>
        /// Put each slice's choices on the missions the fan-out writes for it: its build mission and the verifying stages
        /// after it.
        /// </summary>
        internal async Task ApplyToFanOutAsync(Mission architect, PlanFitReport report, ArchitectFanOutWork work, CancellationToken token)
        {
            SliceAssigner assigner = new SliceAssigner(_Database);
            foreach (SliceFit fit in report.Slices)
            {
                Mission? root = SliceRoot(work.Missions, architect.Id, fit.Slice);
                if (root == null) continue;
                if (await assigner.ApplyAsync(root, fit, token).ConfigureAwait(false)) work.Changed(root);
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { root.Id };
                List<Mission> pending = new List<Mission> { root };
                while (pending.Count > 0)
                {
                    Mission member = pending[0];
                    pending.RemoveAt(0);
                    foreach (Mission stage in work.Missions.Where(m => m.DependsOnMissionId == member.Id && m.ArchitectPlanIndex == null && seen.Add(m.Id)).ToList())
                    {
                        if (await assigner.ApplyVerifierAsync(stage, fit, token).ConfigureAwait(false)) work.Changed(stage);
                        pending.Add(stage);
                    }
                }
            }
        }

        /// <summary>
        /// Point each stored slice at the mission the fan-out wrote for it.
        /// </summary>
        internal Task RecordFanOutAsync(Mission architect, ArchitectFanOutWork work, CancellationToken token)
        {
            return RecordMissionsAsync(architect.Id, work.Missions.Where(m => m.ArchitectSourceMissionId == architect.Id && m.ArchitectPlanIndex.HasValue)
                .GroupBy(m => m.ArchitectPlanIndex!.Value + 1).ToDictionary(g => g.Key, g => g.First().Id), token);
        }

        /// <summary>
        /// Record plan.fit for a Plan stage's plan, with what happens next.
        /// </summary>
        internal async Task RecordEventAsync(Mission architect, PlanFitReport report, string outcome, CancellationToken token)
        {
            ArmadaEvent recorded = new ArmadaEvent(PlanFitEvent, (report.Fits ? "Plan fits: " : "Plan does not fit: ") + report.Summary)
            {
                TenantId = architect.TenantId,
                UserId = architect.UserId,
                EntityType = "mission",
                EntityId = architect.Id,
                MissionId = architect.Id,
                VoyageId = architect.VoyageId,
                VesselId = architect.VesselId,
                LineageId = architect.LineageId,
                Payload = JsonSerializer.Serialize(new PlanFitEventPayload
                {
                    PlanId = architect.Id, Fits = report.Fits, Result = report.Result, Slices = report.Slices.Count, Findings = report.Findings.Count, Outcome = outcome
                })
            };
            await _Database.Events.CreateAsync(recorded, token).ConfigureAwait(false);
            Action<ArmadaEvent>? callback = OnPlanFit;
            if (callback != null) callback(recorded);
        }

        /// <summary>
        /// A plan failed the fit check a second time: tell the executive that dispatched the work, when there is one. A
        /// person learns of it from the failed Plan stage.
        /// </summary>
        internal async Task<bool> EscalateAsync(Mission architect, PlanFitReport report, CancellationToken token)
        {
            Voyage? voyage = String.IsNullOrEmpty(architect.VoyageId) ? null : await _Database.Voyages.ReadAsync(architect.VoyageId, token).ConfigureAwait(false);
            string? executiveId = voyage?.RequestedByEmployeeId ?? architect.RequestedByEmployeeId;
            if (String.IsNullOrEmpty(executiveId)) return false;
            string body = "The plan of " + architect.Id + (voyage == null ? "" : " (voyage " + voyage.Title + ")") + " did not fit twice and was not dispatched. "
                + "Dispatch the work again in smaller pieces, or raise an employee's envelope with set_employee_envelope when it does the size reliably.\n" + RepairNote(report);
            EmployeeInboxItem item = new EmployeeInboxItem
            {
                TenantId = architect.TenantId ?? Constants.DefaultTenantId,
                EmployeeId = executiveId,
                Kind = InboxItemKindEnum.Escalation,
                SenderEmployeeId = architect.EmployeeId,
                SubjectId = architect.Id,
                LineageId = architect.LineageId,
                DedupeKey = "plan-fit:" + architect.Id,
                Body = body.Length > EmployeeInboxService.MaxBodyLength ? body.Substring(0, EmployeeInboxService.MaxBodyLength) : body
            };
            EmployeeInboxService? inbox = Inbox;
            Employee? executive = inbox == null ? null : await _Database.Employees.ReadAsync(executiveId, token).ConfigureAwait(false);
            if (inbox != null && executive != null && executive.Status != EmployeeStatusEnum.Retired)
            {
                // Through the inbox the escalation starts a turn of the executive and raises its notification.
                await inbox.FileAsync(executive, item, token).ConfigureAwait(false);
                return true;
            }

            await _Database.EmployeeInbox.TryCreateAsync(item, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Check a dispatch whose missions carry estimates or verifiers (a plan sent from a conversation, AG-6.15). Null
        /// when no mission carries one, which dispatches as before.
        /// </summary>
        internal async Task<PlanFitReport?> CheckDispatchAsync(AuthContext? caller, Vessel vessel, List<MissionDescription> missions, IReadOnlyDictionary<int, List<Employee>> stageEmployees, bool staged, CancellationToken token)
        {
            if (!missions.Any(m => m != null && (m.Estimate != null || !String.IsNullOrWhiteSpace(m.Verifier)))) return null;
            PlanFitScope scope = new PlanFitScope
            {
                TenantId = vessel.TenantId ?? EmployeeReferenceReader.TenantOf(caller),
                Vessel = vessel,
                ExecutiveId = CallerKinds.IsRun(caller) ? caller!.EmployeeId : null,
                OwnerUserId = caller?.UserId ?? vessel.UserId,
                AnyTenant = String.IsNullOrEmpty(vessel.TenantId),
                StageEmployees = stageEmployees
            };
            ArchitectPlan plan = PlanOf(missions);
            for (int i = 0; !staged && i < plan.Missions.Count; i++)
            {
                // Without a duty of its own, a single-stage mission has the duty the dispatch gives the employee it names.
                if (plan.Missions[i].Duty == null && missions[i].Employee != null && stageEmployees.TryGetValue(i + 1, out List<Employee>? named) && named[0].Duties.Count > 0)
                    plan.Missions[i].Duty = StageEmployeeResolver.DutyOfMission(missions[i].Employee!, named[0]).ToString();
            }

            PlanFitReport report = await CheckAsync(scope, plan, token).ConfigureAwait(false);
            Summarize(report);
            PlanFitTelemetry.Checked(report.Result, report.Fits, "voyage", report.Slices.Count);
            return report;
        }

        /// <summary>
        /// Store the slices of a voyage dispatched with slices, each with the mission that runs it.
        /// </summary>
        internal async Task RecordDispatchAsync(AuthContext? caller, Voyage voyage, PlanFitReport report, IReadOnlyDictionary<int, Mission> roots, CancellationToken token)
        {
            bool executive = CallerKinds.IsRun(caller);
            foreach (SliceFit fit in report.Slices)
            {
                roots.TryGetValue(fit.Slice - 1, out Mission? mission);
                await _Database.PlanSlices.UpsertAsync(new PlanSlice
                {
                    PlanId = voyage.Id,
                    SliceNumber = fit.Slice,
                    TenantId = voyage.TenantId,
                    Title = fit.Title,
                    Duty = fit.Duty,
                    EmployeeId = mission?.EmployeeId ?? fit.EmployeeId,
                    EmployeeName = mission?.EmployeeName ?? fit.EmployeeName,
                    CaptainTarget = fit.CaptainTarget,
                    Tier = fit.Tier,
                    Estimate = fit.Estimate,
                    Verifier = fit.Verifier,
                    FitResult = fit.Result,
                    ChosenBy = executive ? SliceChoiceSourceEnum.Executive : caller == null ? SliceChoiceSourceEnum.Default : SliceChoiceSourceEnum.Person,
                    ChosenByUserId = executive ? null : caller?.UserId,
                    ChosenByEmployeeId = executive ? caller!.EmployeeId : null,
                    MissionId = mission?.Id
                }, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Point each stored slice of a plan at the mission that runs it, after fan-out.
        /// </summary>
        internal async Task RecordMissionsAsync(string planId, IReadOnlyDictionary<int, string> missionsBySlice, CancellationToken token)
        {
            foreach (PlanSlice slice in await _Database.PlanSlices.EnumerateByPlanAsync(planId, token).ConfigureAwait(false))
            {
                if (!missionsBySlice.TryGetValue(slice.SliceNumber, out string? missionId) || slice.MissionId == missionId) continue;
                slice.MissionId = missionId;
                slice.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PlanSlices.UpsertAsync(slice, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// The validator's organization checks and the fit check of every slice.
        /// </summary>
        internal async Task<PlanFitReport> CheckAsync(PlanFitScope scope, ArchitectPlan plan, CancellationToken token)
        {
            PlanFitReport report = new PlanFitReport { PlanId = scope.PlanId, ContractVersion = plan.ContractVersion };
            report.Findings.AddRange(PlanSliceRules.Check(plan));
            // The captains the router would consider: active, of the tenant, and the owner's own or the tenant's.
            List<Captain> captains = scope.AnyTenant ? await _Database.Captains.EnumerateAsync(token).ConfigureAwait(false) : await _Database.Captains.EnumerateAsync(scope.TenantId, token).ConfigureAwait(false);
            captains = captains.Where(c => c.Active && (c.UserId == null || scope.OwnerUserId == null || c.UserId == scope.OwnerUserId)).ToList();
            await CaptainProfileTiers.ApplyAsync(_Database, captains, token).ConfigureAwait(false);
            Dictionary<string, ModelProfile?> profiles = new Dictionary<string, ModelProfile?>(StringComparer.Ordinal);
            Dictionary<string, List<EmployeeEnvelope>> envelopes = new Dictionary<string, List<EmployeeEnvelope>>(StringComparer.Ordinal);
            List<AuthorityItem>? scopeItems = String.IsNullOrEmpty(scope.ExecutiveId) ? null : await ChooseCaptainItemsAsync(scope.TenantId, scope.ExecutiveId!, token).ConfigureAwait(false);

            for (int i = 0; i < plan.Missions.Count; i++)
            {
                ArchitectPlanMission? planned = plan.Missions[i];
                if (planned == null) continue;
                int number = i + 1;
                DutyEnum duty = PlanSliceRules.DutyOf(planned.Duty) ?? DutyEnum.Build;
                CaptainTierEnum? tier = PlanSliceRules.TierOf(planned.Tier, out _);
                CaptainTarget? target = ValidTarget(planned.CaptainTarget);
                string? employeeRef = String.IsNullOrWhiteSpace(planned.Employee) ? null : planned.Employee.Trim();
                SliceChoiceSourceEnum chosenBy = employeeRef != null || target != null || tier.HasValue ? SliceChoiceSourceEnum.Planner : SliceChoiceSourceEnum.Default;
                if (scope.Overrides.TryGetValue(number, out PlanSlice? chosen) && (chosen.ChosenBy == SliceChoiceSourceEnum.Person || chosen.ChosenBy == SliceChoiceSourceEnum.Executive))
                {
                    employeeRef = chosen.EmployeeId ?? employeeRef;
                    target = chosen.CaptainTarget ?? target;
                    tier = chosen.Tier ?? tier;
                    chosenBy = chosen.ChosenBy;
                }

                SliceFit fit = new SliceFit
                {
                    Slice = number, Title = planned.Title, Duty = duty, ChosenBy = chosenBy, CaptainTarget = target, Tier = tier,
                    Estimate = planned.Estimate, Verifier = String.IsNullOrWhiteSpace(planned.Verifier) ? null : planned.Verifier.Trim()
                };

                Employee? employee = null;
                List<Employee> considered = new List<Employee>();
                if (employeeRef == null)
                {
                    considered = await ConsideredAsync(scope, number, duty, token).ConfigureAwait(false);
                    employee = considered.FirstOrDefault();
                }
                else
                {
                    employee = await ReadNamedAsync(scope, employeeRef, token).ConfigureAwait(false);
                    // A built-in name stands for its duty even where the tenant has no such employee, as it does for a stage.
                    bool builtInName = employee == null && (DutyResolver.OfName(employeeRef) == duty || Armada.Core.Database.LegacyPersonaDuties.Matches(DutyCatalog.For(duty).BuiltInEmployeeName, employeeRef)) && duty != DutyEnum.General;
                    if ((employee == null && !builtInName) || employee?.Status == EmployeeStatusEnum.Retired)
                        report.Findings.Add(PlanSliceRules.Finding(number, "employee", PlanSliceFindingCodeEnum.UnknownEmployee,
                            "\"" + employeeRef + "\" is " + (employee == null ? "not an employee of this organization" : "retired") + "; name one of the employees listed for the plan, or leave employee out"));
                    else if (employee != null && !employee.Duties.Contains(duty))
                        report.Findings.Add(PlanSliceRules.Finding(number, "employee", PlanSliceFindingCodeEnum.EmployeeLacksDuty,
                            employee.Name + " does not hold the " + duty + " duty; it holds " + (employee.Duties.Count == 0 ? "none" : String.Join(", ", employee.Duties)) + ". Name an employee that holds it, or change the duty"));
                    if (employee != null && employee.Status == EmployeeStatusEnum.Retired) employee = null;
                    if (employee != null) considered.Add(employee);
                }

                // AG-6.4: without a tier or a captain, the slice goes to the lowest tier whose envelope fits it.
                EmployeeEnvelope? envelope = null;
                await ReadEnvelopesAsync(scope, considered, envelopes, token).ConfigureAwait(false);
                if (target == null && !tier.HasValue)
                {
                    List<Employee> free = considered.Where(e => e == employee || !Armada.Core.Services.Routing.VerifierIndependence.IsEmployee(e, fit.Verifier)).ToList();
                    CheapestTierChoice cheapest = CheapestTierChooser.Choose(planned.Estimate, duty, free, envelopes);
                    fit.EmployeeFromEnvelope = cheapest.Employee != employee;
                    fit.TierFromEnvelope = cheapest.Tier.HasValue;
                    employee = cheapest.Employee;
                    envelope = cheapest.Envelope;
                    tier = cheapest.Tier;
                    fit.Tier = tier;
                }
                else if (employee != null)
                {
                    envelope = EnvelopeScopes.Choose(envelopes[employee.Id], duty, tier, target);
                }

                fit.EmployeeNamed = employeeRef != null;
                fit.EmployeeId = employee?.Id;
                fit.EmployeeName = employee?.Name ?? employeeRef;
                await CheckVerifierAsync(scope, number, fit, report, token).ConfigureAwait(false);
                // The planner chooses inside the executive's scope. A person may choose anything, and the authority gate
                // judged an executive's own choice.
                if (scopeItems != null && !fit.TierFromEnvelope && chosenBy == SliceChoiceSourceEnum.Planner && (target != null || tier.HasValue))
                {
                    List<AuthorityDemand> demands = await new AuthorityNeedsReader(_Database).CaptainDemandsAsync(target, tier, scope.TenantId, token).ConfigureAwait(false);
                    if (demands.Any(demand => !scopeItems.Any(item => AuthorityKindCatalog.Reaches(item.Scopes, demand))))
                        report.Findings.Add(PlanSliceRules.Finding(number, target != null ? "captainTarget" : "tier", PlanSliceFindingCodeEnum.CaptainOutOfScope,
                            Describe(target, tier) + " is outside the captains the dispatching executive may choose; leave it out, or name one inside its ChooseCaptain scope"));
                }

                List<SliceFitCandidate> candidates = await CandidatesAsync(captains, duty, target, tier, profiles, token).ConfigureAwait(false);
                SliceFitChecker.Check(new SliceFitInput
                {
                    Estimate = planned.Estimate,
                    EmployeeEnvelope = envelope,
                    VesselEnvelope = scope.Vessel?.WorkerEnvelope,
                    MissionEnvelope = planned.WorkerEnvelope,
                    Candidates = candidates,
                    CandidateNote = target != null ? "No captain matches the captain target " + target.Describe() + (tier.HasValue ? " at " + tier.Value + " or above" : "") + " for the " + duty + " duty."
                        : fit.TierFromEnvelope ? "The slice needs a " + tier!.Value + " or higher captain for " + (fit.EmployeeName ?? "its employee") + ", and none may take the " + duty + " duty. Split it until a lower tier fits it."
                        : tier.HasValue ? "No " + tier.Value + " or higher captain may take the " + duty + " duty."
                        : "No captain may take the " + duty + " duty."
                }, fit);
                if (fit.Result == SliceFitResultEnum.TooLarge)
                    report.Findings.Add(PlanSliceRules.Finding(number, "estimate", PlanSliceFindingCodeEnum.TooLarge,
                        "too large for " + (fit.EmployeeName ?? "its employee") + (tier.HasValue && !fit.TierFromEnvelope ? " on " + tier.Value + " captains" : "") + ": " + String.Join(" ", fit.Reasons)));
                else if (fit.Result == SliceFitResultEnum.NoCandidate)
                    report.Findings.Add(PlanSliceRules.Finding(number, target != null ? "captainTarget" : tier.HasValue && !fit.TierFromEnvelope ? "tier" : "estimate", PlanSliceFindingCodeEnum.NoCandidate,
                        String.Join(" ", fit.Reasons)));
                report.Slices.Add(fit);
                report.Result = SliceFitChecker.Worst(report.Result, fit.Result);
            }

            report.Fits = report.Findings.Count == 0;
            if (report.Findings.Count > PlanFitReport.MaxFindings) report.Findings.RemoveRange(PlanFitReport.MaxFindings, report.Findings.Count - PlanFitReport.MaxFindings);
            return report;
        }

        #endregion

        #region Private-Methods

        private async Task RouteSlicesAsync(PlanFitScope scope, ArchitectPlan plan, CancellationToken token)
        {
            foreach (ArchitectPlanMission slice in plan.Missions.Where(m => String.IsNullOrWhiteSpace(m.Duty) && String.IsNullOrWhiteSpace(m.Employee) && String.IsNullOrWhiteSpace(m.Verifier)))
            {
                Armada.Core.Services.Routing.DispatchRoute route = await Router!.DecideAsync(new Armada.Core.Services.Routing.DispatchRoutingRequest
                {
                    TenantId = scope.TenantId, UserId = scope.OwnerUserId, DispatchingEmployeeId = scope.ExecutiveId, Title = slice.Title, Description = slice.Description, OwnedPaths = slice.OwnedPaths
                }, token).ConfigureAwait(false);
                if (route.Duty.HasValue) slice.Duty = route.Duty.Value.ToString();
            }
        }

        // An employee as the stage resolver will see it: another person's private one is not there.
        private async Task<Employee?> ReadNamedAsync(PlanFitScope scope, string reference, CancellationToken token)
        {
            Employee? employee = await _Employees.ReadAsync(scope.TenantId, reference, token).ConfigureAwait(false);
            return employee != null && EmployeeScopeLookup.Visible(employee, scope.OwnerUserId) ? employee : null;
        }

        // Who could do a slice that names nobody, the one the work would go to first.
        private async Task<List<Employee>> ConsideredAsync(PlanFitScope scope, int number, DutyEnum duty, CancellationToken token)
        {
            if (scope.StageEmployees != null) return scope.StageEmployees.TryGetValue(number, out List<Employee>? staged) ? staged.ToList() : new List<Employee>();
            if (duty == DutyEnum.Build && scope.BuildEmployees != null) return scope.BuildEmployees.ToList();
            StageEmployeeResolution resolution;
            try { resolution = await _Resolver.ResolveAsync(new StageEmployeeRequest { TenantId = scope.TenantId, UserId = scope.OwnerUserId, Duty = duty, DispatchingEmployeeId = scope.ExecutiveId }, token).ConfigureAwait(false); }
            catch (NoEmployeeForDutyException) { return new List<Employee>(); }
            return resolution.Employee == null ? new List<Employee>()
                : await _Resolver.EnumerateConsideredAsync(scope.TenantId, scope.OwnerUserId, scope.ExecutiveId, duty, resolution.Employee, token).ConfigureAwait(false);
        }

        private async Task ReadEnvelopesAsync(PlanFitScope scope, List<Employee> employees, Dictionary<string, List<EmployeeEnvelope>> envelopes, CancellationToken token)
        {
            foreach (Employee employee in employees)
            {
                if (envelopes.ContainsKey(employee.Id)) continue;
                envelopes[employee.Id] = await _Database.EmployeeEnvelopes.EnumerateByEmployeeAsync(employee.TenantId ?? scope.TenantId, employee.Id, token).ConfigureAwait(false);
            }
        }

        private static Mission? SliceRoot(List<Mission> missions, string architectId, int slice)
        {
            return missions.FirstOrDefault(m => m.ArchitectSourceMissionId == architectId && m.ArchitectPlanIndex == slice - 1);
        }

        private async Task CheckVerifierAsync(PlanFitScope scope, int number, SliceFit fit, PlanFitReport report, CancellationToken token)
        {
            if (fit.Verifier == null) return;
            Employee? verifier = await ReadNamedAsync(scope, fit.Verifier, token).ConfigureAwait(false);
            DutyEnum named = DutyResolver.OfName(fit.Verifier);
            if (verifier == null && DutyCatalog.For(named).Verifies) return;
            if (verifier == null || verifier.Status == EmployeeStatusEnum.Retired)
            {
                report.Findings.Add(PlanSliceRules.Finding(number, "verifier", PlanSliceFindingCodeEnum.UnknownVerifier,
                    "\"" + fit.Verifier + "\" is " + (verifier == null ? "not an employee of this organization" : "retired") + "; name another employee to verify the slice"));
                return;
            }

            if (!verifier.Duties.Any(d => DutyCatalog.For(d).Verifies))
            {
                report.Findings.Add(PlanSliceRules.Finding(number, "verifier", PlanSliceFindingCodeEnum.EmployeeLacksDuty,
                    verifier.Name + " holds no duty that verifies work (" + String.Join(", ", DutyCatalog.Rows.Where(r => r.Verifies).Select(r => r.Duty)) + "); name an employee that does"));
                return;
            }

            bool sameName = report.Findings.Any(f => f.Slice == number && f.Code == PlanSliceFindingCodeEnum.VerifierIsBuilder);
            if (!sameName && Armada.Core.Services.Routing.VerifierIndependence.IsSameEmployee(fit.EmployeeId, verifier.Id))
                report.Findings.Add(PlanSliceRules.Finding(number, "verifier", PlanSliceFindingCodeEnum.VerifierIsBuilder,
                    Armada.Core.Services.Routing.VerifierIndependence.SliceFinding(verifier.Name, verifier.Name)!));
        }

        private async Task<List<SliceFitCandidate>> CandidatesAsync(List<Captain> captains, DutyEnum duty, CaptainTarget? target, CaptainTierEnum? tier, Dictionary<string, ModelProfile?> profiles, CancellationToken token)
        {
            IEnumerable<Captain> pool = captains.Where(c => c.AllowedDuties.Count == 0 || c.AllowedDuties.Contains(duty));
            if (target != null) pool = CaptainTargetResolver.Candidates(target, pool);
            if (tier.HasValue) pool = pool.Where(c => CaptainTierSelector.CanHandle(c, tier.Value));
            List<SliceFitCandidate> candidates = new List<SliceFitCandidate>();
            foreach (Captain captain in pool)
            {
                ModelProfile? profile = null;
                if (!String.IsNullOrEmpty(captain.ModelProfileId) && !profiles.TryGetValue(captain.ModelProfileId, out profile))
                {
                    profile = await _Database.ModelProfiles.ReadAsync(captain.ModelProfileId, token).ConfigureAwait(false);
                    profiles[captain.ModelProfileId] = profile;
                }

                candidates.Add(new SliceFitCandidate { Captain = captain, Profile = profile });
            }

            return candidates;
        }

        private async Task<List<AuthorityItem>> ChooseCaptainItemsAsync(string tenantId, string employeeId, CancellationToken token)
        {
            return (await _Database.AuthorityItems.EnumerateHeldAsync(tenantId, employeeId, token).ConfigureAwait(false))
                .Where(i => i.Kind == AuthorityKindEnum.ChooseCaptain && i.State == AuthorityItemStateEnum.Active).ToList();
        }

        private async Task<PlanFitScope> ArchitectScopeAsync(Mission architect, CancellationToken token)
        {
            string tenantId = architect.TenantId ?? Constants.DefaultTenantId;
            PlanFitScope scope = new PlanFitScope { TenantId = tenantId, AnyTenant = String.IsNullOrEmpty(architect.TenantId), OwnerUserId = architect.UserId, PlanId = architect.Id };
            if (!String.IsNullOrEmpty(architect.VesselId)) scope.Vessel = await _Database.Vessels.ReadAsync(architect.VesselId, token).ConfigureAwait(false);
            Voyage? voyage = String.IsNullOrEmpty(architect.VoyageId) ? null : await _Database.Voyages.ReadAsync(architect.VoyageId, token).ConfigureAwait(false);
            scope.ExecutiveId = voyage?.RequestedByEmployeeId ?? architect.RequestedByEmployeeId;
            scope.Overrides = (await ReadSlicesAsync(architect.Id, token).ConfigureAwait(false))
                .Where(p => p.Value.ChosenBy == SliceChoiceSourceEnum.Person || p.Value.ChosenBy == SliceChoiceSourceEnum.Executive)
                .ToDictionary(p => p.Key, p => p.Value);
            if (voyage != null)
            {
                Mission? build = (await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false))
                    .FirstOrDefault(m => m.DependsOnMissionId == architect.Id && DutyResolver.Of(m) == DutyEnum.Build);
                if (build != null) scope.BuildEmployees = new List<Employee>();
                Employee? builder = String.IsNullOrEmpty(build?.EmployeeId) ? null : await _Database.Employees.ReadAsync(tenantId, build!.EmployeeId!, token).ConfigureAwait(false);
                if (builder != null)
                {
                    Pipeline? pipeline = String.IsNullOrEmpty(voyage.PipelineId) ? null : await _Database.Pipelines.ReadAsync(voyage.PipelineId, token).ConfigureAwait(false);
                    bool namedByStage = pipeline != null && pipeline.Stages.Any(s => s.EmployeeId == builder.Id || LegacyPersonaDuties.Find(s.EmployeeName, new[] { builder }) != null);
                    scope.BuildEmployees = namedByStage ? new List<Employee> { builder }
                        : await _Resolver.EnumerateConsideredAsync(tenantId, architect.UserId, scope.ExecutiveId, DutyEnum.Build, builder, token).ConfigureAwait(false);
                }
            }

            return scope;
        }

        private async Task<Mission> ReadPlanMissionAsync(AuthContext caller, string planId, CancellationToken token)
        {
            string id = (planId ?? "").Trim();
            Mission? mission = id.Length == 0 ? null : await _Database.Missions.ReadAsync(EmployeeReferenceReader.TenantOf(caller), id, token).ConfigureAwait(false);
            bool visible = mission != null && (caller.IsAdmin || caller.IsTenantAdmin || !String.IsNullOrEmpty(caller.EmployeeId)
                || String.IsNullOrEmpty(mission.UserId) || String.Equals(mission.UserId, caller.UserId, StringComparison.Ordinal));
            if (mission == null || !visible)
                throw new KeyNotFoundException("Plan not found: " + planId + ". A plan is named by its Plan stage mission (msn_ prefix).");
            if (DutyResolver.Of(mission) != DutyEnum.Plan)
                throw new ArgumentException("Mission " + mission.Id + " is not a Plan stage. A plan is named by its Plan stage mission.");
            return mission;
        }

        private ArchitectPlan RequirePlan(Mission planMission)
        {
            return ReadPlan(planMission) ?? throw new InvalidOperationException("Plan " + planMission.Id + " has no plan yet. Wait for its Plan stage to submit one.");
        }

        private ArchitectPlan? ReadPlan(Mission planMission)
        {
            ArchitectPlanParseResult parsed = ArchitectPlanParser.Parse(StageSubmissionText.EffectiveOutput(planMission), _MaxHierarchyDepth);
            return parsed.Status == ArchitectPlanParseStatusEnum.Parsed ? parsed.Plan : null;
        }

        private void AddContractErrors(ArchitectPlan plan, PlanFitReport report)
        {
            string json = JsonSerializer.Serialize(plan);
            ArchitectPlanParseResult parsed = ArchitectPlanParser.Parse("```" + ArchitectPlanParser.FenceInfo + "\n" + json + "\n```", _MaxHierarchyDepth);
            if (parsed.Status == ArchitectPlanParseStatusEnum.Parsed) return;
            HashSet<string> known = new HashSet<string>(report.Findings.Select(f => f.ToString()), StringComparer.Ordinal);
            foreach (string error in parsed.Errors.Count > 0 ? parsed.Errors : new List<string> { parsed.Error ?? "The plan does not validate." })
            {
                if (known.Contains(error)) continue;
                report.ContractErrors.Add(error);
            }

            if (report.ContractErrors.Count > PlanFitReport.MaxFindings) report.ContractErrors.RemoveRange(PlanFitReport.MaxFindings, report.ContractErrors.Count - PlanFitReport.MaxFindings);
            if (report.ContractErrors.Count > 0) report.Fits = false;
        }

        private static void Summarize(PlanFitReport report)
        {
            int fits = report.Slices.Count(s => s.Result == SliceFitResultEnum.Fits);
            int large = report.Slices.Count(s => s.Result == SliceFitResultEnum.TooLarge);
            int none = report.Slices.Count(s => s.Result == SliceFitResultEnum.NoCandidate);
            int unknown = report.Slices.Count(s => s.Result == SliceFitResultEnum.Unknown);
            List<string> parts = new List<string> { fits + " of " + report.Slices.Count + " slice(s) fit" };
            if (large > 0) parts.Add(large + " too large");
            if (none > 0) parts.Add(none + " with no captain");
            if (unknown > 0) parts.Add(unknown + " not checked");
            int findings = report.Findings.Count + report.ContractErrors.Count;
            if (findings > 0) parts.Add(findings + " finding(s)");
            report.Summary = String.Join(", ", parts) + ".";
        }

        private static ArchitectPlan PlanOf(List<MissionDescription> missions)
        {
            ArchitectPlan plan = new ArchitectPlan { ContractVersion = PlanSliceRules.SliceFieldsVersion };
            foreach (MissionDescription md in missions)
            {
                plan.Missions.Add(new ArchitectPlanMission
                {
                    Title = md?.Title,
                    Description = md?.Description,
                    Duty = md?.Duty?.ToString(),
                    Employee = md?.Employee,
                    CaptainTarget = md?.CaptainTarget ?? (String.IsNullOrWhiteSpace(md?.RequestedCaptainId) ? null : new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = md!.RequestedCaptainId }),
                    Tier = md?.Tier?.ToString(),
                    Estimate = md?.Estimate,
                    Verifier = md?.Verifier
                });
            }

            return plan;
        }

        private static CaptainTarget? ValidTarget(CaptainTarget? target)
        {
            if (target == null) return null;
            try
            {
                target.Validate();
                return target;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static string Describe(CaptainTarget? target, CaptainTierEnum? tier)
        {
            if (target != null) return target.Describe() + (tier.HasValue ? " at " + tier.Value : "");
            return tier.HasValue ? tier.Value + " captains" : "any captain";
        }

        #endregion
    }
}
