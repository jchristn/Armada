namespace Armada.Helm.Commands
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Base of the commands about one executive.
    /// </summary>
    /// <typeparam name="T">Settings.</typeparam>
    public abstract class ExecutiveCommandBase<T> : EmployeeCommandBase<T> where T : OutputSettings
    {
        /// <summary>
        /// Read an executive by id or name.
        /// </summary>
        /// <param name="idOrName">Id or name.</param>
        /// <returns>The executive.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the name is empty.</exception>
        /// <exception cref="ArgumentException">Thrown when the employee has no office.</exception>
        protected async Task<Employee> ReadExecutiveAsync(string idOrName)
        {
            Employee? employee = await ReadEmployeeAsync(idOrName).ConfigureAwait(false);
            if (employee == null || !employee.HasOffice) throw new ArgumentException(idOrName + " is not an executive. List them with: armada executive list");
            return employee;
        }

        /// <summary>
        /// Path of an executive.
        /// </summary>
        /// <param name="executive">Executive.</param>
        /// <returns>Path.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the executive is null.</exception>
        protected static string OfficeOf(Employee executive)
        {
            ArgumentNullException.ThrowIfNull(executive);
            return "/api/v1/executives/" + Uri.EscapeDataString(executive.Id);
        }
    }
}
