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

    /// <summary>
    /// Change what a token may do: the approvals a harness token holds, or the secrets a personal token may reveal.
    /// </summary>
    [Description("Change what a token may do")]
    public class TokenUpdateCommand : BaseCommand<TokenUpdateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenUpdateSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Reveal == null == (settings.Approve == null))
            {
                HelmConsole.Error.MarkupLine(settings.Reveal == null
                    ? "[red]Nothing to change.[/] Use --approve <kinds> for a harness token, or --reveal <secrets> for a personal one."
                    : "[red]Use --approve for a harness token or --reveal for a personal one, not both.[/]");
                return 1;
            }

            if (settings.Approve != null) return await ReplaceApprovalsAsync(settings).ConfigureAwait(false);

            RevealScope? scope = await PutAsync<RevealScope>("/api/v1/credentials/" + Uri.EscapeDataString(settings.Id) + "/reveal-scope", new RevealScopeRequest { Secrets = Split(settings.Reveal) }).ConfigureAwait(false);
            if (scope == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(scope);
            else ShowScope(scope);
            return 0;
        }

        internal static List<string> Split(string? names)
        {
            return (names ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        // Null when a name is no approval; the message is written.
        internal static LentApprovals? ReadApprovals(string? names)
        {
            LentApprovals lent = new LentApprovals();
            foreach (string name in Split(names))
            {
                if (!Enum.TryParse(name, true, out LendableApprovalEnum approval) || !Enum.IsDefined(approval))
                {
                    HelmConsole.Error.MarkupLine("[red]Unknown approval " + Markup.Escape(name) + ".[/] Use " + String.Join(", ", Enum.GetNames<LendableApprovalEnum>()) + ".");
                    return null;
                }

                lent.Approvals.Add(new LentApproval { Kind = approval });
            }

            return lent;
        }

        private async Task<int> ReplaceApprovalsAsync(TokenUpdateSettings settings)
        {
            LentApprovals? asked = ReadApprovals(settings.Approve);
            if (asked == null) return 1;
            string path = "/api/v1/credentials/" + Uri.EscapeDataString(settings.Id) + "/approvals";
            LentApprovals? held = await GetAsync<LentApprovals>(path).ConfigureAwait(false);
            if (held == null) return 1;
            LentApprovals next = new LentApprovals();
            foreach (LendableApprovalEnum kind in asked.Approvals.Select(a => a.Kind).Distinct())
            {
                // An approval that stays keeps the vessel and the expiry it was lent with; one that has ended is lent again.
                List<LentApproval> kept = held.Approvals.Where(a => a.Kind == kind && (a.ExpiresUtc == null || a.ExpiresUtc > DateTime.UtcNow)).ToList();
                if (kept.Count > 0) next.Approvals.AddRange(kept);
                else next.Approvals.Add(new LentApproval { Kind = kind });
            }

            LentApprovals? lent = await PutAsync<LentApprovals>(path, next).ConfigureAwait(false);
            if (lent == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(lent);
            else ShowApprovals(lent);
            return 0;
        }

        private static void ShowApprovals(LentApprovals lent)
        {
            AnsiConsole.MarkupLine(lent.Approvals.Count == 0
                ? "The token may approve nothing for you."
                : "It may answer for you: " + Markup.Escape(String.Join(", ", lent.Approvals.Select(a => a.Kind
                    + (a.VesselId == null ? "" : " on " + a.VesselId)
                    + (a.ExpiresUtc == null ? "" : " until " + a.ExpiresUtc.Value.ToString("yyyy-MM-dd HH:mm") + " UTC")))) + ".");
        }

        internal static void ShowScope(RevealScope scope)
        {
            AnsiConsole.MarkupLine(scope.Secrets.Count == 0
                ? "The token may reveal no secret."
                : "It may reveal " + Markup.Escape(String.Join(", ", scope.Secrets.Select(s => s.SecretId))) + ". Where captains run under the account this token is stored on, they can reveal with it too; see docs/VAULT.md.");
        }
    }
}
