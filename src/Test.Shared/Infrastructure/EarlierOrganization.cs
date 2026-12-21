namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The built-in organization 2.0 seeded before the company structure: Ask Armada with the eight built-in employees
    /// directly below it, under their names of 1.x.
    /// </summary>
    public static class EarlierOrganization
    {
        /// <summary>
        /// Create it in a tenant that has no employees.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <returns>The employees by name.</returns>
        public static async Task<Dictionary<string, Employee>> CreateAsync(DatabaseDriver database, string tenantId)
        {
            ArgumentNullException.ThrowIfNull(database);
            Dictionary<string, Employee> created = new Dictionary<string, Employee>(StringComparer.Ordinal);
            Employee executive = await StoreAsync(database, new Employee("Ask Armada", EmployeeSeedService.ExecutiveTemplateName)
            {
                TenantId = tenantId,
                IsBuiltIn = true,
                HasOffice = true,
                Description = "The built-in executive. The built-in employees report to it."
            }).ConfigureAwait(false);
            created[executive.Name] = executive;
            foreach (DutyDefinition row in DutyCatalog.Rows.Where(r => r.PreviousBuiltInEmployeeName != null))
            {
                Employee member = await StoreAsync(database, new Employee(row.PreviousBuiltInEmployeeName!, row.PromptTemplateName!)
                {
                    TenantId = tenantId,
                    IsBuiltIn = true,
                    Shared = true,
                    Duties = new List<DutyEnum> { row.Duty },
                    ParentEmployeeId = executive.Id,
                    StageBudgetMinutes = 37
                }).ConfigureAwait(false);
                created[member.Name] = member;
            }

            return created;
        }

        private static Task<Employee> StoreAsync(DatabaseDriver database, Employee employee)
        {
            return database.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null);
        }
    }
}
