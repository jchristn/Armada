namespace Armada.Core.Services.Hiring
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;
    using Armada.Core.Services.Remote;

    /// <summary>
    /// Hiring (AG-3.1). A person hires as with create_employee, and may grant the hire authority as with a grant. An employee
    /// that holds Hire hires under itself or an employee below it: the hire's authority is what was asked, cut down to what
    /// the hirer may pass on; the tree depth and span guards refuse a hire, and the headcount and hire rate guards turn it
    /// into a hire request, a proposal of tool hire_employee that a person approves, edits or denies. Revision 1 records the
    /// hirer and an origin the server derives: PersonDirected, with the message, when a person's message started the turn,
    /// and SelfInitiated otherwise. Thread safe.
    /// </summary>
    public sealed class HiringService : IRemoteHire
    {
        #region Public-Members

        /// <summary>
        /// The tool that hires, and the tool name of a hire request.
        /// </summary>
        public const string Tool = "hire_employee";

        /// <summary>
        /// Event type recorded for every hire.
        /// </summary>
        public const string HiredEvent = "employee.hired";

        /// <summary>
        /// Prefix of the prompt template that holds a hire's own instructions; the employee id follows.
        /// </summary>
        public const string InstructionsTemplatePrefix = "employee.hire.";

        /// <summary>
        /// Called with the event of each hire, after it is stored. Set it to broadcast the event.
        /// </summary>
        public Action<ArmadaEvent>? OnHired { get; set; } = null;

        /// <summary>
        /// Files a hire request in the conversation the hirer works in, so that it shows there as well as in Needs You. When
        /// null, the request is stored without a conversation.
        /// </summary>
        public ConversationService? Conversations { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _NoEmployee = "This run works for no employee.";
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly AuthorityGrantService _Grants;
        private readonly AuthorityDelegation _Delegation;
        private readonly LoopGuard _Guard;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service.</param>
        /// <param name="grants">Authority grants.</param>
        /// <param name="guard">The loop guard, which owns the hire guards.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public HiringService(DatabaseDriver database, EmployeeService employees, AuthorityGrantService grants, LoopGuard guard)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Grants = grants ?? throw new ArgumentNullException(nameof(grants));
            _Guard = guard ?? throw new ArgumentNullException(nameof(guard));
            _Delegation = new AuthorityDelegation(database, grants.Authority, grants);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Everything a hire would do, without doing it: the employee, the authority asked and what it is cut down to, the
        /// guards with their counts, and whether the hire would be made, become a hire request, or be refused.
        /// </summary>
        /// <param name="caller">A person, or the run of an employee.</param>
        /// <param name="request">The hire.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview, or why the hire cannot be made at all.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<AuthorityResult<HirePreview>> PreviewAsync(AuthContext caller, HireRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            HirePlan plan = await PlanAsync(caller, request, token).ConfigureAwait(false);
            if (plan.Failure != null) return AuthorityResult<HirePreview>.Fail(plan.Failure.Status, plan.Failure.Message, plan.Failure.Code);
            HirePreview preview = new HirePreview
            {
                Outcome = plan.Trip == null ? HireOutcomeEnum.Hired : plan.Trip.Action == GuardActionEnum.Refuse ? HireOutcomeEnum.Refused : HireOutcomeEnum.Requested,
                Message = plan.Trip?.Detail,
                Code = plan.Trip == null ? null : plan.Trip.Action == GuardActionEnum.Refuse ? "GuardTripped" : null,
                Guard = plan.Trip?.Guard,
                Employee = plan.Employee,
                TemplateId = plan.Template?.Id,
                Origin = plan.Note?.Origin ?? Origin(caller),
                HirerEmployeeId = plan.Hirer?.Id,
                Authority = plan.Lines,
                Guards = plan.Guards
            };
            foreach (HireAuthorityLine line in preview.Authority.Where(l => l.Granted != null)) line.Granted!.Id = "";
            return AuthorityResult<HirePreview>.Success(preview);
        }

        /// <summary>
        /// Hire. A refused guard throws; a guard that asks a person files a hire request and returns it.
        /// </summary>
        /// <param name="caller">A person, or the run of an employee.</param>
        /// <param name="request">The hire.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The hire or the request, or why the hire cannot be made.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="GuardTrippedException">Thrown when the tree depth or span guard refuses the hire.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        /// <exception cref="TenantLimitExceededException">Thrown when the tenant has as many employees as it may.</exception>
        public Task<AuthorityResult<HireResult>> HireAsync(AuthContext caller, HireRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            return HireAsync(caller, request, null, token);
        }

        /// <summary>
        /// Hire a remote employee (AG-4.13): an agent outside Armada, already checked, whose runtime kind is Remote. Its manager, when
        /// it has one, must pass the tree's Span and TreeDepth guards as any hire and move does.
        /// </summary>
        /// <param name="caller">Who hires it. Its authority was decided before.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result; TreeRefused when a guard refuses the manager.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EmployeeWriteResult> CreateAsync(AuthContext caller, Employee employee, string? reason, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(employee);
            string tenantId = String.IsNullOrEmpty(employee.TenantId) ? TenantOf(caller) : employee.TenantId;
            EmployeeWriteResult? refused = await TreeRefusalAsync(caller, tenantId, employee.ParentEmployeeId, token).ConfigureAwait(false);
            if (refused != null) return refused;
            EmployeeWriteResult written = await _Employees.CreateAsync(caller, employee, new EmployeeChangeNote { Reason = reason }, null, token, EmployeeRuntimeKindEnum.Remote).ConfigureAwait(false);
            if (written.Status == EmployeeWriteStatusEnum.Ok && written.Employee != null && !String.IsNullOrEmpty(written.Employee.ParentEmployeeId))
                await RecordHiredAsync(caller, new HirePlan(), written.Employee, token).ConfigureAwait(false);
            return written;
        }

        /// <summary>
        /// Place an announced remote employee under a manager, or under its owner, with its duties (AG-4.14). The manager must
        /// pass the tree's Span and TreeDepth guards.
        /// </summary>
        /// <param name="caller">Who accepts it. Its authority was decided before.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="parentEmployeeId">Its manager, or null.</param>
        /// <param name="duties">Its duties, or null to keep them.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result; TreeRefused when a guard refuses the manager.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EmployeeWriteResult> PlaceAsync(AuthContext caller, Employee employee, string? parentEmployeeId, List<DutyEnum>? duties, string? reason, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(employee);
            string? managerId = String.IsNullOrWhiteSpace(parentEmployeeId) ? null : parentEmployeeId.Trim();
            string tenantId = String.IsNullOrEmpty(employee.TenantId) ? TenantOf(caller) : employee.TenantId;
            EmployeeWriteResult? refused = await TreeRefusalAsync(caller, tenantId, managerId, token).ConfigureAwait(false);
            if (refused != null) return refused;
            AuthContext owner = new AuthContext
            {
                IsAuthenticated = true, TenantId = tenantId, UserId = caller.UserId ?? employee.OwnerUserId, IsTenantAdmin = true, AuthMethod = "remote-hire"
            };
            EmployeeUpdateRequest update = new EmployeeUpdateRequest { Reason = reason, Duties = duties };
            if (managerId != null)
            {
                update.ParentEmployeeId = managerId;
                update.ParentEmployeeIdPresent = true;
            }

            EmployeeWriteResult written = await _Employees.UpdateAsync(owner, employee.Id, update, update, token).ConfigureAwait(false);
            if (written.Status == EmployeeWriteStatusEnum.Ok && written.Employee != null) await RecordHiredAsync(caller, new HirePlan(), written.Employee, token).ConfigureAwait(false);
            return written;
        }

        /// <summary>
        /// One page of the hire requests the caller may see, newest first: every one for a tenant admin, otherwise the ones
        /// the caller may decide on.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<HireRequestRecord>> EnumerateRequestsAsync(AuthContext caller, HireRequestEnumerateRequest query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            string tenantId = TenantOf(caller);
            query.BindTo(tenantId, query.EmployeeId, query.Status);
            ProposalQuery proposals = new ProposalQuery
            {
                TenantId = tenantId, ToolName = Tool, EmployeeId = String.IsNullOrEmpty(query.EmployeeId) ? null : query.EmployeeId, Status = query.Status,
                ApproverUserId = caller.UserId, ApproverIsAdmin = caller.IsAdmin || caller.IsTenantAdmin, Order = query.Order,
                MaxResults = query.MaxResults, Skip = query.Skip, ContinuationToken = query.ContinuationToken
            };
            EnumerationResult<Proposal> page = await _Database.Proposals.EnumerateAsync(proposals, token).ConfigureAwait(false);
            List<HireRequestRecord> records = new List<HireRequestRecord>();
            foreach (Proposal proposal in page.Objects) records.Add(await ToRecordAsync(proposal, token).ConfigureAwait(false));
            return EnumerationResult<HireRequestRecord>.Create(query, records, page.TotalRecords);
        }

        /// <summary>
        /// One hire request of the caller's tenant.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="id">Proposal id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The request, or null when there is none of that id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<HireRequestRecord?> ReadRequestAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Proposal? proposal = await ReadProposalAsync(caller, id, token).ConfigureAwait(false);
            return proposal == null ? null : await ToRecordAsync(proposal, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The pending hire request behind an id, ready for a person to decide on, with the hire changed when the person edited
        /// it. The change is stored before the request is approved, so the approval runs what the person saw.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="id">Proposal id.</param>
        /// <param name="edited">The hire as the person changed it, or null to keep it.</param>
        /// <param name="argumentsBasis">The ArgumentsBasis of the request as the person read it, or null. When the request asks for
        /// another hire by now, the result is a conflict with the code ProposalChanged and nothing is stored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The proposal, or why not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<AuthorityResult<Proposal>> PrepareDecisionAsync(AuthContext caller, string? id, HireRequest? edited, string? argumentsBasis = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Proposal? proposal = await ReadProposalAsync(caller, id, token).ConfigureAwait(false);
            if (proposal == null) return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.NotFound, "Hire request not found: " + id + ".");
            if (proposal.Status != ProposalStatusEnum.Pending) return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.Conflict, "Hire request " + proposal.Id + " was answered already: " + proposal.Status + ".");
            if (!String.IsNullOrWhiteSpace(argumentsBasis) && !String.Equals(argumentsBasis.Trim(), proposal.ArgumentsBasis, StringComparison.OrdinalIgnoreCase))
                return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.Conflict, "This hire request changed after you read it, so nothing ran. Read it again, and approve or deny the hire it asks for now.", "ProposalChanged");
            if (edited == null) return AuthorityResult<Proposal>.Success(proposal);
            CollectionBounds.Validate(edited);
            if (String.IsNullOrWhiteSpace(edited.Name)) return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.Invalid, "Name is required.");
            if (!await _Database.Proposals.TryEditAsync(proposal.TenantId!, proposal.Id, ArgumentsOf(edited), Summary(edited), token).ConfigureAwait(false))
                return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.Conflict, "Hire request " + proposal.Id + " was answered while it was edited.");
            // The stored copy is what an approval runs, so its basis is the one the approval checks.
            Proposal? stored = await ReadProposalAsync(caller, proposal.Id, token).ConfigureAwait(false);
            if (stored == null) return AuthorityResult<Proposal>.Fail(EmployeeWriteStatusEnum.NotFound, "Hire request not found: " + id + ".");
            return AuthorityResult<Proposal>.Success(stored);
        }

        /// <summary>
        /// The hire a hire request asks for.
        /// </summary>
        /// <param name="proposal">Proposal.</param>
        /// <returns>The hire, or null when the proposal is not a hire request or its arguments cannot be read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when proposal is null.</exception>
        public static HireRequest? ReadRequest(Proposal proposal)
        {
            ArgumentNullException.ThrowIfNull(proposal);
            if (!String.Equals(proposal.ToolName, Tool, StringComparison.Ordinal)) return null;
            try
            {
                return JsonSerializer.Deserialize<HireRequest>(proposal.ArgumentsText, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// The tool arguments of a hire: camel case, as hire_employee takes them.
        /// </summary>
        /// <param name="request">The hire.</param>
        /// <returns>JSON object text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        public static string ArgumentsOf(HireRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            return JsonSerializer.Serialize(request, _Json);
        }

        #endregion

        #region Private-Methods

        // The hire itself. A manifest passes its note, so revision 1 says which apply it came from.
        internal async Task<AuthorityResult<HireResult>> HireAsync(AuthContext caller, HireRequest request, EmployeeChangeNote? manifest, CancellationToken token)
        {
            using IDisposable held = await _Guard.Acts.AcquireAsync("hire:" + TenantOf(caller), token).ConfigureAwait(false);
            HirePlan plan = await PlanAsync(caller, request, token).ConfigureAwait(false);
            if (manifest != null && plan.Note != null)
            {
                plan.Note.Origin = EmployeeRevisionOriginEnum.Manifest;
                plan.Note.Evidence.AddRange(manifest.Evidence ?? new List<string>());
            }

            bool byEmployee = plan.Hirer != null;
            if (plan.Failure != null)
            {
                HiringTelemetry.Hired(byEmployee, HireOutcomeEnum.Refused);
                return AuthorityResult<HireResult>.Fail(plan.Failure.Status, plan.Failure.Message, plan.Failure.Code);
            }

            if (plan.Trip != null)
            {
                await _Guard.RecordAsync(plan.Trip, token).ConfigureAwait(false);
                if (plan.Trip.Action == GuardActionEnum.Refuse)
                {
                    HiringTelemetry.Hired(true, HireOutcomeEnum.Refused);
                    throw new GuardTrippedException(plan.Trip);
                }

                Proposal filed = await FileRequestAsync(caller, plan, token).ConfigureAwait(false);
                HiringTelemetry.Hired(true, HireOutcomeEnum.Requested);
                AgentActScope.Proposed(filed.Id);
                return AuthorityResult<HireResult>.Success(new HireResult
                {
                    Outcome = HireOutcomeEnum.Requested, HireRequestId = filed.Id, Guard = plan.Trip.Guard, Message = plan.Trip.Detail + " Filed as hire request " + filed.Id + "."
                });
            }

            PromptTemplate? instructions = await StoreInstructionsAsync(caller, plan, token).ConfigureAwait(false);
            List<AuthorityItem> items = plan.Lines.Where(l => l.Granted != null).Select(l => l.Granted!).ToList();
            EmployeeWriteResult written;
            try
            {
                written = plan.Note == null
                    ? await _Employees.CreateAsync(caller, plan.Employee, new EmployeeChangeNote { Reason = request.Reason }, items.Count > 0 ? items : null, token).ConfigureAwait(false)
                    : await _Employees.CreateHireAsync(caller, plan.Employee, plan.Note, items, token).ConfigureAwait(false);
            }
            catch
            {
                if (instructions != null) await _Database.PromptTemplates.DeleteAsync(instructions.Id, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            if (written.Status != EmployeeWriteStatusEnum.Ok)
            {
                if (instructions != null) await _Database.PromptTemplates.DeleteAsync(instructions.Id, CancellationToken.None).ConfigureAwait(false);
                HiringTelemetry.Hired(byEmployee, HireOutcomeEnum.Refused);
                return AuthorityResult<HireResult>.Fail(written.Status, written.Message);
            }

            // A person's grant gives the hire an office through EmployeeService; a hire by an employee never has one.
            Employee hired = written.Employee!;
            foreach (AuthorityItem item in items)
            {
                if (plan.Hirer == null) await _Grants.RecordGrantAsync(caller, hired, item, token).ConfigureAwait(false);
                else await _Grants.RecordPassedDownAsync(caller, hired, item, plan.Hirer, token).ConfigureAwait(false);
            }

            await RecordHiredAsync(caller, plan, hired, token).ConfigureAwait(false);
            HiringTelemetry.Hired(byEmployee, HireOutcomeEnum.Hired);
            List<string> cut = plan.Lines.Where(l => l.Cut).Select(l => l.Asked.Kind + (l.Granted == null ? " was left out: " : " was cut down: ") + l.Why).ToList();
            return AuthorityResult<HireResult>.Success(new HireResult
            {
                Outcome = HireOutcomeEnum.Hired, Employee = hired, Revision = written.Revision, Authority = items,
                Message = "Hired " + hired.Name + " (" + hired.Id + ")." + (cut.Count == 0 ? "" : " " + String.Join(" ", cut))
            });
        }

        private async Task<HirePlan> PlanAsync(AuthContext caller, HireRequest request, CancellationToken token)
        {
            CollectionBounds.Validate(request);
            HirePlan plan = new HirePlan();
            string tenantId = TenantOf(caller);
            if (String.IsNullOrWhiteSpace(request.Name)) return plan.Fail(EmployeeWriteStatusEnum.Invalid, "Name is required.");
            if (request.Reason?.Length > AuthorityGrantService.MaxReasonLength) return plan.Fail(EmployeeWriteStatusEnum.Invalid, "Reason is longer than " + AuthorityGrantService.MaxReasonLength + " characters.");
            if (!String.IsNullOrWhiteSpace(request.TemplateId))
            {
                plan.Template = await EmployeeTemplateService.FindAsync(_Database, tenantId, request.TemplateId, token).ConfigureAwait(false);
                if (plan.Template == null) return plan.Fail(EmployeeWriteStatusEnum.Invalid, "Template '" + request.TemplateId + "' was not found. List the employee templates to see their names.");
            }

            // An employee hires through its run; anyone else is a person or acts for one.
            if (CallerKinds.IsRun(caller) && !String.IsNullOrEmpty(caller.EmployeeId))
            {
                AuthorityActor actor = await _Grants.Authority.ReadActorAsync(caller, null, token).ConfigureAwait(false);
                if (actor.Employee == null) return plan.Fail(EmployeeWriteStatusEnum.NotFound, _NoEmployee);
                plan.Hirer = actor.Employee;
                plan.HirerItems = actor.Items;
            }
            else if (CallerKinds.IsRun(caller))
            {
                return plan.Fail(EmployeeWriteStatusEnum.Forbidden, "A mission cannot hire. An employee hires through its own run, and a person through Armada.");
            }

            string? managerId = String.IsNullOrWhiteSpace(request.ParentEmployeeId) ? plan.Hirer?.Id : request.ParentEmployeeId.Trim();
            plan.ManagerChain = managerId == null ? new List<Employee>() : await _Database.Employees.EnumerateChainAsync(tenantId, managerId, token).ConfigureAwait(false);
            Employee? manager = plan.ManagerChain.FirstOrDefault(e => e.Id == managerId);
            if (managerId != null && manager == null) return plan.Fail(EmployeeWriteStatusEnum.NotFound, "Employee " + managerId + " was not found in this tenant.");
            if (manager != null && manager.Status == EmployeeStatusEnum.Retired) return plan.Fail(EmployeeWriteStatusEnum.Invalid, manager.Name + " is retired, so no one can be hired under it.");
            if (plan.Hirer != null && AuthorityDelegation.LevelsBelow(plan.ManagerChain, manager!, plan.Hirer.Id) < 0)
                return plan.Fail(EmployeeWriteStatusEnum.Forbidden, "You hire under yourself or an employee below you.");
            if (plan.Hirer != null && manager!.Id != plan.Hirer.Id && AuthorityDelegation.LevelsBelow(plan.ManagerChain, manager, plan.Hirer.Id) < 1)
                return plan.Fail(EmployeeWriteStatusEnum.Forbidden, "You hire under yourself or an employee below you. " + manager.Name + " is not one.");

            plan.Employee = ToEmployee(tenantId, request, plan.Template, managerId);
            if (plan.Employee.PromptTemplateName.StartsWith(InstructionsTemplatePrefix, StringComparison.Ordinal))
                return plan.Fail(EmployeeWriteStatusEnum.Invalid, "PromptTemplateName cannot name another hire's instructions. Send Instructions instead.");
            plan.Instructions = String.IsNullOrWhiteSpace(request.Instructions) ? (String.IsNullOrWhiteSpace(request.PromptTemplateName) ? plan.Template?.Instructions : null) : request.Instructions.Trim();
            if (plan.Instructions != null && plan.Instructions.Length > EmployeeTemplateService.MaxInstructionsLength)
                return plan.Fail(EmployeeWriteStatusEnum.Invalid, "Instructions are longer than " + EmployeeTemplateService.MaxInstructionsLength + " characters.");
            if (plan.Instructions != null) plan.Employee.PromptTemplateName = InstructionsTemplatePrefix + plan.Employee.Id;

            HirePlan? failed = plan.Hirer == null ? await GrantDirectlyAsync(caller, request, plan, token).ConfigureAwait(false) : await PassDownAsync(caller, request, plan, token).ConfigureAwait(false);
            if (failed != null) return failed;
            if (plan.Hirer == null) return plan;

            plan.Note = await NoteAsync(caller, plan.Hirer, request.Reason, token).ConfigureAwait(false);
            plan.Facts = await CountAsync(tenantId, caller, plan, token).ConfigureAwait(false);
            GuardSettings limits = await _Guard.Policy.EffectiveAsync(tenantId, managerId, null, token).ConfigureAwait(false);
            plan.Guards = LoopGuard.DescribeHire(plan.Facts, limits);
            plan.Trip = _Guard.EvaluateHire(plan.Facts, limits);
            return plan;
        }

        private static Employee ToEmployee(string tenantId, HireRequest request, EmployeeTemplate? template, string? managerId)
        {
            List<DutyEnum>? duties = request.Duties != null && request.Duties.Count > 0 ? request.Duties : template?.Duties;
            EmployeeCreateRequest create = new EmployeeCreateRequest
            {
                Name = request.Name!.Trim(),
                Title = String.IsNullOrWhiteSpace(request.Title) ? template?.Title : request.Title.Trim(),
                Description = String.IsNullOrWhiteSpace(request.Description) ? template?.Description : request.Description.Trim(),
                ParentEmployeeId = managerId,
                Duties = duties == null ? null : duties.Distinct().ToList(),
                DefaultCaptainId = String.IsNullOrWhiteSpace(request.DefaultCaptainId) ? null : request.DefaultCaptainId.Trim(),
                CaptainPriorities = request.CaptainPriorities ?? template?.SuggestedRouting.ToList(),
                PromptTemplateName = String.IsNullOrWhiteSpace(request.PromptTemplateName) ? template?.PromptTemplateName : request.PromptTemplateName.Trim()
            };
            Employee employee = create.ToEmployee();
            employee.TenantId = tenantId;
            if (employee.Duties.Count == 0) employee.Duties.Add(DutyEnum.General);
            return employee;
        }

        private async Task<HirePlan?> GrantDirectlyAsync(AuthContext caller, HireRequest request, HirePlan plan, CancellationToken token)
        {
            foreach (AuthorityGrantRequest asked in request.Authority ?? new List<AuthorityGrantRequest>())
            {
                AuthorityResult<AuthorityItem> built = await _Grants.BuildForAsync(caller, plan.Employee, asked, token).ConfigureAwait(false);
                if (built.Value == null) return plan.Fail(built.Status, built.Message, built.Code);
                plan.Lines.Add(new HireAuthorityLine { Asked = asked, Granted = built.Value });
            }

            if (plan.Lines.Count > 0) PersonProof.Require(caller, "give an employee authority", true);
            return null;
        }

        // The hire's authority is what was asked, cut down to what the hirer may pass on. Nothing the hirer may not pass on
        // reaches the hire; an item that reaches further than the hirer's is narrowed to it, or left out when it cannot be.
        private async Task<HirePlan?> PassDownAsync(AuthContext caller, HireRequest request, HirePlan plan, CancellationToken token)
        {
            Employee hirer = plan.Hirer!;
            Employee manager = plan.ManagerChain.First(e => e.Id == plan.Employee.ParentEmployeeId);
            int levels = 1 + (manager.Id == hirer.Id ? 0 : AuthorityDelegation.LevelsBelow(plan.ManagerChain, manager, hirer.Id));
            foreach (AuthorityGrantRequest asked in request.Authority ?? new List<AuthorityGrantRequest>())
            {
                AuthorityResult<AuthorityItem> built = await _Grants.BuildAsync(plan.Employee, asked, token).ConfigureAwait(false);
                if (built.Value == null) return plan.Fail(built.Status, built.Message, built.Code);
                AuthorityItem item = built.Value;
                HireAuthorityLine line = new HireAuthorityLine { Asked = asked };
                plan.Lines.Add(line);
                string allowed = AuthorityKindCatalog.For(item.Kind).Text;
                List<AuthorityItem> sources = plan.HirerItems.Where(i => i.Kind == item.Kind && i.State == AuthorityItemStateEnum.Active).ToList();
                if (sources.Count == 0)
                {
                    Cut(line, null, "You hold no authority to " + allowed + ".");
                    continue;
                }

                sources = sources.Where(i => i.Delegable).ToList();
                if (sources.Count == 0)
                {
                    Cut(line, null, "You may " + allowed + " yourself, but the person who granted it did not let you pass it down.");
                    continue;
                }

                if (!await _Grants.Authority.PersonBehindCanAsync(caller, hirer.TenantId!, PermissionLevel.Authenticated, new List<AuthorityKindEnum> { item.Kind }, token).ConfigureAwait(false))
                {
                    Cut(line, null, "A person this work is for could not " + allowed + " themselves.");
                    continue;
                }

                string why = "";
                foreach (AuthorityItem source in sources)
                {
                    string? wider = await _Delegation.FindWiderAsync(source, item, levels, token).ConfigureAwait(false);
                    if (wider == null)
                    {
                        line.Granted = From(source, item, hirer);
                        break;
                    }

                    AuthorityItem? narrowed = await NarrowAsync(source, item, levels, token).ConfigureAwait(false);
                    if (narrowed != null && await _Delegation.FindWiderAsync(source, narrowed, levels, token).ConfigureAwait(false) == null)
                    {
                        Cut(line, From(source, narrowed, hirer), wider);
                        break;
                    }

                    why = wider;
                }

                if (line.Granted == null && !line.Cut) Cut(line, null, "That is more than you may pass down. " + why);
            }

            return null;
        }

        private static void Cut(HireAuthorityLine line, AuthorityItem? granted, string why)
        {
            line.Cut = true;
            line.Granted = granted;
            line.Why = why;
        }

        private static AuthorityItem From(AuthorityItem source, AuthorityItem item, Employee hirer)
        {
            item.SourceItemId = source.Id;
            item.GrantedByUserId = source.GrantedByUserId;
            item.GrantedByEmployeeId = hirer.Id;
            item.ExpiresUtc ??= source.ExpiresUtc;
            return item;
        }

        // The asked item cut down to the source: its limits and end, and in every scope group the source limits, the scopes
        // of the asked ones that lie inside the source's, or the source's own when none does.
        private async Task<AuthorityItem?> NarrowAsync(AuthorityItem source, AuthorityItem item, int levels, CancellationToken token)
        {
            AuthorityItem narrowed = new AuthorityItem
            {
                TenantId = item.TenantId, EmployeeId = item.EmployeeId, Kind = item.Kind, Delegable = item.Delegable, Reason = item.Reason,
                ParallelLimit = Min(item.ParallelLimit, source.ParallelLimit), HeadcountLimit = Min(item.HeadcountLimit, source.HeadcountLimit),
                RetuneLimit = Min(item.RetuneLimit, source.RetuneLimit), TrialRequired = item.TrialRequired || source.TrialRequired,
                AfterUntrusted = item.AfterUntrusted && source.AfterUntrusted, RatePerHour = Min(item.RatePerHour, source.RatePerHour),
                ExpiresUtc = item.ExpiresUtc.HasValue && source.ExpiresUtc.HasValue ? (item.ExpiresUtc < source.ExpiresUtc ? item.ExpiresUtc : source.ExpiresUtc) : item.ExpiresUtc ?? source.ExpiresUtc
            };
            if (narrowed.RetuneLimit.HasValue) narrowed.RetunePeriodHours = Math.Max(item.RetunePeriodHours ?? 24, source.RetuneLimit.HasValue ? source.RetunePeriodHours ?? 24 : 1);
            if (source.DepthLimit.HasValue)
            {
                int left = source.DepthLimit.Value - levels;
                if (left < 1) return null;
                narrowed.DepthLimit = Min(item.DepthLimit, left);
            }
            else
            {
                narrowed.DepthLimit = item.DepthLimit;
            }

            List<AuthorityScopeKindEnum> limited = new List<AuthorityScopeKindEnum>();
            foreach (IGrouping<AuthorityScopeKindEnum, AuthorityScope> group in source.Scopes.GroupBy(s => AuthorityKindCatalog.GroupOf(s.Kind)))
            {
                limited.Add(group.Key);
                if (group.Any(s => s.Value == AuthorityScope.Any))
                {
                    narrowed.Scopes.AddRange(item.Scopes.Where(s => AuthorityKindCatalog.GroupOf(s.Kind) == group.Key));
                    continue;
                }

                List<AuthorityScope> kept = new List<AuthorityScope>();
                foreach (AuthorityScope scope in item.Scopes.Where(s => AuthorityKindCatalog.GroupOf(s.Kind) == group.Key && s.Value != AuthorityScope.Any))
                {
                    bool same = group.Any(s => s.Kind == scope.Kind && String.Equals(s.Value, scope.Value, StringComparison.OrdinalIgnoreCase));
                    if (same || await _Delegation.IsInsideAsync(group.ToList(), scope, source.TenantId!, token).ConfigureAwait(false)) kept.Add(scope);
                }

                narrowed.Scopes.AddRange(kept.Count > 0 ? kept : group.Select(s => new AuthorityScope(s.Kind, s.Value)));
            }

            narrowed.Scopes.AddRange(item.Scopes.Where(s => !limited.Contains(AuthorityKindCatalog.GroupOf(s.Kind))));
            return narrowed;
        }

        private static int? Min(int? asked, int? held)
        {
            if (!held.HasValue) return asked;
            return asked.HasValue && asked.Value < held.Value ? asked : held;
        }

        // PersonDirected with the message when a person's message started the turn; otherwise the hirer decided on its own.
        private async Task<HireRevisionNote> NoteAsync(AuthContext caller, Employee hirer, string? reason, CancellationToken token)
        {
            HireRevisionNote note = new HireRevisionNote { HirerEmployeeId = hirer.Id, Origin = EmployeeRevisionOriginEnum.SelfInitiated, Reason = reason };
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(hirer.TenantId!, caller.TurnId, token).ConfigureAwait(false);
            if (turn == null || turn.Kind != TurnKindEnum.Message || String.IsNullOrEmpty(turn.ConversationId) || String.IsNullOrEmpty(turn.UserId) || turn.ToldByTurnId != null) return note;

            // Every turn of an office answers an inbox item. What a person wrote is a message of the conversation; an assignment or a note is not.
            EmployeeInboxItem? item = turn.InboxItemId == null ? null : await _Database.EmployeeInbox.ReadAsync(turn.InboxItemId, token).ConfigureAwait(false);
            if (turn.InboxItemId != null && (item?.Kind != InboxItemKindEnum.Message || item.MessageId == null || item.SenderEmployeeId != null)) return note;
            if (item != null)
            {
                note.Origin = EmployeeRevisionOriginEnum.PersonDirected;
                note.DirectedByUserId = item.SenderUserId ?? turn.UserId;
                note.Evidence.Add(item.MessageId!);
                return note;
            }

            ConversationMessagePage page = await _Database.ConversationMessages.EnumerateAsync(hirer.TenantId!, turn.ConversationId, null, 50, token).ConfigureAwait(false);
            ConversationMessage? message = page.Messages.LastOrDefault(m => m.Role == ConversationMessageRoleEnum.User && m.CreatedUtc <= turn.CreatedUtc.AddSeconds(1));
            note.Origin = EmployeeRevisionOriginEnum.PersonDirected;
            note.DirectedByUserId = turn.UserId;
            if (message != null) note.Evidence.Add(message.Id);
            return note;
        }

        private async Task<HireGuardFacts> CountAsync(string tenantId, AuthContext caller, HirePlan plan, CancellationToken token)
        {
            Employee root = plan.ManagerChain.FirstOrDefault(e => e.ParentEmployeeId == null) ?? plan.ManagerChain.Last();
            List<Employee> organization = await _Database.Employees.EnumerateSubtreeAsync(tenantId, root.Id, token).ConfigureAwait(false);
            string managerId = plan.Employee.ParentEmployeeId!;
            return new HireGuardFacts
            {
                TenantId = tenantId,
                HirerEmployeeId = plan.Hirer!.Id,
                ManagerEmployeeId = managerId,
                LineageId = caller.LineageId,
                Depth = plan.ManagerChain.Count,
                Reports = organization.Count(e => e.ParentEmployeeId == managerId && e.Status != EmployeeStatusEnum.Retired),
                Headcount = organization.Count(e => e.Status != EmployeeStatusEnum.Retired),
                HiresToday = await _Database.EmployeeTemplates.CountHiresSinceAsync(tenantId, plan.Hirer.Id, DateTime.UtcNow.Date, token).ConfigureAwait(false)
            };
        }

        private async Task<Proposal> FileRequestAsync(AuthContext caller, HirePlan plan, CancellationToken token)
        {
            Employee hirer = plan.Hirer!;
            HireRequest asked = new HireRequest
            {
                Name = plan.Employee.Name, Title = plan.Employee.Title, Description = plan.Employee.Description, TemplateId = plan.Template?.Id, Duties = plan.Employee.Duties,
                Instructions = plan.Instructions, PromptTemplateName = plan.Instructions == null ? plan.Employee.PromptTemplateName : null, ParentEmployeeId = plan.Employee.ParentEmployeeId,
                DefaultCaptainId = plan.Employee.DefaultCaptainId, CaptainPriorities = plan.Employee.CaptainPriorities.Count == 0 ? null : plan.Employee.CaptainPriorities,
                Authority = plan.Lines.Where(l => l.Granted != null).Select(l => Ask(l.Granted!)).ToList(), Reason = plan.Note?.Reason
            };
            if (asked.Authority.Count == 0) asked.Authority = null;
            Proposal proposal = new Proposal
            {
                TenantId = hirer.TenantId,
                UserId = caller.UserId,
                ToolName = Tool,
                ArgumentsText = ArgumentsOf(asked),
                SummaryText = Summary(asked),
                Source = ProposalSourceEnum.Captain,
                Status = ProposalStatusEnum.Pending,
                EmployeeId = hirer.Id,
                TurnId = caller.TurnId,
                LineageId = caller.LineageId,
                MissionId = caller.MissionId,
                Reason = AuthorityReasonEnum.LimitReached,
                MissingKind = AuthorityKindEnum.Hire,
                ReasonText = plan.Trip!.Detail
            };
            ProposalRules rules = new ProposalRules(_Database, _Grants.Authority);
            proposal.ExecutiveId = await rules.FindExecutiveAsync(hirer.TenantId!, hirer.Id, token).ConfigureAwait(false);
            ConversationService? conversations = Conversations;
            if (conversations == null) return await _Database.Proposals.CreateAsync(proposal, token).ConfigureAwait(false);
            Conversation? conversation = String.IsNullOrEmpty(caller.ConversationId) ? null : await conversations.ReadConversationInternalAsync(caller.ConversationId, token).ConfigureAwait(false);
            return await conversations.CreateProposalAsync(conversation, proposal, true, token).ConfigureAwait(false);
        }

        private static AuthorityGrantRequest Ask(AuthorityItem item)
        {
            return new AuthorityGrantRequest
            {
                Kind = item.Kind, Scopes = item.Scopes.Select(s => new AuthorityScope(s.Kind, s.Value)).ToList(), Delegable = item.Delegable, ParallelLimit = item.ParallelLimit,
                HeadcountLimit = item.HeadcountLimit, DepthLimit = item.DepthLimit, RetuneLimit = item.RetuneLimit, RetunePeriodHours = item.RetunePeriodHours,
                TrialRequired = item.TrialRequired, AfterUntrusted = item.AfterUntrusted, RatePerHour = item.RatePerHour, ExpiresUtc = item.ExpiresUtc, Reason = item.Reason
            };
        }

        private static string Summary(HireRequest request)
        {
            string title = String.IsNullOrWhiteSpace(request.Title) ? "" : " as " + request.Title.Trim();
            return "Hire " + request.Name?.Trim() + title + (String.IsNullOrWhiteSpace(request.ParentEmployeeId) ? "" : " under " + request.ParentEmployeeId.Trim());
        }

        private async Task<PromptTemplate?> StoreInstructionsAsync(AuthContext caller, HirePlan plan, CancellationToken token)
        {
            if (plan.Instructions == null) return null;
            DutyEnum first = plan.Employee.Duties[0];
            string? baseName = DutyCatalog.For(first).PromptTemplateName;
            string? baseText = baseName == null ? null : (await _Database.PromptTemplates.ReadByNameAsync(baseName, token).ConfigureAwait(false))?.Content;
            baseText ??= DutyCatalog.For(first).FallbackPrompt;
            PromptTemplate template = new PromptTemplate
            {
                TenantId = plan.Employee.TenantId,
                UserId = caller.UserId,
                Scope = ScopeEnum.TenantWide,
                Name = plan.Employee.PromptTemplateName,
                Description = "The instructions " + plan.Employee.Name + " was hired with.",
                Category = "employee",
                Content = String.IsNullOrWhiteSpace(baseText) ? plan.Instructions : baseText.TrimEnd() + "\n\nYour role:\n\n" + plan.Instructions
            };
            return await _Database.PromptTemplates.CreateAsync(template, token).ConfigureAwait(false);
        }

        private async Task RecordHiredAsync(AuthContext caller, HirePlan plan, Employee hired, CancellationToken token)
        {
            ProposalRules rules = new ProposalRules(_Database, _Grants.Authority);
            ArmadaEvent recorded = new ArmadaEvent(HiredEvent, (plan.Hirer?.Name ?? "A person") + " hired " + hired.Name + (hired.Title == null ? "" : " as " + hired.Title) + ".")
            {
                TenantId = hired.TenantId,
                UserId = caller.UserId,
                EntityType = "employee",
                EntityId = hired.Id,
                EmployeeId = plan.Hirer?.Id,
                RevisionId = hired.CurrentRevisionId,
                ExecutiveId = await rules.FindExecutiveAsync(hired.TenantId!, hired.Id, token).ConfigureAwait(false),
                LineageId = caller.LineageId,
                Payload = JsonSerializer.Serialize(new HiredEventPayload
                {
                    EmployeeId = hired.Id, HirerEmployeeId = plan.Hirer?.Id, ManagerEmployeeId = hired.ParentEmployeeId, TemplateId = plan.Template?.Id,
                    Origin = plan.Note?.Origin ?? Origin(caller), AuthorityItemIds = plan.Lines.Where(l => l.Granted != null).Select(l => l.Granted!.Id).ToList()
                }, _Json)
            };
            await _Database.Events.CreateAsync(recorded, token).ConfigureAwait(false);
            Action<ArmadaEvent>? hiredCallback = OnHired;
            if (hiredCallback != null) hiredCallback(recorded);
        }

        private async Task<Proposal?> ReadProposalAsync(AuthContext caller, string? id, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(id)) return null;
            Proposal? proposal = await _Database.Proposals.ReadAsync(TenantOf(caller), id.Trim(), token).ConfigureAwait(false);
            if (proposal == null || !String.Equals(proposal.ToolName, Tool, StringComparison.Ordinal)) return null;
            ProposalRules rules = new ProposalRules(_Database, _Grants.Authority);
            return await rules.MayDenyAsync(caller, proposal, token).ConfigureAwait(false) ? proposal : null;
        }

        private async Task<HireRequestRecord> ToRecordAsync(Proposal proposal, CancellationToken token)
        {
            Employee? asker = String.IsNullOrEmpty(proposal.EmployeeId) ? null : await _Database.Employees.ReadAsync(proposal.TenantId!, proposal.EmployeeId, token).ConfigureAwait(false);
            return new HireRequestRecord
            {
                Id = proposal.Id, TenantId = proposal.TenantId, Status = proposal.Status, EmployeeId = proposal.EmployeeId, EmployeeName = asker?.Name,
                ConversationId = String.IsNullOrEmpty(proposal.ConversationId) ? null : proposal.ConversationId, LineageId = proposal.LineageId,
                Hire = ReadRequest(proposal) ?? new HireRequest(), Summary = proposal.SummaryText, ArgumentsBasis = proposal.ArgumentsBasis, ReasonText = proposal.ReasonText, MissingKind = proposal.MissingKind,
                DecidedByUserId = proposal.DecidedByUserId, DecidedUtc = proposal.DecidedUtc, DecisionReason = proposal.DecisionReason,
                ResultText = proposal.ResultText ?? proposal.ErrorText, CreatedUtc = proposal.CreatedUtc
            };
        }

        // A remote employee joins the tree as a leaf, so it fits where a hire fits: the manager keeps within the Span guard and
        // the new employee within the TreeDepth guard. A refusal by an employee's run is recorded as its guard event.
        private async Task<EmployeeWriteResult?> TreeRefusalAsync(AuthContext caller, string tenantId, string? managerId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(managerId)) return null;
            List<Employee> chain = await _Database.Employees.EnumerateChainAsync(tenantId, managerId, token).ConfigureAwait(false);
            if (!chain.Any(e => e.Id == managerId)) return null;
            List<Employee> team = await _Database.Employees.EnumerateSubtreeAsync(tenantId, managerId, token).ConfigureAwait(false);
            HireGuardFacts facts = new HireGuardFacts
            {
                TenantId = tenantId, HirerEmployeeId = caller.EmployeeId ?? "", ManagerEmployeeId = managerId, LineageId = caller.LineageId, Depth = chain.Count,
                Reports = team.Count(e => e.ParentEmployeeId == managerId && e.Status != EmployeeStatusEnum.Retired)
            };
            GuardSettings limits = await _Guard.Policy.EffectiveAsync(tenantId, managerId, null, token).ConfigureAwait(false);
            HireGuardLine? tripped = LoopGuard.DescribeHire(facts, limits).FirstOrDefault(l => (l.Guard == GuardEnum.TreeDepth || l.Guard == GuardEnum.Span) && !l.Passes);
            if (tripped == null) return null;
            GuardEvent? trip = _Guard.EvaluateHire(facts, limits);
            string detail = trip != null && trip.Guard == tripped.Guard ? trip.Detail : tripped.Guard + " guard: " + tripped.Used + " is over the limit of " + tripped.Limit + ".";
            if (trip != null && trip.Guard == tripped.Guard && !String.IsNullOrEmpty(caller.EmployeeId)) await _Guard.RecordAsync(trip, token).ConfigureAwait(false);
            return new EmployeeWriteResult { Status = EmployeeWriteStatusEnum.TreeRefused, Message = detail };
        }

        private static EmployeeRevisionOriginEnum Origin(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.ConversationId) ? EmployeeRevisionOriginEnum.Person : EmployeeRevisionOriginEnum.PersonDirected;
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        #endregion
    }
}
