namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// The data step of migration 217 (AG-3.10): every employee without a handle gets one from its name, unique in its
    /// tenant, oldest first. A second run changes nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class EmployeeHandleDataStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name { get; } = "give every employee a handle";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<EmployeeHandleRow> rows = await context.QueryAsync("SELECT id, tenant_id, name, handle FROM employees ORDER BY created_utc, id", reader => new EmployeeHandleRow
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"] == DBNull.Value ? "" : reader["tenant_id"].ToString()!,
                Name = reader["name"] == DBNull.Value ? "" : reader["name"].ToString()!,
                Handle = reader["handle"] == DBNull.Value ? null : reader["handle"].ToString()
            }, token).ConfigureAwait(false);

            foreach (IGrouping<string, EmployeeHandleRow> tenant in rows.GroupBy(r => r.TenantId, StringComparer.Ordinal))
            {
                HashSet<string> taken = new HashSet<string>(tenant.Where(r => r.Handle != null).Select(r => r.Handle!), StringComparer.Ordinal);
                foreach (EmployeeHandleRow row in tenant.Where(r => r.Handle == null))
                {
                    string handle = EmployeeHandles.FirstFree(EmployeeHandles.FromName(row.Name), taken);
                    taken.Add(handle);
                    await context.ExecuteAsync("UPDATE employees SET handle = @handle WHERE id = @id AND handle IS NULL", command =>
                    {
                        SchemaStepContext.Add(command, "@handle", handle);
                        SchemaStepContext.Add(command, "@id", row.Id);
                    }, token).ConfigureAwait(false);
                }
            }
        }
    }
}
