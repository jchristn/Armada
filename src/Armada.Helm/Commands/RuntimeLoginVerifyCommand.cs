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
    using Armada.Helm.Rendering;

    /// <summary>
    /// Probe a runtime login on its host now and print what was observed.
    /// </summary>
    [Description("Verify a runtime login on its host now")]
    public class RuntimeLoginVerifyCommand : RuntimeLoginCommandBase<RuntimeLoginIdSettings>
    {
        #region Public-Methods

        /// <inheritdoc />
        protected override async Task<int> RunAsync(CommandContext context, RuntimeLoginIdSettings settings, CancellationToken cancellationToken)
        {
            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            RuntimeLogin? verified = await PostAsync<RuntimeLogin>(LoginPath(login.Id) + "/verify", new { }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(verified);
                return verified == null ? 1 : 0;
            }

            if (verified == null) return 1;
            WriteResult(verified);
            return verified.Status == RuntimeLoginStatusEnum.SignedIn ? RuntimeLoginExitCodes.Success : RuntimeLoginExitCodes.NotSignedIn;
        }

        /// <summary>
        /// Print the outcome of a verification, with the next step when the login is not signed in.
        /// </summary>
        /// <param name="login">The verified login.</param>
        /// <exception cref="ArgumentNullException">When login is null.</exception>
        public static void WriteResult(RuntimeLogin login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            string account = String.IsNullOrEmpty(login.AccountEmail) ? "" : " as " + login.AccountEmail;
            AnsiConsole.MarkupLine(Markup.Escape(login.Name) + ": " + RuntimeLoginRendering.StatusMarkup(login.Status) + Markup.Escape(account)
                + (String.IsNullOrEmpty(login.StatusDetail) ? "" : " [dim](" + Markup.Escape(login.StatusDetail) + ")[/]"));
            if (login.Status == RuntimeLoginStatusEnum.SignedOut || login.Status == RuntimeLoginStatusEnum.Expired || login.Status == RuntimeLoginStatusEnum.Unverified)
                AnsiConsole.MarkupLine("  Sign in with the commands from [green]armada runtime-login sign-in " + Markup.Escape(login.Id) + "[/], then verify again.");
            else if (login.Status == RuntimeLoginStatusEnum.Unreachable)
                AnsiConsole.MarkupLine("  The login's host did not answer. Check that its Harbor is connected, then verify again.");
        }

        #endregion
    }
}
