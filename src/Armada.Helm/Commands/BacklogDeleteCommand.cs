namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Deletes a backlog item.
    /// </summary>
    [Description("Delete a backlog item")]
    public sealed class BacklogDeleteCommand : BaseCommand<BacklogDeleteCommand.Settings>
    {
        /// <summary>
        /// Settings for deleting a backlog item.
        /// </summary>
        public sealed class Settings : OutputSettings
        {
            /// <summary>
            /// Gets or sets the backlog item identifier or title.
            /// </summary>
            [Description("Backlog item ID (obj_) or title")]
            [CommandArgument(0, "<backlog>")]
            public string Backlog { get; set; } = String.Empty;

            /// <summary>
            /// Go ahead without asking.
            /// </summary>
            [Description("Do not ask (required without a terminal, and with --json)")]
            [CommandOption("--yes|-y")]
            public bool Yes { get; set; } = false;
        }

        /// <summary>
        /// Executes the backlog delete command.
        /// </summary>
        public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
        {
            await EnsureServerAsync().ConfigureAwait(false);
            Objective? objective = await CallAsync(client => BacklogCommandSupport.ResolveBacklogItemAsync(client, settings.Backlog, cancellationToken)).ConfigureAwait(false);
            if (objective == null)
            {
                HelmConsole.Error.MarkupLine("[red]Backlog item not found:[/] " + Markup.Escape(settings.Backlog));
                return 1;
            }

            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Delete backlog item " + objective.Title + "?",
                "Its description and its links to voyages and missions go with it. The voyages and missions stay.")) return 1;

            await CallAsync(client => client.Objectives.DeleteAsync(objective.Id, cancellationToken)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(new { deleted = objective.Id });
                return 0;
            }

            AnsiConsole.MarkupLine("[gold1]Backlog item deleted:[/] [bold]" + Markup.Escape(objective.Title) + "[/] [dim](" + Markup.Escape(objective.Id) + ")[/]");
            return 0;
        }
    }
}
