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
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Track a discovered login and verify it. The directory is used in place, never moved.
    /// </summary>
    [Description("Track a discovered login and verify it")]
    public class RuntimeLoginAdoptCommand : RuntimeLoginCommandBase<RuntimeLoginAdoptSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginAdoptSettings settings, CancellationToken cancellationToken)
        {
            AgentRuntimeEnum runtime = AgentRuntimeEnum.ClaudeCode;
            if (settings.Runtime != null && !AgentRuntimeParser.TryParse(settings.Runtime, out runtime))
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(AgentRuntimeParser.DescribeInvalid(settings.Runtime)) + "[/]");
                return 1;
            }

            RuntimeLoginModeEnum mode = String.IsNullOrWhiteSpace(settings.ConfigDirectory) ? RuntimeLoginModeEnum.HostDefault : RuntimeLoginModeEnum.ConfigDirectory;
            if (settings.Mode != null && !RuntimeLoginModeParser.TryParse(settings.Mode, out mode))
            {
                HelmConsole.Error.MarkupLine("[red]--mode must be one of: " + Markup.Escape(RuntimeLoginModeParser.AcceptedValues) + ".[/]");
                return 1;
            }

            RuntimeLoginAdoptRequest request = new RuntimeLoginAdoptRequest
            {
                Name = settings.Name.Trim(),
                Runtime = runtime,
                HarborId = String.IsNullOrWhiteSpace(settings.Harbor) ? null : settings.Harbor.Trim(),
                Mode = mode,
                ConfigDirectory = String.IsNullOrWhiteSpace(settings.ConfigDirectory) ? null : settings.ConfigDirectory.Trim()
            };

            RuntimeLogin? login = await PostAsync<RuntimeLogin>("/api/v1/runtime-logins/adopt", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(login);
                return login == null ? 1 : 0;
            }

            if (login == null) return 1;
            AnsiConsole.MarkupLine("[green]Runtime login adopted:[/] [bold]" + Markup.Escape(login.Name) + "[/] [dim](" + Markup.Escape(login.Id) + ")[/]");
            RuntimeLoginVerifyCommand.WriteResult(login);
            return 0;
        }
    }
}
