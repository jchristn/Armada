namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Remove a package registry from Armada
    /// </summary>
    [Description("Remove a package registry from Armada")]
    public class RegistryRemoveCommand : BaseCommand<RegistryIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RegistryIdSettings settings, CancellationToken cancellationToken)
        {
            PackageRegistry registry = RegistryFields.Find(await EnumerateAllAsync<PackageRegistry>("/api/v1/registries/enumerate").ConfigureAwait(false) ?? new List<PackageRegistry>(), settings.Registry);
            await DeleteAsync("/api/v1/registries/" + Uri.EscapeDataString(registry.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { Removed = registry.Id });
            else AnsiConsole.MarkupLine("[green]Removed[/] " + Markup.Escape(registry.Name) + ". What was published there stays.");
            return 0;
        }
    }
}
