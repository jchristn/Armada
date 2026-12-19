namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Remove a team connection.
    /// </summary>
    [Description("Remove a team connection")]
    public class OrgDisconnectCommand : BaseCommand<OrgDisconnectSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgDisconnectSettings settings, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(settings.Id))
            {
                HelmConsole.Error.MarkupLine("[red]Name the team connection (tcn_ prefix).[/]");
                return 1;
            }

            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Disconnect " + settings.Id.Trim() + "?",
                "The two teams can no longer reach each other through it.")) return 1;

            await DeleteAsync("/api/v1/team-connections/" + Uri.EscapeDataString(settings.Id.Trim())).ConfigureAwait(false);
            if (!IsJsonMode(settings)) AnsiConsole.MarkupLine("[green]Disconnected[/] " + Markup.Escape(settings.Id.Trim()));
            return 0;
        }
    }
}
