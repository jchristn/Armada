namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Every persona of a 1.x database with the employee it becomes, and the one place where the upgrade turns a stored
    /// persona name into an employee (AG-1.5). 1.x kept the built-in personas in the default tenant only, while every tenant,
    /// the system tenant of the administrator included, named them on its missions and pipelines. Each tenant without its
    /// own therefore gets a built-in employee for each, since an employee belongs to one tenant. Built by <see cref="ReadAsync"/>, read-only afterwards.
    /// </summary>
    internal sealed class LegacyPersonaIndex
    {
        private readonly Dictionary<string, List<LegacyPersona>> _ByTenant;

        /// <summary>
        /// Every persona.
        /// </summary>
        internal IReadOnlyList<LegacyPersona> Personas { get; }

        private LegacyPersonaIndex(List<LegacyPersona> personas)
        {
            Personas = personas;
            _ByTenant = personas.GroupBy(p => p.TenantId ?? "", StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        }

        /// <summary>
        /// Read the personas and decide what each becomes. Reads only, and gives the same answer before and after the move.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The index.</returns>
        internal static async Task<LegacyPersonaIndex> ReadAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<Employee> rows = await EmployeeDefinitionReader.ReadPersonasAsync(context, token).ConfigureAwait(false);
            Dictionary<string, string> storedIds = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> knownIds = new HashSet<string>(StringComparer.Ordinal);
            if (await context.TableExistsAsync(EmployeesSchema.EmployeesTable, token).ConfigureAwait(false))
            {
                await context.QueryAsync("SELECT id, tenant_id, name FROM employees", reader =>
                {
                    knownIds.Add(reader.GetString(0));
                    storedIds[Key(reader.GetString(1), reader.GetString(2))] = reader.GetString(0);
                    return true;
                }, token).ConfigureAwait(false);
            }

            // A persona without a tenant moves into the default tenant, where a persona of that tenant has the better claim
            // to a name both carry.
            List<LegacyPersona> personas = new List<LegacyPersona>();
            HashSet<string> names = new HashSet<string>(rows.Where(r => r.TenantId != null).Select(r => Key(r.TenantId!, r.Name)), StringComparer.Ordinal);
            foreach (Employee row in rows.OrderBy(r => r.TenantId == null ? 1 : 0).ThenBy(r => r.Id, StringComparer.Ordinal))
            {
                LegacyPersona persona = new LegacyPersona { PersonaId = row.Id, TenantId = row.TenantId, Name = row.Name, Employee = row };
                row.Id = EmployeeIdFor(row.Id);
                row.TenantId ??= Constants.DefaultTenantId;
                persona.Stored = knownIds.Contains(row.Id);
                if (persona.TenantId == null && !names.Add(Key(row.TenantId, row.Name)))
                {
                    // One of two employees of a tenant is the built-in one, and that is the tenant's own.
                    int number = 2;
                    while (!names.Add(Key(row.TenantId, persona.Name + " (" + number + ")"))) number++;
                    row.Name = persona.Name + " (" + number + ")";
                    row.IsBuiltIn = false;
                }

                if (!persona.Stored && storedIds.TryGetValue(Key(row.TenantId, row.Name), out string? taken))
                {
                    row.Id = taken;
                    persona.Stored = true;
                    persona.Adopted = true;
                }

                personas.Add(persona);
            }

            List<LegacyPersona> builtIn = personas.Where(p => p.Employee.IsBuiltIn && p.Employee.TenantId == Constants.DefaultTenantId).ToList();
            foreach (string tenant in await context.ReadColumnAsync("SELECT id FROM tenants WHERE id <> '" + Constants.DefaultTenantId + "' ORDER BY id", token).ConfigureAwait(false))
            {
                List<string> own = personas.Where(p => p.TenantId == tenant).Select(p => p.Name).ToList();
                foreach (LegacyPersona source in builtIn.Where(b => !own.Any(name => LegacyPersonaDuties.Matches(name, b.Name))))
                {
                    Employee employee = new Employee(source.Name, source.Employee.PromptTemplateName)
                    {
                        Id = CopyIdFor(source.PersonaId, tenant),
                        TenantId = tenant,
                        Description = source.Employee.Description,
                        IsBuiltIn = true,
                        Status = source.Employee.Status,
                        Duties = source.Employee.Duties.ToList()
                    };
                    LegacyPersona copy = new LegacyPersona { PersonaId = source.PersonaId, TenantId = tenant, Name = source.Name, Employee = employee, Copied = true, Stored = knownIds.Contains(employee.Id) };
                    if (!copy.Stored && storedIds.TryGetValue(Key(tenant, employee.Name), out string? taken))
                    {
                        employee.Id = taken;
                        copy.Stored = true;
                        copy.Adopted = true;
                    }

                    personas.Add(copy);
                }
            }

            return new LegacyPersonaIndex(personas);
        }

        /// <summary>
        /// The id of the employee a persona becomes: the persona's id under the prefix of employees. A second run therefore
        /// finds the employees of the first.
        /// </summary>
        /// <param name="personaId">Persona id.</param>
        /// <returns>The employee id.</returns>
        internal static string EmployeeIdFor(string personaId)
        {
            return Constants.EmployeeIdPrefix + (personaId.StartsWith("prs_", StringComparison.Ordinal) ? personaId.Substring(4) : personaId);
        }

        private static string CopyIdFor(string personaId, string tenantId)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(personaId + "\n" + tenantId));
            return Constants.EmployeeIdPrefix + Convert.ToHexString(hash).ToLowerInvariant().Substring(0, 24);
        }

        /// <summary>
        /// Find the persona a row of a tenant names. The exact name comes first, as in 1.x; then the same name in another
        /// case or in its old spelling, when only one persona fits.
        /// </summary>
        /// <param name="tenantId">Tenant of the row, or null.</param>
        /// <param name="name">Persona name.</param>
        /// <param name="ambiguous">True when more than one persona fits.</param>
        /// <returns>The persona, or null.</returns>
        internal LegacyPersona? Resolve(string? tenantId, string name, out bool ambiguous)
        {
            ambiguous = false;
            string first = String.IsNullOrEmpty(tenantId) ? "" : tenantId;
            LegacyPersona? found = ResolveIn(first, name, out ambiguous);
            if (found != null || ambiguous) return found;

            // Rows and personas without a tenant belong to the default tenant now.
            if (first.Length == 0) return ResolveIn(Constants.DefaultTenantId, name, out ambiguous);
            return first == Constants.DefaultTenantId ? ResolveIn("", name, out ambiguous) : null;
        }

        /// <summary>
        /// The personas of a tenant, with those that had no tenant when it is the default one.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for the default one.</param>
        /// <returns>The personas.</returns>
        internal List<LegacyPersona> OfTenant(string? tenantId)
        {
            string tenant = String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
            return Personas.Where(p => p.Employee.TenantId == tenant).ToList();
        }

        private LegacyPersona? ResolveIn(string tenant, string name, out bool ambiguous)
        {
            ambiguous = false;
            if (!_ByTenant.TryGetValue(tenant, out List<LegacyPersona>? candidates)) return null;
            List<LegacyPersona> similar = candidates.Where(p => String.Equals(p.Name, name, StringComparison.Ordinal)).ToList();
            if (similar.Count == 0) similar = candidates.Where(p => LegacyPersonaDuties.Matches(p.Name, name)).ToList();
            ambiguous = similar.Count > 1;
            return similar.Count == 1 ? similar[0] : null;
        }

        private static string Key(string tenantId, string name)
        {
            return tenantId + "\n" + name;
        }
    }
}
