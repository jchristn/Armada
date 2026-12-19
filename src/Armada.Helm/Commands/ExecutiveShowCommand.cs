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
    /// Show one executive with what it may do without asking.
    /// </summary>
    [Description("Show an executive and what it may do without asking")]
    public class ExecutiveShowCommand : ExecutiveCommandBase<EmployeeNameSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeNameSettings settings, CancellationToken cancellationToken)
        {
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(executive);
                return 0;
            }

            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(executive.Name) + "[/] [dim](" + Markup.Escape(executive.Id) + ")[/] " + executive.Status);
            if (!String.IsNullOrEmpty(executive.Title)) AnsiConsole.MarkupLine(Markup.Escape(executive.Title));
            if (!String.IsNullOrEmpty(executive.Description)) AnsiConsole.MarkupLine(Markup.Escape(executive.Description));
            AnsiConsole.MarkupLine("Answers to " + Markup.Escape((await ReadNamesAsync(new[] { executive.OwnerUserId }).ConfigureAwait(false)).Of(executive.OwnerUserId) ?? "everyone in the tenant, until an administrator names an owner"));
            await WriteNextWakeAsync(executive).ConfigureAwait(false);
            AuthorityPreview? preview = await PostAsync<AuthorityPreview>(PathOf(executive) + "/authority/preview", new AuthorityPreviewRequest()).ConfigureAwait(false);
            if (preview != null) AuthorityRendering.Write(preview);
            return 0;
        }
    }
}
