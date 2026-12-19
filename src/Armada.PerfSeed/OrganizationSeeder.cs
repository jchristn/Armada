namespace Armada.PerfSeed
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Seeds an organization: executives with an office, the teams below them four deep, the inbox items their employees have
    /// had and, last, standing orders that all fall due at one instant after the Admiral has started.
    /// </summary>
    internal static class OrganizationSeeder
    {
        /// <summary>
        /// Seed the organization.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="tenant">Tenant.</param>
        /// <param name="user">Owner of every office.</param>
        /// <param name="options">How many of each.</param>
        /// <param name="random">Source of the spread.</param>
        /// <returns>The employees, executives first.</returns>
        internal static async Task<List<Employee>> SeedAsync(DatabaseDriver db, string tenant, string user, PerfSeedOptions options, Random random)
        {
            List<Employee> employees = new List<Employee>();
            int executives = Math.Min(options.Executives, options.Employees);
            for (int i = 0; i < options.Employees; i++)
            {
                bool executive = i < executives;

                // Each executive has reports in order, and every third of those has a team of its own.
                Employee? manager = executive || executives == 0 ? null : employees[(i - executives) % (executives * 3)];
                Employee employee = new Employee((executive ? "Perf Executive " : "Perf Employee ") + i.ToString("D4"), "employee.worker")
                {
                    TenantId = tenant, HasOffice = executive, OwnerUserId = executive ? user : null, ParentEmployeeId = manager?.Id, Title = executive ? "VP of area " + i : "Engineer " + i % 7,
                    Duties = new List<DutyEnum> { executive ? DutyEnum.Plan : i % 3 == 0 ? DutyEnum.Judge : DutyEnum.Build }
                };
                employees.Add(await db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Person), null).ConfigureAwait(false));
            }

            DateTime now = DateTime.UtcNow;
            for (int i = 0; i < options.InboxItems && employees.Count > 0; i++)
            {
                DateTime created = now.AddMinutes(-random.Next(60, 25 * 24 * 60));
                bool waiting = i % 100 == 0;
                await db.EmployeeInbox.TryCreateAsync(new EmployeeInboxItem
                {
                    TenantId = tenant, EmployeeId = employees[random.Next(employees.Count)].Id, SenderUserId = user, Kind = InboxItemKindEnum.Message, Body = "Seeded item " + i,
                    State = waiting ? InboxItemStateEnum.Pending : InboxItemStateEnum.Done, Outcome = waiting ? null : InboxItemOutcomeEnum.Answered, CreatedUtc = created, DoneUtc = waiting ? null : created.AddMinutes(5), LastUpdateUtc = created
                }).ConfigureAwait(false);
            }

            return employees;
        }

        /// <summary>
        /// Seed the standing orders. Last of all, so that they fall due after the Admiral has started.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="tenant">Tenant.</param>
        /// <param name="user">Who asks for them.</param>
        /// <param name="employees">The employees, executives first.</param>
        /// <param name="options">How many, and when they fall due.</param>
        /// <returns>Task.</returns>
        internal static async Task SeedOrdersAsync(DatabaseDriver db, string tenant, string user, List<Employee> employees, PerfSeedOptions options)
        {
            int executives = Math.Min(options.Executives, employees.Count);
            DateTime due = DateTime.UtcNow.AddSeconds(options.StandingOrdersDueSeconds);
            for (int i = 0; i < options.StandingOrders && executives > 0; i++)
            {
                StandingOrder order = new StandingOrder
                {
                    TenantId = tenant, EmployeeId = employees[i % executives].Id, RequestedByUserId = user, State = StandingOrderStateEnum.Active, NextDueUtc = due, CurrentIntervalMinutes = 60,
                    Definition = new StandingOrderDefinition { Title = "Perf order " + i.ToString("D3"), Objective = "Watch area " + i, MinIntervalMinutes = 60, MaxIntervalMinutes = 60 }
                };
                await db.StandingOrders.CreateAsync(order, new StandingOrderRevision
                {
                    StandingOrderId = order.Id, TenantId = tenant, UserId = user, Change = "Create", State = order.State, Definition = order.Definition
                }).ConfigureAwait(false);
            }
        }
    }
}
