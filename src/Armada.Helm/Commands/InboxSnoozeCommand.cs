namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Hide one item of the inbox from the caller for a while.
    /// </summary>
    [Description("Hide an inbox item from you for a while")]
    public class InboxSnoozeCommand : BaseCommand<InboxSnoozeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InboxSnoozeSettings settings, CancellationToken cancellationToken)
        {
            InboxSnooze? snooze = await PostAsync<InboxSnooze>("/api/v1/inbox/" + Uri.EscapeDataString(settings.Id) + "/snooze", new InboxSnoozeRequest { Minutes = settings.Minutes }).ConfigureAwait(false);
            if (snooze == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(snooze);
            else AnsiConsole.MarkupLine(settings.Minutes == 0 ? "[green]It shows again.[/]" : "[green]Hidden from you[/] until " + snooze.UntilUtc.ToString("yyyy-MM-dd HH:mm") + " UTC. Everyone else still sees it.");
            return 0;
        }
    }
}
