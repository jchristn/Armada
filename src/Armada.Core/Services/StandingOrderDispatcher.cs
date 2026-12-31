namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The Dispatch action of a standing order: a voyage on the order's vessel, for its pipeline or for the employee or duty it names, decided as a call of dispatch by its
    /// employee with the same arguments would be, on behalf of the person who requested the order.
    /// </summary>
    public sealed class StandingOrderDispatcher
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;
        private readonly IAdmiralService _Admiral;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="authority">Authority service.</param>
        /// <param name="admiral">Admiral service that creates the voyage.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public StandingOrderDispatcher(DatabaseDriver database, AuthorityService authority, IAdmiralService admiral)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dispatch the order's work for a wake.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="wake">The wake, with its lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The voyage id, or a refusal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<StandingOrderDispatchResult> DispatchAsync(StandingOrder order, Wake wake, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(wake);
            StandingOrderDefinition definition = order.Definition;
            if (String.IsNullOrEmpty(definition.VesselId)) return StandingOrderDispatchResult.Refused("The order names no vessel to dispatch to.");
            Employee? employee = await _Database.Employees.ReadAsync(order.EmployeeId, token).ConfigureAwait(false);
            if (employee == null) return StandingOrderDispatchResult.Refused("The order's employee is gone.");

            AuthContext caller = new AuthContext
            {
                IsAuthenticated = true, TenantId = order.TenantId, UserId = order.RequestedByUserId, EmployeeId = order.EmployeeId, LineageId = wake.LineageId,
                AuthMethod = "standing-order", PrincipalDisplay = employee.Name
            };
            string? pipeline = String.IsNullOrWhiteSpace(definition.Pipeline) ? null : definition.Pipeline.Trim();
            string? pipelineId = pipeline != null && pipeline.StartsWith("ppl_", StringComparison.Ordinal) ? pipeline : null;
            string? pipelineName = pipeline != null && pipelineId == null ? pipeline : null;
            MissionDescription mission = new MissionDescription
            {
                Title = definition.Title,
                Description = definition.Instructions ?? definition.Objective,
                Employee = definition.WorkEmployeeId,
                Duty = definition.WorkDuty
            };
            if (mission.Employee != null || mission.Duty.HasValue)
            {
                try
                {
                    await DispatchWorker.CheckAsync(_Database, order.TenantId, order.RequestedByUserId, order.EmployeeId, mission.Employee, mission.Duty, token).ConfigureAwait(false);
                }
                catch (ArgumentException ex)
                {
                    return StandingOrderDispatchResult.Refused("The work could not be dispatched: " + ex.Message);
                }
            }

            string json = JsonSerializer.Serialize(new
            {
                title = definition.Title, vesselId = definition.VesselId, pipelineId, pipeline = pipelineName,
                missions = new[] { new { title = mission.Title, description = mission.Description, employee = mission.Employee, duty = mission.Duty?.ToString() } }
            }, _Json);
            AuthorityDecision decision = await _Authority.EvaluateAsync(caller, AuthorityAct.ForTool("dispatch", json), token).ConfigureAwait(false);
            if (!decision.IsAllowed) return StandingOrderDispatchResult.Refused("The dispatch needs the employee's Dispatch authority: " + decision.Message);
            if (decision.ItemIds.Count > 0) AgentActScope.Allowed(decision.ItemIds[0]);
            using IDisposable whose = WorkContext.Push(await EmployeeAttribution.OfAsync(_Database, employee, wake.TriggerKind, wake.LineageId, token).ConfigureAwait(false));
            try
            {
                Voyage voyage = await _Admiral.CreateVoyageAsync(caller, new VoyageCreationRequest
                {
                    Title = definition.Title,
                    Description = definition.Instructions ?? definition.Objective,
                    VesselId = definition.VesselId,
                    Missions = new List<MissionDescription> { mission },
                    PipelineId = pipelineId,
                    PipelineName = pipelineName
                }, token).ConfigureAwait(false);
                return StandingOrderDispatchResult.Dispatched(voyage.Id);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is KeyNotFoundException || ex is InvalidOperationException)
            {
                return StandingOrderDispatchResult.Refused("The work could not be dispatched: " + ex.Message, ex is FrozenException || ex is GuardTrippedException);
            }
        }

        #endregion
    }
}
