namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who may contact whom (AG-7.5): the employees the directory reaches directly, those that work in the same open lineage,
    /// and those in a thread both take part in. Consults and messages ask here and nowhere else.
    /// </summary>
    internal sealed class ContactLines
    {
        /// <summary>
        /// Code of a refusal without a line.
        /// </summary>
        internal const string NoLineCode = "NoLine";

        private readonly DatabaseDriver _Database;
        private readonly DirectorySnapshot _Directory;

        private ContactLines(DatabaseDriver database, DirectorySnapshot directory)
        {
            _Database = database;
            _Directory = directory;
        }

        internal static async Task<ContactLines> ReadAsync(DatabaseDriver database, string tenantId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(database);
            return new ContactLines(database, await DirectorySnapshot.ReadAsync(database, tenantId, token).ConfigureAwait(false));
        }

        /// <summary>
        /// An employee by ID, name or handle that the caller may see. An administrator sees every employee of the tenant.
        /// </summary>
        internal Employee Find(AuthContext caller, string? reference)
        {
            string wanted = (reference ?? String.Empty).Trim();
            if (wanted.Length == 0) throw new ArgumentException("Name an employee: its ID, name or handle.");
            string handle = wanted.TrimStart('@');
            Employee? found = _Directory.ById.TryGetValue(wanted, out Employee? byId) ? byId
                : _Directory.ById.Values.Where(e => e.Status != EmployeeStatusEnum.Retired && (String.Equals(e.Name, wanted, StringComparison.OrdinalIgnoreCase) || String.Equals(e.Handle, handle, StringComparison.OrdinalIgnoreCase)))
                    .OrderBy(e => e.Id, StringComparer.Ordinal).FirstOrDefault();
            // A built-in employee is still found by the name it had before the company structure.
            if (found == null)
            {
                List<Employee> builtIn = _Directory.ById.Values.Where(e => e.IsBuiltIn).ToList();
                found = builtIn.Where(e => e.Status != EmployeeStatusEnum.Retired && EmployeeNameLookup.NamesOf(e, builtIn).Skip(1).Any(n => String.Equals(n, wanted, StringComparison.OrdinalIgnoreCase)))
                    .OrderBy(e => e.Id, StringComparer.Ordinal).FirstOrDefault();
            }
            if (found == null || !(caller.IsAdmin || caller.IsTenantAdmin || EmployeeScopeLookup.Visible(found, caller.UserId)))
                throw new KeyNotFoundException("Employee not found: " + wanted + ". Look it up with find_employees or in the organization.");
            return found;
        }

        internal Employee? ById(string? id)
        {
            return id != null && _Directory.ById.TryGetValue(id, out Employee? employee) ? employee : null;
        }

        /// <summary>
        /// The line from one employee to another.
        /// </summary>
        /// <param name="from">Who wants to make contact.</param>
        /// <param name="to">Whom it wants to reach.</param>
        /// <param name="lineageId">Lineage of the run that asks, or null.</param>
        /// <param name="inThread">Whether both take part in the thread that is answered.</param>
        /// <param name="token">Cancellation token.</param>
        internal async Task<ContactLine> FindAsync(Employee from, Employee to, string? lineageId, bool inThread, CancellationToken token)
        {
            DirectoryReach reach = _Directory.ReachFrom(from, to);
            if (reach.Kind == DirectoryReachEnum.Direct) return new ContactLine { Open = true, Kind = ContactLineEnum.Directory, Text = reach.Text };
            if (inThread) return new ContactLine { Open = true, Kind = ContactLineEnum.Thread, Text = "You both take part in this thread." };
            if (!String.IsNullOrEmpty(lineageId))
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
                if (lineage != null && lineage.State != LineageStateEnum.Closed && await _Database.AgentMessages.HasWorkInLineageAsync(lineageId, to.Id, token).ConfigureAwait(false))
                    return new ContactLine { Open = true, Kind = ContactLineEnum.Lineage, Text = "You both work in lineage " + lineageId + "." };
            }

            return new ContactLine { Text = to.Name + ": " + reach.Text };
        }

        /// <summary>
        /// Refuse without a line.
        /// </summary>
        /// <exception cref="OrganizationRefusedException">There is no line. The message names the common manager.</exception>
        internal async Task RequireAsync(Employee from, Employee to, string? lineageId, bool inThread, CancellationToken token)
        {
            ContactLine line = await FindAsync(from, to, lineageId, inThread, token).ConfigureAwait(false);
            if (!line.Open) throw new OrganizationRefusedException(NoLineCode, line.Text);
        }
    }
}
