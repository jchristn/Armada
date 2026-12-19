namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Give a tool server to an employee.
    /// </summary>
    [Description("Give a tool server to an employee")]
    public class ToolServerGrantCommand : BaseCommand<ToolServerGrantSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ToolServerGrantSettings settings, CancellationToken cancellationToken)
        {
            EmployeeToolGrant? grant = await PostAsync<EmployeeToolGrant>("/api/v1/employees/" + Uri.EscapeDataString(settings.Employee) + "/tool-grants", new ToolGrantRequest { ToolServerId = settings.ToolServer }).ConfigureAwait(false);
            if (grant == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(grant);
            else
            {
                AnsiConsole.MarkupLine("[green]Granted[/] " + Markup.Escape(grant.ToolServerName + " to " + settings.Employee));
                if (grant.EffectClass is ToolServerEffectClassEnum effect && effect != ToolServerEffectClassEnum.ReadOnly) AnsiConsole.MarkupLine("[dim]Its shadow runs do not get this server, because its effect is " + effect + ". The log of each run says so.[/]");
            }

            return 0;
        }
    }
}
