namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Say something to any employee the caller can see, optionally in a conversation on a vessel.
    /// </summary>
    [Description("Say something to an employee")]
    public class EmployeeSayCommand : SayCommandBase<EmployeeSaySettings>
    {
        /// <inheritdoc />
        protected override async Task<Employee> ReadSpeakerAsync(EmployeeSaySettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            return employee ?? throw new ArgumentException("No employee is named " + settings.Name + ". List them with: armada employee list");
        }

        /// <inheritdoc />
        protected override async Task<string?> ReadVesselIdAsync(EmployeeSaySettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (String.IsNullOrWhiteSpace(settings.Vessel)) return null;
            List<Vessel> vessels = (await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false))?.Objects ?? new List<Vessel>();
            Vessel? vessel = EntityResolver.ResolveVessel(vessels, settings.Vessel.Trim());
            return vessel?.Id ?? throw new ArgumentException("Vessel not found: " + settings.Vessel + ". List them with: armada vessel list");
        }

        /// <inheritdoc />
        protected override string? ConversationsHint(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return employee.HasOffice ? "armada executive conversations " + employee.Id : null;
        }
    }
}
