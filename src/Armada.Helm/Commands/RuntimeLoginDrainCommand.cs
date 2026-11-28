namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Stop new missions on a runtime login and report what still runs on it.
    /// </summary>
    [Description("Stop new missions on a runtime login and report what still runs")]
    public class RuntimeLoginDrainCommand : RuntimeLoginCommandBase<RuntimeLoginIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginIdSettings settings, CancellationToken cancellationToken)
        {
            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            RuntimeLoginDrainResult? result = await PostAsync<RuntimeLoginDrainResult>(LoginPath(login.Id) + "/drain", new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(result);
                return result == null ? 1 : 0;
            }

            if (result == null) return 1;
            AnsiConsole.MarkupLine("[green]Draining[/] [bold]" + Markup.Escape(login.Name) + "[/]: no new missions start on it.");
            if (result.Idle)
                AnsiConsole.MarkupLine("  Nothing runs on it now; sign-in, import, key rotation and removal can proceed.");
            else
                AnsiConsole.MarkupLine("  " + Math.Max(result.RunningMissionCount, result.RunningMissionIds.Count).ToString(System.Globalization.CultureInfo.InvariantCulture) + " mission(s) still running: "
                    + Markup.Escape(String.Join(", ", result.RunningMissionIds)) + ". They finish on this login; run drain again to check.");
            AnsiConsole.MarkupLine("  Reactivate with [green]armada runtime-login update " + Markup.Escape(login.Id) + " --active true[/].");
            return 0;
        }
    }
}
