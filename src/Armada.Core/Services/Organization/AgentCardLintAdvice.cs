namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Advice of kind <see cref="OrganizationAdviceKindEnum.CardLint"/>: employees whose Agent Card fails the lint. Built-in
    /// employees are left out, as they are for idle advice.
    /// </summary>
    public sealed class AgentCardLintAdvice : IOrganizationAdviceSource
    {
        private readonly AgentCardService _Cards;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="cards">Agent Card service, which generates and lints each card.</param>
        /// <exception cref="ArgumentNullException">Thrown when cards is null.</exception>
        public AgentCardLintAdvice(AgentCardService cards)
        {
            _Cards = cards ?? throw new ArgumentNullException(nameof(cards));
        }

        /// <summary>
        /// Register a lint source over the given cards with an advice service.
        /// </summary>
        /// <param name="advice">Advice service.</param>
        /// <param name="cards">Agent Card service.</param>
        /// <returns>The advice service.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static OrganizationAdviceService Registered(OrganizationAdviceService advice, AgentCardService cards)
        {
            ArgumentNullException.ThrowIfNull(advice);
            advice.Register(new AgentCardLintAdvice(cards));
            return advice;
        }

        /// <summary>
        /// One piece of advice for each employee whose card fails the lint.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employees">Employees the caller may see that are not retired.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Advice.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees is null.</exception>
        public async Task<List<OrganizationAdvice>> ReadAsync(string tenantId, IReadOnlyList<Employee> employees, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employees);
            List<OrganizationAdvice> advice = new List<OrganizationAdvice>();
            foreach (Employee employee in employees.Where(e => !e.IsBuiltIn && e.Status != EmployeeStatusEnum.Retired))
            {
                AgentCardDetail detail = await _Cards.GenerateAsync(employee, token).ConfigureAwait(false);
                if (detail.Lint.Passed) continue;
                List<string> findings = detail.Lint.Findings.Select(f => f.Code.ToString()).Distinct().ToList();
                advice.Add(new OrganizationAdvice
                {
                    Kind = OrganizationAdviceKindEnum.CardLint,
                    EmployeeId = employee.Id,
                    EmployeeName = employee.Name,
                    Message = "The Agent Card of " + employee.Name + " fails the lint: " + String.Join(", ", findings) + ".",
                    Suggestion = "Run armada employee agent-card lint \"" + employee.Name + "\" and write over the card what it lacks."
                });
            }

            return advice;
        }
    }
}
