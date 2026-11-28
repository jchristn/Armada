namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Set or rotate an API-key login's key. The key is read from standard input only (a hidden prompt on a terminal,
    /// or piped input), never from an argument, and is never printed; the reply carries only its last four characters.
    /// </summary>
    [Description("Set an API-key login's key from standard input (never an argument)")]
    public class RuntimeLoginSetKeyCommand : RuntimeLoginCommandBase<RuntimeLoginIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginIdSettings settings, CancellationToken cancellationToken)
        {
            string? key = HelmSecretInput.Read("API key for " + settings.Login + " (input hidden):");
            if (key == null)
            {
                HelmConsole.Error.MarkupLine("[red]No API key on standard input. Pipe it in, for example: armada runtime-login set-key " + Markup.Escape(settings.Login) + " < key.txt[/]");
                return 1;
            }

            RuntimeLogin? login = await RequireLoginAsync(settings.Login).ConfigureAwait(false);
            if (login == null) return 1;
            RuntimeLoginApiKeyResult? result = await PutAsync<RuntimeLoginApiKeyResult>(LoginPath(login.Id) + "/api-key", new RuntimeLoginApiKeyRequest { ApiKey = key }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(result);
                return result == null ? 1 : 0;
            }

            if (result == null) return 1;
            AnsiConsole.MarkupLine("[green]API key stored on the host[/] for [bold]" + Markup.Escape(login.Name) + "[/], ending in " + Markup.Escape(result.ApiKeyPreview ?? "????")
                + ". It takes effect at the next launch.");
            return 0;
        }
    }
}
