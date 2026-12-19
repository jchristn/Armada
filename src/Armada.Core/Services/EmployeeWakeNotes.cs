namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// An employee's pinned notes for the prompt of a wake (AG-5.1, AG-5.9): its own, its team's and the organization's, in
    /// the order and with the marks of the pinned notes section, within the size a wake prompt gives them.
    /// </summary>
    public sealed class EmployeeWakeNotes : IWakeNotes
    {
        private readonly EmployeeMemoryService _Memory;
        private readonly MemorySettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Memory settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeWakeNotes(DatabaseDriver database, MemorySettings settings, LoggingModule logging)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(logging);
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Memory = new EmployeeMemoryService(database, settings, logging);
        }

        /// <inheritdoc />
        public async Task<string?> ReadPinnedAsync(Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            // Rendered whole notes at a time, so a note that is marked untrusted never loses its closing mark.
            int cap = Math.Min(EmployeeNotesSection.CapFor(_Settings, PromptVariantEnum.Current), WakePrompt.MaxNotes - 500);
            string section = EmployeeNotesSection.Render(await _Memory.ReadPinnedAsync(employee.TenantId, employee.Id, token).ConfigureAwait(false), employee.Id, cap);
            string text = section.Trim();
            return text.Length == 0 ? null : text.Substring(EmployeeNotesSection.PromptHeading.Length).Trim();
        }
    }
}
