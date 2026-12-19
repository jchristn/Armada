namespace Armada.Helm.Commands
{
    using System;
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
    /// Add a package registry that vessels publish to
    /// </summary>
    [Description("Add a package registry that vessels publish to")]
    public class RegistryAddCommand : BaseCommand<RegistryAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RegistryAddSettings settings, CancellationToken cancellationToken)
        {
            if (!Enum.TryParse(settings.Kind, true, out RegistryKindEnum kind) || !Enum.IsDefined(kind)) throw new ArgumentException("--kind is one of " + String.Join(", ", Enum.GetNames<RegistryKindEnum>()) + ".");
            Vessel? vessel = settings.Vessel == null ? null : EntityResolver.ResolveVessel((await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false)).Objects, settings.Vessel) ?? throw new ArgumentException("No vessel is named " + settings.Vessel + ".");
            PackageRegistry registry = new PackageRegistry { Name = settings.Name, Kind = kind, Url = settings.Url };
            RegistryFields.Apply(registry, settings, vessel);
            PackageRegistry? created = await PostAsync<PackageRegistry>("/api/v1/registries", registry).ConfigureAwait(false);
            if (created == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(created);
            else AnsiConsole.MarkupLine("[green]Added[/] " + Markup.Escape(created.Name) + " (" + created.Id + "). Grant its secret to the employee that publishes: armada secret grant.");
            return 0;
        }
    }
}
