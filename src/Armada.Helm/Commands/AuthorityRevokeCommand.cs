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
    /// Take one authority item back.
    /// </summary>
    [Description("Take authority back, with everything handed down from it")]
    public class AuthorityRevokeCommand : EmployeeCommandBase<AuthorityRevokeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AuthorityRevokeSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null) return 1;
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Take this authority back from " + employee.Name + "?",
                "It asks first from its next act on. What it passed on to others stops too.")) return 1;

            AuthorityItem? revoked = await DeleteWithResultAsync<AuthorityItem>(PathOf(employee) + "/authority/" + Uri.EscapeDataString(settings.Id)).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(revoked);
            else AnsiConsole.MarkupLine("[green]Taken back.[/] " + Markup.Escape(employee.Name) + " asks you first from its next act on. What it had passed on to others stops too.");
            return 0;
        }
    }
}
