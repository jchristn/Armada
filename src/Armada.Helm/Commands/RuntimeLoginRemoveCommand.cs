namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Delete a runtime login. Bound captains move to <c>--replacement</c> or return to the host default login with
    /// <c>--unbind</c>; with neither, the Admiral refuses and names them. Without a terminal, <c>--yes</c> is required.
    /// </summary>
    [Description("Remove a runtime login (--replacement or --unbind for bound captains)")]
    public class RuntimeLoginRemoveCommand : RuntimeLoginCommandBase<RuntimeLoginRemoveSettings>
    {
        /// <inheritdoc />
        protected override async Task<int> RunAsync(CommandContext context, RuntimeLoginRemoveSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Unbind && !String.IsNullOrWhiteSpace(settings.Replacement))
            {
                HelmConsole.Error.MarkupLine("[red]Use --replacement or --unbind, not both.[/]");
                return 1;
            }

            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;

            List<string> query = new List<string>();
            string effect = "Captains bound to it, if any, block the removal.";
            if (!String.IsNullOrWhiteSpace(settings.Replacement))
            {
                RuntimeLogin? replacement = await RequireLoginAsync(settings.Replacement).ConfigureAwait(false);
                if (replacement == null) return 1;
                query.Add("replacementLoginId=" + Uri.EscapeDataString(replacement.Id));
                effect = "Its captains move to " + replacement.Name + ".";
            }
            else if (settings.Unbind)
            {
                query.Add("unbind=true");
                effect = "Its captains return to the host default login.";
            }

            if (!settings.Yes && !IsJsonMode(settings)
                && !ConfirmOrExplain("Remove runtime login [bold]" + Markup.Escape(login.Name) + "[/]? " + Markup.Escape(effect), "remove runtime login " + login.Name))
                return RuntimeLoginExitCodes.Failed;

            string path = LoginPath(login.Id) + (query.Count == 0 ? "" : "?" + String.Join("&", query));
            RuntimeLoginDeleteResult? result = await DeleteWithResultAsync<RuntimeLoginDeleteResult>(path).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(result);
                return 0;
            }

            AnsiConsole.MarkupLine("[green]Runtime login removed:[/] " + Markup.Escape(login.Name));
            if (result != null && result.CaptainIds.Count > 0)
            {
                AnsiConsole.MarkupLine("  " + result.CaptainIds.Count + " captain(s) "
                    + (result.ReplacementLoginId != null ? "moved to " + Markup.Escape(result.ReplacementLoginId) : "now use the host default login")
                    + ": " + Markup.Escape(String.Join(", ", result.CaptainIds)));
            }

            return 0;
        }
    }
}
