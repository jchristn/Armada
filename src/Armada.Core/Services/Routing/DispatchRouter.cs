namespace Armada.Core.Services.Routing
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
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The single owner of "is this work meant for someone else". Every dispatch and every preview of one asks it before a
    /// mission is created. Work that names nobody and clearly belongs to another duty is given that duty; everything else
    /// is only warned about. It chooses a duty and nothing more: who does it is decided by <see cref="StageEmployeeResolver"/>, and
    /// every later check runs as if the caller had named the duty. It never refuses a dispatch.
    /// </summary>
    public sealed class DispatchRouter
    {
        #region Public-Members

        /// <summary>
        /// Event recorded for each advice. Entity: the mission. Payload: the <see cref="RoutingAdvice"/>.
        /// </summary>
        public const string AdviceEvent = "mission.routing_advice";

        #endregion

        #region Private-Members

        private const string _Header = "[DispatchRouter] ";
        private const string _ChooseHint = " To decide yourself, name an employee, a duty or a pipeline.";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule? _Logging;
        private readonly StageEmployeeResolver _Employees;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings; DispatchRouting is read on every call.</param>
        /// <param name="logging">Logging, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or settings is null.</exception>
        public DispatchRouter(DatabaseDriver database, ArmadaSettings settings, LoggingModule? logging = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging;
            _Employees = new StageEmployeeResolver(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Decide where a mission goes. A failure of the check leaves the mission where it is.
        /// </summary>
        /// <param name="request">The mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The route, never null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        public async Task<DispatchRoute> DecideAsync(DispatchRoutingRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (_Settings.DispatchRouting == DispatchRoutingModeEnum.Off) return new DispatchRoute();
            try
            {
                WorkClassification? work = WorkClassifier.Classify(request.Title, request.Description, request.Mode, request.OwnedPaths);
                return work == null ? new DispatchRoute() : await RouteAsync(request, work, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging?.Warn(_Header + "the routing check failed (dispatch continues): " + ex.Message);
                return new DispatchRoute();
            }
        }

        /// <summary>
        /// Record what was done with a created mission. A failure is logged only.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="advice">Advice, or null for nothing to record.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task RecordAsync(Mission mission, RoutingAdvice? advice, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (advice == null) return;
            try
            {
                await _Database.Events.CreateAsync(new ArmadaEvent(AdviceEvent, advice.Message)
                {
                    TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id, MissionId = mission.Id,
                    VesselId = mission.VesselId, VoyageId = mission.VoyageId, Payload = JsonSerializer.Serialize(advice)
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging?.Warn(_Header + "recording the routing advice of mission " + mission.Id + " failed: " + ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        private async Task<DispatchRoute> RouteAsync(DispatchRoutingRequest request, WorkClassification work, CancellationToken token)
        {
            bool personNamed = !String.IsNullOrWhiteSpace(request.Employee) || request.Duty.HasValue;
            bool named = personNamed || request.PipelineNamed || !String.IsNullOrWhiteSpace(request.Verifier);
            List<PipelineStage> stages = request.Pipeline == null ? new List<PipelineStage>() : request.Pipeline.Stages.OrderBy(s => s.Order).ToList();
            // A pipeline of several stages decides its own employees, so a name on the mission counts only without one.
            bool byPipeline = stages.Count > 1 || (stages.Count == 1 && !personNamed);
            PipelineStage? main = byPipeline ? stages.FirstOrDefault(s => IsWork(DutyResolver.Of(s))) ?? stages[0] : null;
            StageEmployeeResolution current = await _Employees.ResolveAsync(new StageEmployeeRequest
            {
                TenantId = request.TenantId, UserId = request.UserId, DispatchingEmployeeId = request.DispatchingEmployeeId, Stage = main,
                Employee = byPipeline || String.IsNullOrWhiteSpace(request.Employee) ? null : request.Employee.Trim(),
                Duty = byPipeline ? null : personNamed ? request.Duty : DutyEnum.Build
            }, token).ConfigureAwait(false);
            if (Suits(work, current, byPipeline ? stages : new List<PipelineStage>())) return new DispatchRoute();

            Employee? better = work.Duty.HasValue ? await HolderAsync(request, work.Duty.Value, token).ConfigureAwait(false) : null;
            Employee? reviewer = work.Reviewed && request.CanBeReviewed ? await HolderAsync(request, DutyEnum.Judge, token).ConfigureAwait(false) : null;
            RoutingAdvice advice = new RoutingAdvice
            {
                RuleId = work.RuleId, FromEmployee = current.Employee?.Name, FromDuty = current.Duty, ToEmployee = better?.Name, ToEmployeeId = better?.Id, ToDuty = work.Duty, Reason = work.Reason
            };
            DispatchRoute route = new DispatchRoute { Advice = advice };
            bool fits = request.WorkspaceKind == WorkspaceKindEnum.Dock || (work.Duty.HasValue && DutyCatalog.For(work.Duty.Value).WorkspaceKinds.Contains(request.WorkspaceKind));
            if (work.Kind == WorkKindEnum.Clear && !named && better != null && fits && (!work.Reviewed || reviewer != null) && _Settings.DispatchRouting == DispatchRoutingModeEnum.RerouteAndWarn)
            {
                advice.Action = RoutingAdviceActionEnum.Rerouted;
                advice.ReviewEmployee = reviewer?.Name;
                advice.Message = "Sent to " + better.Name + " (" + work.Duty + ") instead of " + From(current) + (reviewer == null ? "" : ", with a review by " + reviewer.Name + " after it") + ". " + work.Reason + _ChooseHint;
                route.Duty = work.Duty;
                if (reviewer != null)
                {
                    route.Stages.Add(new PipelineStage(1, better.Name) { EmployeeId = better.Id, Duty = work.Duty });
                    route.Stages.Add(new PipelineStage(2, reviewer.Name) { EmployeeId = reviewer.Id, Duty = DutyEnum.Judge });
                }

                return route;
            }

            advice.Message = "Stays with " + From(current) + ". " + work.Reason + " " + Advise(work, better, reviewer, request.CanBeReviewed, fits);
            return route;
        }

        private async Task<Employee?> HolderAsync(DispatchRoutingRequest request, DutyEnum duty, CancellationToken token)
        {
            try
            {
                StageEmployeeResolution found = await _Employees.ResolveAsync(new StageEmployeeRequest
                {
                    TenantId = request.TenantId, UserId = request.UserId, DispatchingEmployeeId = request.DispatchingEmployeeId, Duty = duty
                }, token).ConfigureAwait(false);
                return found.Employee == null || found.Employee.Status == EmployeeStatusEnum.Retired ? null : found.Employee;
            }
            catch (NoEmployeeForDutyException)
            {
                return null;
            }
        }

        private static bool IsWork(DutyEnum duty)
        {
            return duty != DutyEnum.Plan && duty != DutyEnum.Specify;
        }

        // Whether whoever has the work now is the right one: by the duty of the stage, or by a duty it holds.
        private static bool Suits(WorkClassification work, StageEmployeeResolution current, List<PipelineStage> stages)
        {
            if (work.Kind == WorkKindEnum.Mixed) return stages.Any(s => DutyResolver.Of(s) == DutyEnum.Build) && stages.Any(s => DutyResolver.Of(s) == DutyEnum.Operate);
            DutyEnum wanted = work.Duty ?? DutyEnum.Release;
            if (current.Duty == wanted || (current.Employee != null && current.Employee.Duties.Contains(wanted))) return true;
            return !IsWork(wanted) && stages.Any(s => DutyResolver.Of(s) == wanted);
        }

        private static string From(StageEmployeeResolution current)
        {
            return current.Employee == null ? "the default" : current.Employee.Name + (current.Duty.HasValue ? " (" + current.Duty.Value + ")" : "");
        }

        private static string Advise(WorkClassification work, Employee? better, Employee? reviewer, bool canBeReviewed, bool fits)
        {
            if (work.Kind == WorkKindEnum.Mixed)
                return "Split it into a Build mission and an Operate mission" + (better == null ? "." : ", and give the second to " + better.Name + ".");
            if (work.Duty == null) return "Start a release for it instead of a dispatch.";
            if (better == null) return "Nobody holds the duty " + work.Duty + ", so give it to an employee and dispatch again.";
            if (work.Duty == DutyEnum.Plan) return "Dispatch it with a pipeline that starts with " + better.Name + ".";
            if (work.Duty == DutyEnum.Judge) return "Dispatch it with a pipeline whose review follows the work, such as one that ends with " + better.Name + ".";
            if (!fits) return better.Name + " (" + work.Duty + ") suits it better but does not work in the workspace the mission asks for.";
            if (work.Reviewed && reviewer == null)
                return better.Name + " (" + work.Duty + ") suits it better, but " + (canBeReviewed ? "nobody holds the duty Judge to review the change." : "no review stage can follow this mission. Name the employee to send it there without one.");
            return better.Name + " (" + work.Duty + ") suits it better: name that employee to send it there.";
        }

        #endregion
    }
}
