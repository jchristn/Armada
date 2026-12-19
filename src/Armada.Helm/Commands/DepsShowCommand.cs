namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show which vessels of a fleet use what another vessel publishes.
    /// </summary>
    [Description("Show which vessels of a fleet use what another vessel publishes")]
    public class DepsShowCommand : BaseCommand<DepsShowSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, DepsShowSettings settings, CancellationToken cancellationToken)
        {
            Fleet? fleet = EntityResolver.ResolveFleet(await EnumerateAllAsync<Fleet>("/api/v1/fleets/enumerate").ConfigureAwait(false) ?? new List<Fleet>(), settings.Fleet);
            if (fleet == null)
            {
                AnsiConsole.MarkupLine("[red]Fleet not found:[/] " + Markup.Escape(settings.Fleet));
                return 1;
            }

            string path = "/api/v1/fleets/" + Uri.EscapeDataString(fleet.Id) + "/dependencies";
            FleetDependencyScanResult? scan = settings.Scan ? await PostAsync<FleetDependencyScanResult>(path + "/scan", new { }).ConfigureAwait(false) : null;
            List<FleetDependency> rows = await EnumerateAllAsync<FleetDependency>(path + "/enumerate").ConfigureAwait(false) ?? new List<FleetDependency>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(rows);
                return 0;
            }

            foreach (string unread in scan?.Unread ?? new List<string>()) AnsiConsole.MarkupLine("[gold1]Not read:[/] " + Markup.Escape(unread));
            if (rows.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No vessel of this fleet uses what another publishes.[/]" + (settings.Scan ? "" : " Add [green]--scan[/] to read the manifests first."));
                return 0;
            }

            Table table = TableRenderer.CreateTable("Dependencies of " + fleet.Name + " (" + rows.Count + ")", null);
            foreach (string column in new[] { "Vessel", "Uses", "Version", "Published by", "Manifest", "Circle" }) table.AddColumn(column);
            foreach (FleetDependency row in rows)
                table.AddRow(Markup.Escape(row.VesselName ?? row.VesselId), Markup.Escape(row.PackageName), Markup.Escape(row.VersionSpec ?? "-"), Markup.Escape(row.PublisherVesselName ?? "another vessel"), Markup.Escape(row.ManifestPath), row.InCycle ? "[gold1]yes[/]" : "");
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
