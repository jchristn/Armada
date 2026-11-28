namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// <c>armada runtime-login open-terminal &lt;login&gt;</c>: ask the login's host (its Harbor, or the Admiral when
    /// <c>RuntimeLogins.AdmiralOpensSignInTerminal</c> is on) to open a terminal in the login's directory with the sign-in
    /// command typed (<c>POST /api/v1/runtime-logins/{id}/open-terminal</c>). When the host cannot, it prints why and the
    /// command to run by hand.
    /// </summary>
    [Description("Open a sign-in terminal on the login's host with the command ready")]
    public class RuntimeLoginOpenTerminalCommand : RuntimeLoginCommandBase<RuntimeLoginIdSettings>
    {
        /// <summary>
        /// Execute the command.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>0 when a terminal opened, 1 when the login is unknown or the host could not open one.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginIdSettings settings, CancellationToken cancellationToken)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            RuntimeLoginTerminalResult? result = await PostAsync<RuntimeLoginTerminalResult>(LoginPath(login.Id) + "/open-terminal", new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(result);
                return result != null && result.Opened ? 0 : 1;
            }

            if (result != null && result.Opened)
            {
                AnsiConsole.MarkupLine("[green]A terminal opened[/] on the host of [bold]" + Markup.Escape(login.Name) + "[/]. Finish the sign-in there, then run [green]armada runtime-login verify " + Markup.Escape(login.Id) + "[/].");
                return 0;
            }

            string reason = !String.IsNullOrEmpty(result?.Message) ? result!.Message! : "The host could not open a terminal.";
            HelmConsole.Error.MarkupLine("[gold1]" + Markup.Escape(reason) + "[/]");
            if (!String.IsNullOrEmpty(result?.Command))
            {
                HelmConsole.Error.MarkupLine("Run this on the login's host instead:");
                HelmConsole.Error.WriteLine("    " + result!.Command);
            }
            else
            {
                HelmConsole.Error.MarkupLine("Print the command to run by hand with [green]armada runtime-login sign-in " + Markup.Escape(login.Id) + "[/].");
            }

            return 1;
        }
    }
}
