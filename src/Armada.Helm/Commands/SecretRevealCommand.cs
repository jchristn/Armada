namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Print the value of a secret to standard output and nothing else, so that a script holding a scoped personal token can
    /// read it. A person signed in gives a reason and is asked for the password once.
    /// </summary>
    [Description("Print the value of a secret")]
    public class SecretRevealCommand : BaseCommand<SecretRevealSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretRevealSettings settings, CancellationToken cancellationToken)
        {
            string path = "/api/v1/secrets/" + Uri.EscapeDataString(settings.Name) + "/reveal";
            RevealRequest body = new RevealRequest { Reason = String.IsNullOrWhiteSpace(settings.Reason) ? null : settings.Reason };
            RevealedSecret? revealed;
            try
            {
                revealed = await PostAsync<RevealedSecret>(path, body).ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.BadRequest && body.Reason == null && !IsJsonMode(settings) && HelmSecretInput.CanPrompt())
            {
                // A person signed in gives a reason; a scoped token does not, so it is asked for only when the Admiral wants one.
                string reason = AnsiConsole.Prompt(new TextPrompt<string>("Why do you need the value? It is recorded:"));
                revealed = await PostAsync<RevealedSecret>(path, new RevealRequest { Reason = reason }).ConfigureAwait(false);
            }

            if (revealed == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(revealed);
            else Console.Out.Write(revealed.Value);
            return 0;
        }
    }
}
