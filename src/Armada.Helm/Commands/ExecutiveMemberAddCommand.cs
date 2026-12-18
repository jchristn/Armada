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
    /// Let a person talk to an executive, or change whether that person may approve.
    /// </summary>
    [Description("Let a person talk to an executive")]
    public class ExecutiveMemberAddCommand : ExecutiveMemberCommandBase<ExecutiveMemberAddSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveMemberAddSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            string userId = await ReadUserIdAsync(settings.User).ConfigureAwait(false);
            OfficeMember? member = await PutAsync<OfficeMember>(OfficeOf(executive) + "/members/" + Uri.EscapeDataString(userId), new OfficeMemberRequest { CanApprove = settings.CanApprove }).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(member);
            else AnsiConsole.MarkupLine("[green]" + Markup.Escape(settings.User) + " may talk to " + Markup.Escape(executive.Name) + "[/]" + (settings.CanApprove ? " and answer what it asks." : ". They may not approve; use --can-approve for that."));
            return 0;
        }
    }
}
