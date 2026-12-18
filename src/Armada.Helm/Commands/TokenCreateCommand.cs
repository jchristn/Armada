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
    /// Create a token.
    /// </summary>
    [Description("Create a token")]
    public class TokenCreateCommand : BaseCommand<TokenCreateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenCreateSettings settings, CancellationToken cancellationToken)
        {
            CredentialKindEnum kind = CredentialKindEnum.Personal;
            if (!String.IsNullOrWhiteSpace(settings.Kind) && (!Enum.TryParse(settings.Kind.Trim(), true, out kind) || !Enum.IsDefined(kind) || kind == CredentialKindEnum.Session))
            {
                HelmConsole.Error.MarkupLine("[red]Unknown kind.[/] Use personal, harbor, harness or provisioning.");
                return 1;
            }

            if ((kind == CredentialKindEnum.Harbor) != !String.IsNullOrWhiteSpace(settings.Harbor))
            {
                HelmConsole.Error.MarkupLine(kind == CredentialKindEnum.Harbor ? "[red]A Harbor credential needs --harbor <id>.[/]" : "[red]--harbor goes with --kind harbor.[/]");
                return 1;
            }

            if (settings.Days != null && settings.Days.Value < 1)
            {
                HelmConsole.Error.MarkupLine("[red]--days must be 1 or more.[/]");
                return 1;
            }

            LentApprovals lent = new LentApprovals();
            foreach (string name in (settings.Approve ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!Enum.TryParse(name, true, out LendableApprovalEnum approval) || !Enum.IsDefined(approval))
                {
                    HelmConsole.Error.MarkupLine("[red]Unknown approval " + Markup.Escape(name) + ".[/] Use " + String.Join(", ", Enum.GetNames<LendableApprovalEnum>()) + ".");
                    return 1;
                }

                lent.Approvals.Add(new LentApproval { Kind = approval });
            }

            if (settings.Approve != null && (kind != CredentialKindEnum.Harness || lent.Approvals.Count == 0))
            {
                HelmConsole.Error.MarkupLine("[red]--approve names one or more approvals and goes with --kind harness.[/]");
                return 1;
            }

            List<string> reveal = TokenUpdateCommand.Split(settings.Reveal);
            if (settings.Reveal != null && (kind != CredentialKindEnum.Personal || reveal.Count == 0))
            {
                HelmConsole.Error.MarkupLine("[red]--reveal names one or more secrets and goes with a personal token.[/]");
                return 1;
            }

            CredentialIssueRequest request = new CredentialIssueRequest
            {
                Name = settings.Name,
                HarborId = settings.Harbor,
                UserId = settings.User,
                ExpiresUtc = settings.Days == null ? null : DateTime.UtcNow.AddDays(settings.Days.Value)
            };
            string path = "/api/v1/credentials" + (kind == CredentialKindEnum.Personal ? "" : "/" + kind.ToString().ToLowerInvariant());
            Credential? created = await PostAsync<Credential>(path, kind == CredentialKindEnum.Personal ? new { request.Name, UserId = request.UserId ?? "", request.ExpiresUtc } : request).ConfigureAwait(false);
            if (created == null) return 1;
            if (lent.Approvals.Count > 0)
            {
                try
                {
                    await PutAsync<LentApprovals>("/api/v1/credentials/" + Uri.EscapeDataString(created.Id) + "/approvals", lent).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    // A token without what was asked of it is of no use, and its value was never shown.
                    await DeleteAsync("/api/v1/credentials/" + Uri.EscapeDataString(created.Id)).ConfigureAwait(false);
                    throw;
                }
            }

            RevealScope? scope = null;
            if (reveal.Count > 0)
            {
                try
                {
                    scope = await PutAsync<RevealScope>("/api/v1/credentials/" + Uri.EscapeDataString(created.Id) + "/reveal-scope", new RevealScopeRequest { Secrets = reveal }).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    await DeleteAsync("/api/v1/credentials/" + Uri.EscapeDataString(created.Id)).ConfigureAwait(false);
                    throw;
                }
            }

            if (settings.Json) WriteResponseJson(created);
            else Show(created);
            if (scope != null && !settings.Json) TokenUpdateCommand.ShowScope(scope);
            if (lent.Approvals.Count > 0 && !settings.Json)
            {
                // What the containment level in use protects is stated beside every grant (AG-2.10).
                ContainmentStatement? level = await ReadContainmentAsync().ConfigureAwait(false);
                AnsiConsole.MarkupLine("It may answer for you: " + String.Join(", ", lent.Approvals.Select(a => a.Kind)) + ". "
                    + (level?.Level == ContainmentLevelEnum.SeparateAccount
                        ? "Captains run under another account, so they cannot read it where it is stored."
                        : "Where captains run under the account this token is stored on, they can approve with it too; see docs/CONTAINMENT.md."));
                if (level != null) AnsiConsole.MarkupLine("[dim]Containment: " + Markup.Escape(level.Protects) + (String.IsNullOrEmpty(level.Recommendation) ? "" : " " + Markup.Escape(level.Recommendation)) + "[/]");
            }

            return 0;
        }

        // The preview of an executive that does not exist states the level and changes nothing. It is advice, so a refusal is no error.
        private async Task<ContainmentStatement?> ReadContainmentAsync()
        {
            try
            {
                ExecutivePreview? preview = await PostAsync<ExecutivePreview>("/api/v1/executives/preview", new ExecutiveCreateRequest { StartingPoint = ExecutiveStartingPointEnum.AskFirst }).ConfigureAwait(false);
                return preview?.Containment;
            }
            catch (Exception)
            {
                return null;
            }
        }

        internal static void Show(Credential credential)
        {
            AnsiConsole.MarkupLine("[green]" + credential.Kind + " token[/] [bold]" + Markup.Escape(credential.Name ?? credential.Id) + "[/] [dim](" + Markup.Escape(credential.Id) + ")[/]");
            Console.Out.WriteLine(credential.BearerToken);
            AnsiConsole.MarkupLine("[dim]Keep it like a password. An administrator can read it again with: armada token reveal " + Markup.Escape(credential.Id) + " --reason <text>[/]");
        }
    }
}
