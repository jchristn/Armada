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
    /// Ask a package registry about a version, without pushing anything
    /// </summary>
    [Description("Ask a package registry about a version, without pushing anything")]
    public class RegistryProbeCommand : BaseCommand<RegistryProbeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RegistryProbeSettings settings, CancellationToken cancellationToken)
        {
            PackageRegistry registry = RegistryFields.Find(await EnumerateAllAsync<PackageRegistry>("/api/v1/registries/enumerate").ConfigureAwait(false) ?? new List<PackageRegistry>(), settings.Registry);
            RegistryProbeResult? result = await PostAsync<RegistryProbeResult>("/api/v1/registries/" + Uri.EscapeDataString(registry.Id) + "/probe", new RegistryProbeRequest { Package = settings.Package ?? "", Version = settings.Version ?? "" }).ConfigureAwait(false);
            if (result == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(result);
            else AnsiConsole.MarkupLine("[bold]" + result.State + "[/] " + Markup.Escape(result.Message) + (result.Digest == null ? "" : " Digest: " + Markup.Escape(result.Digest)));
            return result.State == RegistryVersionStateEnum.Unreachable || result.State == RegistryVersionStateEnum.NeedsCredential ? 1 : 0;
        }
    }
}
