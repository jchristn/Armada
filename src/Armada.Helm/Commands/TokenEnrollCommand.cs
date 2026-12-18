namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Create an enrollment code, or exchange one for a token.
    /// </summary>
    [Description("Create an enrollment code, or exchange one for a token")]
    public class TokenEnrollCommand : BaseCommand<TokenEnrollSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenEnrollSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Redeem)
            {
                AdmiralTarget target = GetTarget();
                if (!settings.Json) HelmSessions.RequireKey(target);
                string? entered = HelmSecretInput.Read("Enrollment code:");
                if (entered == null) return 1;
                Credential? enrolled = await PostAsync<Credential>("/api/v1/credentials/enroll", new EnrollRequest { Code = entered, Name = settings.Name }).ConfigureAwait(false);
                if (enrolled == null || String.IsNullOrEmpty(enrolled.BearerToken)) return 1;
                if (settings.Json)
                {
                    WriteResponseJson(enrolled);
                    return 0;
                }

                string store = await HelmSessions.SaveAsync(target, enrolled.BearerToken, cancellationToken).ConfigureAwait(false);
                AnsiConsole.MarkupLine("[green]Enrolled.[/] The token is kept in " + Markup.Escape(store) + " for " + Markup.Escape(target.Describe()));
                return 0;
            }

            if (settings.Hours != null && settings.Hours.Value < 1)
            {
                HelmConsole.Error.MarkupLine("[red]--hours must be 1 or more.[/]");
                return 1;
            }

            OneTimeCode? code = await PostAsync<OneTimeCode>("/api/v1/credentials/enrollment-codes", new CredentialIssueRequest
            {
                Name = settings.Name,
                HarborId = settings.Harbor,
                UserId = settings.User,
                ExpiresUtc = settings.Hours == null ? null : DateTime.UtcNow.AddHours(settings.Hours.Value)
            }).ConfigureAwait(false);
            if (code == null) return 1;
            if (settings.Json)
            {
                WriteResponseJson(code);
                return 0;
            }

            Console.Out.WriteLine(code.Code);
            AnsiConsole.MarkupLine("[dim]It works once" + (code.ExpiresUtc == null ? "" : ", until " + code.ExpiresUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm")) + ". On the other machine: armada token enroll --redeem[/]");
            return 0;
        }
    }
}
