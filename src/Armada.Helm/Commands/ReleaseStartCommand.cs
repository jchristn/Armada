namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Run the release pipeline for a vessel
    /// </summary>
    [Description("Run the release pipeline for a vessel")]
    public class ReleaseStartCommand : BaseCommand<ReleaseStartSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseStartSettings settings, CancellationToken cancellationToken)
        {
            Vessel vessel = EntityResolver.ResolveVessel((await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false)).Objects, settings.Vessel) ?? throw new ArgumentException("No vessel is named " + settings.Vessel + ".");
            ReleaseStartRequest request = new ReleaseStartRequest { VesselId = vessel.Id, EmployeeId = settings.Employee, Title = settings.Title };
            if (settings.DryRun)
            {
                ReleasePreview? preview = await PostAsync<ReleasePreview>("/api/v1/releases/preview", request).ConfigureAwait(false);
                if (preview == null) return 1;
                if (IsJsonMode(settings)) WriteResponseJson(preview);
                else
                {
                    List<Employee> employees = (await PostAsync<EnumerationResult<Employee>>("/api/v1/employees/enumerate", new EmployeeEnumerateRequest { MaxResults = 1000 }).ConfigureAwait(false))?.Objects ?? new List<Employee>();
                    ReleaseRendering.Write(preview, id => id == null ? "nobody" : employees.Find(e => e.Id == id)?.Name ?? id);
                }

                return preview.Ready ? 0 : 1;
            }

            ReleaseRun? run = await PostAsync<ReleaseRun>("/api/v1/releases/start", request).ConfigureAwait(false);
            if (run == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(run);
            else AnsiConsole.MarkupLine("[green]Started[/] " + run.ReleaseId + ". Nothing is built before a person approves the version: armada release status " + run.ReleaseId);
            return 0;
        }
    }
}
