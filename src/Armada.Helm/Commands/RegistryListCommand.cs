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
            foreach (string column in new[] { "Id", "Name", "Kind", "Address", "Packages", "Key ends", "Key" }) table.AddColumn(column);
            foreach (PackageRegistry registry in registries)
                table.AddRow(registry.Id, Markup.Escape(registry.Name) + (registry.Enabled ? "" : " [dim](off)[/]"), registry.Kind.ToString(), Markup.Escape(registry.Url), Markup.Escape(String.Join(", ", registry.Packages.Select(package => package.Package))),
                    registry.Key?.ExpiresUtc?.ToLocalTime().ToString("yyyy-MM-dd") ?? "-", registry.Key == null ? "none needed" : registry.KeyState == RegistryKeyStateEnum.Suspect ? "[red]refused[/]" : registry.Key.Window == RegistryKeyWindowEnum.Expired ? "[red]ended[/]" : registry.KeyState.ToString());
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
