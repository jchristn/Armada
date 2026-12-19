namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Publishing;
    using Armada.Tui.Widgets;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// List package registries and how their keys stand
    /// </summary>
    [Description("List package registries and how their keys stand")]
    public class RegistryListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<PackageRegistry> registries = await EnumerateAllAsync<PackageRegistry>("/api/v1/registries/enumerate").ConfigureAwait(false) ?? new List<PackageRegistry>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(registries);
                return 0;
            }

            if (registries.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]No registries.[/] Add one with [green]armada registry add <name> --kind <kind> --url <url>[/].");
                return 0;
            }

            Table table = TableRenderer.CreateTable("Registries (" + registries.Count + ")", null);
            bool wide = AnsiConsole.Profile.Width >= 120;
            table.AddColumn(ListNotes.NamedColumn("Registry", registries.Select(r => r.Id)));
            foreach (string column in wide ? new[] { "Kind", "Packages", "Key", "Address" } : new[] { "Kind", "Packages", "Key" }) table.AddColumn(column);
            foreach (PackageRegistry registry in registries)
            {
                string key = PublishingText.Key(OrganizationWords.English, registry, DateTime.UtcNow, out StatusSeverityEnum severity);
                List<string> cells = new List<string>
                {
                    ListNotes.Named(registry.Name + (registry.Enabled ? "" : " (off)"), registry.Id), Markup.Escape(PublishingText.Kind(OrganizationWords.English, registry.Kind)), Markup.Escape(PublishingText.Packages(registry)),
                    severity == StatusSeverityEnum.Error ? "[red]" + Markup.Escape(key) + "[/]" : severity == StatusSeverityEnum.Warning ? "[gold1]" + Markup.Escape(key) + "[/]" : Markup.Escape(key)
                };
                if (wide) cells.Add(Markup.Escape(registry.Url));
                table.AddRow(cells.ToArray());
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
