namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Spectre.Console;

    /// <summary>
    /// Writes an employee's envelopes as two tables: what is configured, and what its own record shows.
    /// </summary>
    internal static class EmployeeEnvelopeRendering
    {
        internal static void Write(EmployeeEnvelopeView view)
        {
            ArgumentNullException.ThrowIfNull(view);
            Table configured = new Table().Title("Configured").AddColumns("Scope", "Files", "Steps", "Context", "Needs", "Set from");
            foreach (EmployeeEnvelope envelope in view.Configured)
            {
                configured.AddRow(Markup.Escape(EnvelopeScopes.Describe(envelope)), Number(envelope.MaxFiles), Number(envelope.MaxSteps), Number(envelope.MaxContextTokens),
                    Markup.Escape(String.Join(", ", envelope.Capabilities)), envelope.Source.ToString());
            }

            if (view.Configured.Count == 0) AnsiConsole.MarkupLine(Markup.Escape(view.EmployeeName) + " has no envelope: no slice is too large for it. Set one with [bold]armada employee envelope set[/].");
            else AnsiConsole.Write(configured);
            if (view.Measured.Count == 0) return;
            Table measured = new Table().Title("Measured (advice until accepted)").AddColumns("Scope", "Files", "Steps", "Context", "Samples", "Accepted");
            foreach (EnvelopeMeasurement row in view.Measured)
            {
                measured.AddRow(Markup.Escape((row.Duty?.ToString() ?? "every duty") + ", " + (row.Tier?.ToString() ?? "any tier")), Number(row.MaxFiles), Number(row.MaxSteps), Number(row.MaxContextTokens),
                    row.FirstPassCount + " of " + row.SampleCount, row.Accepted ? "yes" : "no");
            }

            AnsiConsole.Write(measured);
            foreach (EnvelopeMeasurement row in view.Measured) AnsiConsole.MarkupLine("[dim]" + Markup.Escape((row.Duty?.ToString() ?? "every duty") + ", " + (row.Tier?.ToString() ?? "any tier") + ": " + row.Summary) + "[/]");
        }

        private static string Number(int? value)
        {
            return value.HasValue ? value.Value.ToString("N0", CultureInfo.InvariantCulture) : "-";
        }
    }
}
