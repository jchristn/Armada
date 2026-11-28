namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Print the commands that sign a runtime login in on its host. Armada never runs them; the operator does, then
    /// verifies.
    /// </summary>
    [Description("Print the commands that sign a runtime login in on its host")]
    public class RuntimeLoginSignInCommand : RuntimeLoginCommandBase<RuntimeLoginIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginIdSettings settings, CancellationToken cancellationToken)
        {
            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            RuntimeLoginSignIn? signIn = await GetAsync<RuntimeLoginSignIn>(LoginPath(login.Id) + "/sign-in").ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(signIn);
                return signIn == null ? 1 : 0;
            }

            if (signIn == null) return 1;
            RuntimeLoginRendering.WriteSignIn(signIn, RuntimeLoginRendering.CommandArgument(login.Name));
            AnsiConsole.MarkupLine("Then check it:");
            RuntimeLoginRendering.WriteCommand("armada runtime-login verify " + RuntimeLoginRendering.CommandArgument(login.Name));
            return 0;
        }
    }
}
