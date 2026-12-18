namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Write the organization, or one subtree, as an organization manifest.
    /// </summary>
    [Description("Write the organization as a manifest (YAML)")]
    public class OrgExportCommand : EmployeeCommandBase<OrgExportSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgExportSettings settings, CancellationToken cancellationToken)
        {
            List<string> parts = new List<string>();
            if (!String.IsNullOrWhiteSpace(settings.Name))
            {
                Employee? top = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
                if (top == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                    return 1;
                }

                parts.Add("employeeId=" + Uri.EscapeDataString(top.Id));
            }

            if (!String.IsNullOrWhiteSpace(settings.ManifestName)) parts.Add("name=" + Uri.EscapeDataString(settings.ManifestName));
            ManifestExport? export = await GetAsync<ManifestExport>("/api/v1/organization/manifest" + (parts.Count > 0 ? "?" + String.Join("&", parts) : "")).ConfigureAwait(false);
            if (export == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteJson(export);
                return 0;
            }

            if (String.IsNullOrWhiteSpace(settings.Out))
            {
                Console.Out.Write(export.Text);
                return 0;
            }

            await File.WriteAllTextAsync(settings.Out, export.Text, cancellationToken).ConfigureAwait(false);
            AnsiConsole.MarkupLine("[green]Wrote[/] " + export.EmployeeCount + " employee(s) to " + Markup.Escape(settings.Out) + ".");
            foreach (string note in export.Notes) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(note) + "[/]");
            return 0;
        }
    }
}
