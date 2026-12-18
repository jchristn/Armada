namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Check the answer to a finding: agree, or reopen it.
    /// </summary>
    [Description("Check the answer to a finding: agree, or reopen it")]
    public class FindingVerifyCommand : BaseCommand<FindingVerifySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FindingVerifySettings settings, CancellationToken cancellationToken)
        {
            FindingVerifyRequest check = new FindingVerifyRequest { Evidence = settings.Evidence };
            Finding? finding = settings.Reopen
                ? await PostAsync<Finding>("/api/v1/findings/" + Uri.EscapeDataString(settings.Id.Trim()) + "/reopen", check).ConfigureAwait(false)
                : await PostAsync<Finding>("/api/v1/findings/" + Uri.EscapeDataString(settings.Id.Trim()) + "/verify", check).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(finding);
                return 0;
            }

            if (finding == null) return 1;
            AnsiConsole.MarkupLine(Markup.Escape(finding.Id) + " is " + finding.State + "." + (finding.DeferredObjectiveId == null ? "" : " Objective " + Markup.Escape(finding.DeferredObjectiveId) + " holds it."));
            return 0;
        }
    }
}
