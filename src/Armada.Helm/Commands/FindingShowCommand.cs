namespace Armada.Helm.Commands
{
    using System;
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
    /// Show a finding with its history.
    /// </summary>
    [Description("Show a finding with its history")]
    public class FindingShowCommand : BaseCommand<FindingIdSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FindingIdSettings settings, CancellationToken cancellationToken)
        {
            FindingDetail? detail = await GetAsync<FindingDetail>("/api/v1/findings/" + Uri.EscapeDataString(settings.Id.Trim())).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(detail);
                return 0;
            }

            if (detail == null) return 1;
            Finding finding = detail.Finding;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(finding.Id) + "[/] " + finding.State + ", " + (finding.Severity == HandoffFindingSeverityEnum.Blocking ? "blocking" : "non-blocking") + ", about " + finding.SubjectKind
                + (finding.SubjectSlice == null ? "" : " slice " + finding.SubjectSlice));
            AnsiConsole.MarkupLine("  From " + Markup.Escape(finding.AuthorEmployeeName ?? finding.AuthorUserId ?? "unknown") + " to " + Markup.Escape(finding.AddresseeEmployeeName ?? finding.AddresseeUserId ?? "unknown"));
            if (finding.File != null) AnsiConsole.MarkupLine("  " + Markup.Escape(finding.File + (finding.Line == null ? "" : ":" + finding.Line)));
            AnsiConsole.MarkupLine("  " + Markup.Escape(finding.Scenario));
            if (finding.RequiredFix != null) AnsiConsole.MarkupLine("  Required fix: " + Markup.Escape(finding.RequiredFix));
            if (finding.SubjectMissionId != null) AnsiConsole.MarkupLine("  Mission " + Markup.Escape(finding.SubjectMissionId));
            if (finding.AmendmentMissionId != null) AnsiConsole.MarkupLine("  Plan amendment run " + Markup.Escape(finding.AmendmentMissionId));
            if (finding.Disposition != null)
                AnsiConsole.MarkupLine("  Answer: " + finding.Disposition + Markup.Escape((finding.CommitHash ?? finding.DeferredObjectiveId ?? finding.DuplicateOfFindingId) is string reference ? " (" + reference + ")" : "")
                    + (finding.Verification == null ? "" : ", " + finding.Verification));
            EntityNames names = await ReadNamesAsync(detail.Events.Select(e => e.ActorEmployeeId ?? e.ActorUserId)).ConfigureAwait(false);
            foreach (FindingEvent step in detail.Events)
                AnsiConsole.MarkupLine("  " + step.CreatedUtc.ToString("yyyy-MM-dd HH:mm:ss") + " " + step.Act + ", " + step.State
                    + (names.Of(step.ActorEmployeeId ?? step.ActorUserId) is string who ? ", by " + Markup.Escape(who) : "") + " [dim]" + Markup.Escape(step.Text ?? "") + "[/]");
            return 0;
        }
    }
}
