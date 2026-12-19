namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Change a package registry
    /// </summary>
    [Description("Change a package registry")]
    public class RegistryUpdateCommand : BaseCommand<RegistryUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RegistryUpdateSettings settings, CancellationToken cancellationToken)
        {
            Vessel? vessel = settings.Vessel == null ? null : EntityResolver.ResolveVessel((await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false)).Objects, settings.Vessel) ?? throw new ArgumentException("No vessel is named " + settings.Vessel + ".");
            PackageRegistry registry = RegistryFields.Find(await EnumerateAllAsync<PackageRegistry>("/api/v1/registries/enumerate").ConfigureAwait(false) ?? new List<PackageRegistry>(), settings.Registry);
            registry.Name = settings.Name ?? registry.Name;
            registry.Url = settings.Url ?? registry.Url;
            registry.Enabled = settings.Enabled ?? registry.Enabled;
            RegistryFields.Apply(registry, settings, vessel);
            PackageRegistry? updated = await PutAsync<PackageRegistry>("/api/v1/registries/" + Uri.EscapeDataString(registry.Id), registry).ConfigureAwait(false);
            if (updated == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(updated);
            else AnsiConsole.MarkupLine("[green]Changed[/] " + Markup.Escape(updated.Name) + ".");
            return 0;
        }
    }
}
