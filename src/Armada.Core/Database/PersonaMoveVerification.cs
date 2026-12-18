namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Proof that the persona tables may go (AG-1.5, AG-1.6): every persona has an employee with the same definition, status
    /// and scope, every row that names exactly one persona has its employee id, and every pipeline stage has a duty. The step
    /// that moves the personas ends with it and the closing phase runs it again before the drop. Stateless and thread safe.
    /// </summary>
    internal sealed class PersonaMoveVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance, so that the closing phase runs it once for the three tables.
        /// </summary>
        internal static readonly PersonaMoveVerification Instance = new PersonaMoveVerification();

        /// <inheritdoc />
        public string Name => "personas against employees";

        private PersonaMoveVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<string> mismatches = new List<string>();
            if (!await context.TableExistsAsync("personas", token).ConfigureAwait(false)) return mismatches;
            LegacyPersonaIndex personas = await LegacyPersonaIndex.ReadAsync(context, token).ConfigureAwait(false);
            Dictionary<string, Employee> employees = (await EmployeeDefinitionReader.ReadEmployeesAsync(context, token).ConfigureAwait(false)).ToDictionary(e => e.Id, StringComparer.Ordinal);
            bool moved = await SystemTenantMoveStep.HasRunAsync(context, token).ConfigureAwait(false);
            foreach (LegacyPersona persona in personas.Personas)
            {
                string label = "persona " + persona.Name + " (" + persona.PersonaId + ")";
                bool ofSystem = moved && String.Equals(persona.Employee.TenantId, Constants.SystemTenantId, StringComparison.Ordinal);
                if (!persona.Stored || !employees.TryGetValue(persona.Employee.Id, out Employee? employee))
                {
                    // Migration 210 removes a copy of a built-in employee that nothing used.
                    if (!(ofSystem && persona.Copied)) mismatches.Add(label + " has no employee");
                }
                else if (!persona.Adopted)
                {
                    // Migration 210 moves the employees of ten_system to default, under another name where default has the name.
                    if (ofSystem && String.Equals(employee.TenantId, Constants.DefaultTenantId, StringComparison.Ordinal))
                    {
                        persona.Employee.TenantId = employee.TenantId;
                        persona.Employee.Name = employee.Name;
                        if (persona.Copied) persona.Employee.IsBuiltIn = employee.IsBuiltIn;
                    }

                    mismatches.AddRange(Differences(persona.Employee, employee).Select(field => label + " and employee " + employee.Id + " differ in " + field));
                }
            }

            foreach (LegacyPersonaReference reference in LegacyPersonaReference.All)
            {
                foreach (LegacyNameUse use in await reference.ReadUsesAsync(context, token).ConfigureAwait(false))
                {
                    if (personas.Resolve(use.TenantId, use.Name, out bool _) != null)
                        mismatches.Add(use.Rows + " rows of " + reference.Table + " name " + use.Name + " and have no employee id");
                }
            }

            long stages = await context.CountAsync("SELECT COUNT(*) FROM pipeline_stages WHERE duty IS NULL", token).ConfigureAwait(false);
            if (stages > 0) mismatches.Add(stages + " pipeline stages have no duty");
            return mismatches;
        }

        private static List<string> Differences(Employee expected, Employee actual)
        {
            List<string> fields = new List<string>();
            if (expected.Name != actual.Name) fields.Add("name");
            if (expected.TenantId != actual.TenantId || expected.UserId != actual.UserId || expected.Scope != actual.Scope) fields.Add("scope");
            if (expected.Status != actual.Status) fields.Add("status");
            if (expected.IsBuiltIn != actual.IsBuiltIn) fields.Add("the built-in mark");
            if (expected.CaptainPriorities.Count != actual.CaptainPriorities.Count) fields.Add("the number of captain priorities");
            if (expected.Ladder.Count != actual.Ladder.Count) fields.Add("the number of ladder rungs");
            if (fields.Count == 0 && EmployeeDefinition.From(expected).ComputeHash() != EmployeeDefinition.From(actual).ComputeHash()) fields.Add("the definition");
            return fields;
        }
    }
}
