namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Stores employees for tests that need one with given fields and are not about the employee rules.
    /// </summary>
    internal static class EmployeeStore
    {
        /// <summary>Create an employee with its first revision, in the default tenant unless it names one.</summary>
        internal static async Task<Employee> CreateAsync(this IEmployeeMethods employees, Employee employee, CancellationToken token = default)
        {
            employee.TenantId ??= Constants.DefaultTenantId;
            if (employee.Duties.Count == 0) employee.Duties = new List<DutyEnum> { DutyResolver.OfName(employee.Name) };
            return await employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Person), null, token).ConfigureAwait(false);
        }

        /// <summary>Store the fields of an employee.</summary>
        internal static async Task UpdateAsync(this IEmployeeMethods employees, Employee employee, CancellationToken token = default)
        {
            bool stored = await employees.UpdateAsync(employee, null, null, token).ConfigureAwait(false);
            if (!stored) throw new InvalidOperationException("The employee " + employee.Name + " was not updated.");
        }

        /// <summary>Read an employee of the default tenant by name.</summary>
        internal static Task<Employee?> ReadByNameAsync(this IEmployeeMethods employees, string name, CancellationToken token = default)
        {
            return employees.ReadByNameAsync(Constants.DefaultTenantId, name, token);
        }

        /// <summary>The REST path of an employee by its id, found by name; a name nobody has keeps the name, so the route answers 404.</summary>
        internal static async Task<string> PathOfAsync(HttpClient client, string name, CancellationToken token = default)
        {
            using HttpResponseMessage response = await client.GetAsync("/api/v1/employees/by-name/" + Uri.EscapeDataString(name), token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return "/api/v1/employees/" + Uri.EscapeDataString(name);
            return "/api/v1/employees/" + (await JsonHelper.DeserializeAsync<Employee>(response).ConfigureAwait(false)).Id;
        }
    }
}
