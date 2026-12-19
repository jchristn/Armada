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
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Take a person out of an office.
    /// </summary>
    [Description("Take a person out of an office")]
    public class ExecutiveMemberRemoveCommand : ExecutiveMemberCommandBase<ExecutiveMemberRemoveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveMemberRemoveSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            string userId = await ReadUserIdAsync(settings.User).ConfigureAwait(false);
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Take " + settings.User + " out of the office of " + executive.Name + "?",
                "The person may no longer talk to it. The conversations they started stay, and take no more messages.")) return 1;

            await DeleteAsync(OfficeOf(executive) + "/members/" + Uri.EscapeDataString(userId)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(new { EmployeeId = executive.Id, UserId = userId, Removed = true });
            else AnsiConsole.MarkupLine("[green]" + Markup.Escape(settings.User) + " may no longer talk to " + Markup.Escape(executive.Name) + ".[/]");
            return 0;
        }
    }
}
