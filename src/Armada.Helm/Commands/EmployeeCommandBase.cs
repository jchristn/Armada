namespace Armada.Helm.Commands
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;

    /// <summary>
    /// Base of the commands about one employee.
    /// </summary>
    /// <typeparam name="T">Settings type.</typeparam>
    public abstract class EmployeeCommandBase<T> : BaseCommand<T> where T : BaseSettings
    {
        /// <summary>
        /// Read an employee by id or by name.
        /// </summary>
        /// <param name="idOrName">Employee id (emp_ prefix) or name.</param>
        /// <returns>The employee, or null when there is none.</returns>
        /// <exception cref="ArgumentNullException">When the id or name is missing.</exception>
        protected async Task<Employee?> ReadEmployeeAsync(string idOrName)
        {
            if (String.IsNullOrWhiteSpace(idOrName)) throw new ArgumentNullException(nameof(idOrName));
            string wanted = idOrName.Trim();
            string path = wanted.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal) ? wanted : "by-name/" + Uri.EscapeDataString(wanted);
            return await GetAsync<Employee>("/api/v1/employees/" + path).ConfigureAwait(false);
        }

        /// <summary>
        /// The path of an employee for an update.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>The path.</returns>
        /// <exception cref="ArgumentNullException">When the employee is missing.</exception>
        protected static string PathOf(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return "/api/v1/employees/" + Uri.EscapeDataString(employee.Id);
        }
    }
}
