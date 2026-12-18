namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Text.Json;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Models;

    /// <summary>
    /// The columns of migration 250 on employees: input_schema, result_schema and output_checks (AG-6.13).
    /// </summary>
    internal static class EmployeeContractColumns
    {
        internal const string Columns = "input_schema, result_schema, output_checks";

        internal const string Values = "@input_schema, @result_schema, @output_checks";

        internal const string Assignments = "input_schema = @input_schema, result_schema = @result_schema, output_checks = @output_checks";

        internal static void AddParameters(BlackBoxSqlDialect sql, DbCommand command, Employee employee)
        {
            sql.Add(command, "@input_schema", String.IsNullOrWhiteSpace(employee.InputSchema) ? null : employee.InputSchema);
            sql.Add(command, "@result_schema", String.IsNullOrWhiteSpace(employee.ResultSchema) ? null : employee.ResultSchema);
            sql.Add(command, "@output_checks", employee.OutputChecks.Count == 0 ? null : JsonSerializer.Serialize(employee.OutputChecks));
        }

        internal static void Read(DbDataReader reader, Employee employee)
        {
            employee.InputSchema = BlackBoxSqlDialect.ReadString(reader["input_schema"]);
            employee.ResultSchema = BlackBoxSqlDialect.ReadString(reader["result_schema"]);
            string? checks = BlackBoxSqlDialect.ReadString(reader["output_checks"]);
            if (String.IsNullOrWhiteSpace(checks)) return;
            try
            {
                employee.OutputChecks = JsonSerializer.Deserialize<List<StageOutputCheck>>(checks) ?? new List<StageOutputCheck>();
            }
            catch (JsonException)
            {
                employee.OutputChecks = new List<StageOutputCheck>();
            }
        }
    }
}
