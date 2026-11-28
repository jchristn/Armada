namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Copy the host's current login, or a credential file on the host, into a login's directory and verify it. The
    /// source is never moved or edited.
    /// </summary>
    [Description("Copy the host's current login (or --file) into a runtime login, then verify")]
    public class RuntimeLoginImportCommand : RuntimeLoginCommandBase<RuntimeLoginImportSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginImportSettings settings, CancellationToken cancellationToken)
        {
            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            RuntimeLoginImportRequest request = String.IsNullOrWhiteSpace(settings.File)
                ? new RuntimeLoginImportRequest { Source = RuntimeLoginImportSourceEnum.CurrentLogin }
                : new RuntimeLoginImportRequest { Source = RuntimeLoginImportSourceEnum.CredentialFile, Path = settings.File.Trim() };
            RuntimeLogin? imported = await PostAsync<RuntimeLogin>(LoginPath(login.Id) + "/import", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(imported);
                return imported == null ? 1 : 0;
            }

            if (imported == null) return 1;
            AnsiConsole.MarkupLine("[green]Imported into[/] [bold]" + Markup.Escape(imported.Name) + "[/].");
            RuntimeLoginVerifyCommand.WriteResult(imported);
            return 0;
        }
    }
}
