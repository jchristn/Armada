namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Cancel a one-time wake that still waits.
    /// </summary>
    [Description("Cancel a one-time wake that still waits")]
    public class WakeCancelCommand : BaseCommand<WakeCancelSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, WakeCancelSettings settings, CancellationToken cancellationToken)
        {
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Cancel wake " + settings.Id.Trim() + "?",
                "It does not wake its employee. Nothing else changes.")) return 1;

            Wake? wake = await PostAsync<Wake>("/api/v1/wakes/" + Uri.EscapeDataString(settings.Id.Trim()) + "/cancel", new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(wake);
                return 0;
            }

            if (wake == null) return 1;
            AnsiConsole.MarkupLine("[green]" + Markup.Escape(wake.Id) + "[/] is cancelled.");
            return 0;
        }
    }
}
