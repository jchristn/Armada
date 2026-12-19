namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Approve the version or the withdrawal of a release, or declare its push lost
    /// </summary>
    [Description("Approve the version or the withdrawal of a release, or declare its push lost")]
    public class ReleaseApproveCommand : BaseCommand<ReleaseApproveSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ReleaseApproveSettings settings, CancellationToken cancellationToken)
        {
            string id = settings.Release.Trim();
            if (!id.StartsWith("rap_", StringComparison.Ordinal))
            {
                List<ReleaseApproval> open = (await GetAllAsync<ReleaseApproval>("/api/v1/release-approvals?status=Open").ConfigureAwait(false)).Objects;
                id = open.FirstOrDefault(item => item.ReleaseId == id)?.Id ?? throw new ArgumentException("Nothing of " + id + " waits for an answer.");
            }

            ReleaseApproval? card = await GetAsync<ReleaseApproval>("/api/v1/release-approvals/" + Uri.EscapeDataString(id)).ConfigureAwait(false);
            if (card == null) return 1;
            if (!IsJsonMode(settings)) ReleaseRendering.Write(card);
            if (card.Kind == ReleaseApprovalKindEnum.LostPush && !settings.Reject && String.IsNullOrWhiteSpace(settings.Comment)) throw new ArgumentException("Say why the push is lost with --comment.");
            if (!settings.Yes && !ConfirmOrExplain(settings.Reject ? "Reject it?" : card.Kind == ReleaseApprovalKindEnum.LostPush ? "Declare the push lost and end the release?" : card.Kind == ReleaseApprovalKindEnum.Withdrawal ? "Withdraw it?" : "Release " + (settings.Version ?? card.ProposedVersion) + "?", "answer the release approval")) return 1;
            ReleaseAnswerRequest answer = new ReleaseAnswerRequest { Version = settings.Version, Comment = settings.Comment };
            ReleaseApproval? answered = settings.Reject
                ? await PostAsync<ReleaseApproval>("/api/v1/release-approvals/" + Uri.EscapeDataString(id) + "/reject", answer).ConfigureAwait(false)
                : await PostAsync<ReleaseApproval>("/api/v1/release-approvals/" + Uri.EscapeDataString(id) + "/approve", answer).ConfigureAwait(false);
            if (answered == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(answered);
            else AnsiConsole.MarkupLine("[green]" + answered.State + "[/] " + Markup.Escape(answered.ApprovedVersion ?? answered.ProposedVersion ?? ""));
            return 0;
        }
    }
}
