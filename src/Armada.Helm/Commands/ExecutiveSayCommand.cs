namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Say something to an executive through the conversation API.
    /// </summary>
    [Description("Say something to an executive")]
    public class ExecutiveSayCommand : SayCommandBase<ExecutiveSaySettings>
    {
        /// <inheritdoc />
        protected override Task<Employee> ReadSpeakerAsync(ExecutiveSaySettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            return ReadExecutiveAsync(settings.Name);
        }

        /// <inheritdoc />
        protected override string? ConversationsHint(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return "armada executive conversations " + employee.Id;
        }
    }
}
