namespace Armada.Server.A2A
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Voltaic.A2A;
    using VoltaicCard = Voltaic.A2A.AgentCard;

    /// <summary>
    /// Finds the employee an A2A request addresses (<c>{tenant}/{handle}</c>) and gives Voltaic its agent: the card, the
    /// extended card for an authenticated caller, the handler and the stores. An employee that is retired or not exposed is
    /// no agent at all, so another tenant's employee and a hidden one answer the same way.
    /// </summary>
    internal sealed class EmployeeAgentResolver : IA2AAgentResolver
    {
        private readonly A2AServices _Services;
        private readonly A2ACardBuilder _Cards;
        private readonly IA2APushConfigStore _PushConfigs;

        internal EmployeeAgentResolver(A2AServices services, A2ACardBuilder cards, IA2APushConfigStore pushConfigs)
        {
            _Services = services ?? throw new ArgumentNullException(nameof(services));
            _Cards = cards ?? throw new ArgumentNullException(nameof(cards));
            _PushConfigs = pushConfigs ?? throw new ArgumentNullException(nameof(pushConfigs));
        }

        /// <inheritdoc />
        public async Task<A2AAgent?> ResolveAsync(A2ACallContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!A2AAgentIds.TryParse(context.AgentId, out string tenantId, out string handle)) return null;
            Employee? employee = await FindAsync(tenantId, handle, token).ConfigureAwait(false);
            if (employee == null) return null;
            VoltaicCard card = await _Cards.BuildAsync(employee, false, token).ConfigureAwait(false);
            A2AAgent agent = new A2AAgent(context.AgentId, card, new EmployeeA2AHandler(_Services, employee.Id), _Services.Store, _PushConfigs);
            A2ACaller? caller = _Services.Callers.Of(context);
            if (caller != null && caller.Kind == AgentTaskCallerKindEnum.Person)
            {
                VoltaicCard extended = await _Cards.BuildAsync(employee, true, token).ConfigureAwait(false);
                agent.ExtendedCardSelector = call => _Services.Callers.Of(call) == null ? null : extended;
            }
            else if (caller != null)
            {
                agent.ExtendedCardSelector = call => _Services.Callers.Of(call) == null ? null : card;
            }

            return agent;
        }

        // The employee behind an address, or null when it is retired or not exposed.
        internal async Task<Employee?> FindAsync(string tenantId, string handle, CancellationToken token)
        {
            Employee? employee = (await _Services.Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false))
                .FirstOrDefault(e => String.Equals(e.Handle, handle, StringComparison.Ordinal));
            if (employee == null || employee.Status == EmployeeStatusEnum.Retired || employee.Exposure == EmployeeExposureEnum.None) return null;
            return employee;
        }
    }
}
