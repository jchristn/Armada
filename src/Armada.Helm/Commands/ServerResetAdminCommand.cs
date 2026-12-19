namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Data.Common;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// The way back in for an administrator who lost the password when nobody else can set a new one. It writes the
    /// database itself, so it needs the account the Admiral runs as, on the Admiral's computer, and a person at a terminal.
    /// </summary>
    [Description("Give an administrator who lost the password a one-time sign-in code, on the Admiral's computer")]
    public class ServerResetAdminCommand : BaseCommand<ServerResetAdminSettings>
    {
        private static readonly string[] _RunVariables = new[] { "ARMADA_MCP_TOKEN", "ARMADA_MCP_URL" };

        /// <inheritdoc />
        protected override LocalOnlyCommandInfo? LocalOnly
        {
            get { return new LocalOnlyCommandInfo("server reset-admin", "it writes the Admiral's database, as the account the Admiral runs as"); }
        }

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ServerResetAdminSettings settings, CancellationToken cancellationToken)
        {
            GetTarget();
            if (Array.Exists(_RunVariables, name => !String.IsNullOrEmpty(Environment.GetEnvironmentVariable(name))))
            {
                HelmConsole.Error.MarkupLine("[red]A captain's run cannot reset an administrator.[/] Nothing was changed.");
                return 1;
            }

            if (IsJsonMode(settings) || Console.IsOutputRedirected || !HelmSecretInput.CanPrompt())
            {
                HelmConsole.Error.MarkupLine("[red]This shows a sign-in code, so it needs a person at a terminal:[/] not --json, and no pipe. Nothing was changed.");
                return 1;
            }

            AnsiConsole.MarkupLine("The administrator's password stops working and every session of that account ends. You get a code that signs in once, and then choose a new password. Tokens and running work stay.");
            if (!AnsiConsole.Confirm("[bold]Reset the administrator's sign-in?[/]", false))
            {
                AnsiConsole.MarkupLine("[dim]Nothing was changed.[/]");
                return 1;
            }

            FirstSignIn reset;
            try
            {
                string path = ArmadaSettings.DefaultSettingsPath;
                ArmadaSettings armada = ArmadaSettings.Parse(File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false) : "{}");
                armada.SettingsFilePath = path;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                using (DatabaseDriver driver = DatabaseDriverFactory.Create(armada.Database, logging))
                    reset = await new FirstCredentialService(driver, logging, armada.DataDirectory).ResetAsync(settings.Email, Environment.UserName, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is DbException || ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidOperationException || ex is KeyNotFoundException)
            {
                HelmConsole.Error.MarkupLine("[red]The sign-in was not reset:[/] " + Markup.Escape(ex.Message));
                if (ex is DbException || ex is UnauthorizedAccessException) HelmConsole.Error.MarkupLine("Run this as the account the Admiral runs as, on its computer.");
                return 1;
            }

            AnsiConsole.MarkupLine("[green]Reset:[/] " + Markup.Escape(reset.Email));
            AnsiConsole.MarkupLine("One-time sign-in code: [bold]" + Markup.Escape(reset.Code!) + "[/]");
            AnsiConsole.MarkupLine("It works once, within 24 hours. Run [green]armada login --code[/], or choose [green]One-time code[/] on the sign-in page of the dashboard.");
            return 0;
        }
    }
}
