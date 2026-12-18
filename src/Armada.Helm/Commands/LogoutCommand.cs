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
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// End the stored session and forget it.
    /// </summary>
    [Description("Sign out and forget the stored session")]
    public class LogoutCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            AdmiralTarget target = GetTarget();
            HelmSessions.RequireKey(target);
            bool ended = true;
            if (CredentialTokens.IsSession(target.Token))
            {
                try
                {
                    using (HttpClient client = CreateAdminHttpClient(TimeSpan.FromSeconds(10)))
                    using (HttpResponseMessage response = await client.DeleteAsync(target.BaseUrl + "/api/v1/account/session", cancellationToken).ConfigureAwait(false))
                    {
                        // A session the Admiral no longer knows has ended already.
                        ended = response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Unauthorized;
                    }
                }
                catch (HttpRequestException)
                {
                    ended = false;
                }
            }

            await HelmSessions.ForgetAsync(target, cancellationToken).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(new SignInResult { Admiral = target.BaseUrl, EndedOnAdmiral = ended });
                return ended ? 0 : 1;
            }

            if (!ended)
            {
                HelmConsole.Error.MarkupLine("[gold1]The stored session was forgotten here, but the Admiral could not be told to end it.[/] End it in the list of credentials.");
                return 1;
            }

            AnsiConsole.MarkupLine("[green]Signed out[/] of " + Markup.Escape(target.Describe()));
            return 0;
        }
    }
}
