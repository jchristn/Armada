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
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;

    /// <summary>
    /// Creates executives, and says beforehand what one could do. <see cref="EmployeeService"/> writes the employee and
    /// <see cref="AuthorityGrantService"/> builds, judges and words the authority. Thread safe.
    /// </summary>
    public sealed class ExecutiveCreationService
    {
        #region Public-Members

        /// <summary>
        /// The standing orders, to set the one an executive starts with. Without it a request that names one is refused.
        /// </summary>
        public StandingOrderService? Orders { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Unnamed = "The executive";
        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly AuthorityGrantService _Grants;
        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service.</param>
        /// <param name="grants">Authority grants.</param>
        /// <param name="settings">Settings, for the captains the server lists for conversations.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ExecutiveCreationService(DatabaseDriver database, EmployeeService employees, AuthorityGrantService grants, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Grants = grants ?? throw new ArgumentNullException(nameof(grants));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create an executive with its authority, all or nothing. Giving authority needs an elevation from every client.
        /// </summary>
        /// <param name="caller">A signed-in person.</param>
        /// <param name="request">The executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request cannot be used, with what to change.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person, or needs an elevation.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        /// <exception cref="TenantLimitExceededException">Thrown when the tenant has as many employees, or executives, as it may.</exception>
        public async Task<EmployeeWriteResult> CreateAsync(AuthContext caller, ExecutiveCreateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            PersonProof.Require(caller, "create an executive");
            if (String.IsNullOrWhiteSpace(request.Name)) throw new ArgumentException("Name is required.");
            Employee employee = ToEmployee(caller, request);
            List<AuthorityGrantRequest> wanted = ExecutiveStartingPoints.Expand(request);
            if (wanted.Count > 0) PersonProof.Require(caller, "give an executive authority", true);
            AuthorityResult<List<AuthorityItem>> items = await BuildAsync(caller, employee, wanted, token).ConfigureAwait(false);
            if (items.Value == null) return EmployeeWriteResult.Fail(items.Status, items.Message);
            StandingOrderRequest? order = await OrderOfAsync(employee, request, true, token).ConfigureAwait(false);

            EmployeeWriteResult result = await _Employees.CreateAsync(caller, employee, new EmployeeChangeNote { Reason = request.Reason }, items.Value, token).ConfigureAwait(false);
            if (result.Status != EmployeeWriteStatusEnum.Ok) return result;
            foreach (AuthorityItem item in items.Value) await _Grants.RecordGrantAsync(caller, result.Employee!, item, token).ConfigureAwait(false);
            if (order != null) await SetOrderAsync(caller, result.Employee!, order, token).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Say what the executive of a request could do without asking, what it would ask for, what authority does not cover
        /// and which captains could run it. Writes nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The executive. The name may be missing.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview, or why it was refused.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request cannot be used, with what to change.</exception>
        public async Task<AuthorityResult<ExecutivePreview>> PreviewAsync(AuthContext caller, ExecutiveCreateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            Employee employee = ToEmployee(caller, request);
            List<AuthorityGrantRequest> wanted = ExecutiveStartingPoints.Expand(request);
            AuthorityResult<List<AuthorityItem>> items = await BuildAsync(caller, employee, wanted, token).ConfigureAwait(false);
            if (items.Value == null) return AuthorityResult<ExecutivePreview>.Fail(items.Status, items.Message);
            foreach (AuthorityItem item in items.Value) item.Id = "";
            await OrderOfAsync(employee, request, false, token).ConfigureAwait(false);

            ExecutivePreview preview = new ExecutivePreview { Authority = wanted, Captains = await ReadCaptainsAsync(employee, token).ConfigureAwait(false) };
            await _Grants.DescribeAsync(preview, caller, employee, items.Value, token).ConfigureAwait(false);
            preview.EmployeeId = "";
            return AuthorityResult<ExecutivePreview>.Success(preview);
        }

        #endregion

        #region Private-Methods

        private static Employee ToEmployee(AuthContext caller, ExecutiveCreateRequest request)
        {
            ExecutiveTemplate? template = null;
            if (!String.IsNullOrWhiteSpace(request.Template))
                template = ExecutiveTemplateCatalog.Find(request.Template) ?? throw new ArgumentException("Template '" + request.Template + "' was not found. The templates are: " + String.Join(", ", ExecutiveTemplateCatalog.All().Select(t => t.Id)) + ".");
            string templateName = !String.IsNullOrWhiteSpace(request.PromptTemplateName) ? request.PromptTemplateName.Trim() : template?.PromptTemplateName ?? EmployeeSeedService.ExecutiveTemplateName;
            return new Employee(String.IsNullOrWhiteSpace(request.Name) ? _Unnamed : request.Name.Trim(), templateName)
            {
                TenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId,
                Title = String.IsNullOrWhiteSpace(request.Title) ? template?.Title : request.Title.Trim(),
                Description = String.IsNullOrWhiteSpace(request.Description) ? template?.Description : request.Description.Trim(),
                OwnerUserId = String.IsNullOrWhiteSpace(request.OwnerUserId) ? null : request.OwnerUserId.Trim(),
                CaptainPriorities = request.CaptainPriorities,
                HasOffice = true
            };
        }

        // The order the executive starts with: the template's draft with the person's changes, checked before anything is written.
        private async Task<StandingOrderRequest?> OrderOfAsync(Employee employee, ExecutiveCreateRequest request, bool creates, CancellationToken token)
        {
            ExecutiveTemplate? template = String.IsNullOrWhiteSpace(request.Template) ? null : ExecutiveTemplateCatalog.Find(request.Template);
            if (template == null && request.StandingOrder == null)
            {
                if (request.StartStandingOrder) throw new ArgumentException("There is no standing order to start. Choose a Template, or give StandingOrder.", "StartStandingOrder");
                return null;
            }

            StandingOrderDefinition definition = StandingOrderService.Apply(template?.StandingOrder ?? new StandingOrderDefinition(), request.StandingOrder ?? new StandingOrderRequest());
            if (String.IsNullOrWhiteSpace(definition.Objective)) throw new ArgumentException("StandingOrder needs an Objective: what the executive looks after.", "StandingOrder");
            if (definition.Schedule == StandingOrderScheduleEnum.Cron && String.IsNullOrWhiteSpace(definition.TimeZone))
                definition.TimeZone = (await _Database.Tenants.ReadAsync(employee.TenantId!, token).ConfigureAwait(false))?.TimeZone ?? "UTC";
            StandingOrderService.Check(definition, DateTime.UtcNow);
            if (Orders == null)
            {
                if (request.StandingOrder != null || request.StartStandingOrder) throw new ArgumentException("Standing orders are not available on this server.", "StandingOrder");
                return null;
            }

            if (creates && request.StartStandingOrder) await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, employee.TenantId!, TenantLimitKindEnum.StandingOrders, token).ConfigureAwait(false);
            return new StandingOrderRequest
            {
                Title = definition.Title, Objective = definition.Objective, Healthy = definition.Healthy, MayDo = definition.MayDo, EscalateTo = definition.EscalateTo,
                Schedule = definition.Schedule, MinIntervalMinutes = definition.MinIntervalMinutes, MaxIntervalMinutes = definition.MaxIntervalMinutes,
                CronExpression = definition.CronExpression, TimeZone = definition.TimeZone, Action = definition.Action, VesselId = definition.VesselId,
                Pipeline = definition.Pipeline, WorkEmployee = definition.WorkEmployeeId, WorkDuty = definition.WorkDuty, Instructions = definition.Instructions, CatchUp = definition.CatchUp,
                State = request.StartStandingOrder ? StandingOrderStateEnum.Active : StandingOrderStateEnum.Draft,
                Reason = "Set when " + employee.Name + " was hired"
            };
        }

        private async Task SetOrderAsync(AuthContext caller, Employee employee, StandingOrderRequest order, CancellationToken token)
        {
            order.EmployeeId = employee.Id;
            try
            {
                await Orders!.CreateAsync(caller, order, token).ConfigureAwait(false);
            }
            catch (TenantLimitExceededException)
            {
                // Somebody else took the last place since the check. The executive exists, so the order waits as a draft.
                order.State = StandingOrderStateEnum.Draft;
                await Orders!.CreateAsync(caller, order, token).ConfigureAwait(false);
            }
        }

        private async Task<AuthorityResult<List<AuthorityItem>>> BuildAsync(AuthContext caller, Employee employee, List<AuthorityGrantRequest> wanted, CancellationToken token)
        {
            List<AuthorityItem> items = new List<AuthorityItem>();
            foreach (AuthorityGrantRequest request in wanted)
            {
                AuthorityResult<AuthorityItem> built = await _Grants.BuildForAsync(caller, employee, request, token).ConfigureAwait(false);
                if (built.Value == null) return AuthorityResult<List<AuthorityItem>>.Fail(built.Status, built.Message);
                items.Add(built.Value);
            }

            return AuthorityResult<List<AuthorityItem>>.Success(items);
        }

        private async Task<ExecutiveCaptains> ReadCaptainsAsync(Employee employee, CancellationToken token)
        {
            return ExecutiveCaptainReader.Read(employee, await _Database.Captains.EnumerateAsync(employee.TenantId!, token).ConfigureAwait(false), _Settings);
        }

        #endregion
    }
}
