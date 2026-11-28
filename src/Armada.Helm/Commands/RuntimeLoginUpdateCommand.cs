namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Update a runtime login. Options left out keep their values; the API key is changed with <c>set-key</c>.
    /// </summary>
    [Description("Update a runtime login")]
    public class RuntimeLoginUpdateCommand : RuntimeLoginCommandBase<RuntimeLoginUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginUpdateSettings settings, CancellationToken cancellationToken)
        {
            RuntimeLoginRequest request = new RuntimeLoginRequest();
            if (settings.Mode != null)
            {
                if (!RuntimeLoginModeParser.TryParse(settings.Mode, out RuntimeLoginModeEnum mode))
                {
                    HelmConsole.Error.MarkupLine("[red]--mode must be one of: " + Markup.Escape(RuntimeLoginModeParser.AcceptedValues) + ".[/]");
                    return 1;
                }

                request.Mode = mode;
            }

            if (settings.Name != null) request.Name = settings.Name.Trim();
            if (settings.ConfigDirectory != null) request.ConfigDirectory = settings.ConfigDirectory.Trim();
            if (settings.Notes != null) request.Notes = settings.Notes.Trim();
            request.MaxConcurrentMissions = settings.MaxConcurrentMissions;
            request.Active = settings.Active;

            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            RuntimeLogin? updated = await PutAsync<RuntimeLogin>(LoginPath(login.Id), request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(updated);
                return updated == null ? 1 : 0;
            }

            if (updated == null) return 1;
            AnsiConsole.MarkupLine("[green]Runtime login updated:[/] [bold]" + Markup.Escape(updated.Name) + "[/] [dim](" + Markup.Escape(updated.Id) + ")[/] "
                + RuntimeLoginRendering.StatusMarkup(updated.Status));
            if (updated.Status == RuntimeLoginStatusEnum.Unverified)
                AnsiConsole.MarkupLine("  Verify it with [green]armada runtime-login verify " + Markup.Escape(updated.Id) + "[/].");
            return 0;
        }
    }
}
