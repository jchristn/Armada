namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Contracts;

    /// <summary>
    /// What an employee declares about its work beyond its duty (AG-6.13): the schemas of its input and result and the
    /// output checks that need no repository. Checks a definition when it is saved and a result when it is submitted.
    /// </summary>
    public static class EmployeeResultContract
    {
        /// <summary>
        /// Most output checks on one employee.
        /// </summary>
        public const int MaxOutputChecks = StageOutputCheck.MaxPerEmployee;

        /// <summary>
        /// Why an employee's schemas or checks cannot be saved, or null when they can.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>The reason, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public static string? Validate(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            if (!String.IsNullOrWhiteSpace(employee.InputSchema))
            {
                string? error = JsonSchemaCheck.TryRead(employee.InputSchema, out _);
                if (error != null) return "InputSchema: " + error;
            }

            if (!String.IsNullOrWhiteSpace(employee.ResultSchema))
            {
                string? error = JsonSchemaCheck.TryRead(employee.ResultSchema, out _);
                if (error != null) return "ResultSchema: " + error;
            }

            if (employee.OutputChecks.Count > MaxOutputChecks) return "OutputChecks: at most " + MaxOutputChecks + " checks.";
            foreach (StageOutputCheck check in employee.OutputChecks)
            {
                if (check == null) return "OutputChecks: a check is empty.";
                if (!Enum.IsDefined(check.Kind)) return "OutputChecks: unknown kind.";
                if (check.Kind == StageOutputCheckKindEnum.LengthWithin && (!check.Limit.HasValue || check.Limit.Value < 1 || check.Limit.Value > StageOutputCheck.MaxLimit))
                    return "OutputChecks: LengthWithin needs a Limit between 1 and " + StageOutputCheck.MaxLimit + ".";
                if (check.Kind != StageOutputCheckKindEnum.LengthWithin && check.Limit.HasValue) return "OutputChecks: only LengthWithin takes a Limit.";
                if (check.Kind == StageOutputCheckKindEnum.SchemaValid && String.IsNullOrWhiteSpace(employee.ResultSchema)) return "OutputChecks: SchemaValid needs a ResultSchema.";
            }

            if (employee.OutputChecks.GroupBy(c => c.Kind).Any(g => g.Count() > 1)) return "OutputChecks: each kind at most once.";
            return null;
        }

        /// <summary>
        /// The checks that apply to an employee's results: its own, and SchemaValid whenever it has a result schema.
        /// </summary>
        /// <param name="employee">Employee, or null.</param>
        /// <returns>The checks.</returns>
        public static List<StageOutputCheck> ChecksOf(Employee? employee)
        {
            List<StageOutputCheck> checks = employee == null ? new List<StageOutputCheck>() : employee.OutputChecks.ToList();
            if (employee != null && !String.IsNullOrWhiteSpace(employee.ResultSchema) && !checks.Any(c => c.Kind == StageOutputCheckKindEnum.SchemaValid))
                checks.Insert(0, new StageOutputCheck { Kind = StageOutputCheckKindEnum.SchemaValid });
            return checks;
        }

        /// <summary>
        /// The errors of a result against an employee's result schema, empty when it matches or there is no schema.
        /// </summary>
        /// <param name="employee">Employee, or null.</param>
        /// <param name="resultJson">The submitted result as JSON text.</param>
        /// <returns>Errors, each prefixed with resultSchema.</returns>
        public static List<string> CheckResult(Employee? employee, string? resultJson)
        {
            if (employee == null || String.IsNullOrWhiteSpace(employee.ResultSchema)) return new List<string>();
            if (JsonSchemaCheck.TryRead(employee.ResultSchema, out JsonSchemaNode? schema) != null || schema == null) return new List<string>();
            return JsonSchemaCheck.Check(schema, resultJson).Select(e => "resultSchema " + e).ToList();
        }

        /// <summary>
        /// The errors of an input against an employee's input schema, empty when it matches or there is no schema.
        /// </summary>
        /// <param name="employee">Employee, or null.</param>
        /// <param name="inputJson">The input as JSON text.</param>
        /// <returns>Errors, each prefixed with inputSchema.</returns>
        public static List<string> CheckInput(Employee? employee, string? inputJson)
        {
            if (employee == null || String.IsNullOrWhiteSpace(employee.InputSchema)) return new List<string>();
            if (JsonSchemaCheck.TryRead(employee.InputSchema, out JsonSchemaNode? schema) != null || schema == null) return new List<string>();
            return JsonSchemaCheck.Check(schema, inputJson).Select(e => "inputSchema " + e).ToList();
        }
    }
}
