namespace Armada.Helm.Rendering
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Publishing;
    using Spectre.Console;

    /// <summary>
    /// Shows release previews, runs and approvals.
    /// </summary>
    internal static class ReleaseRendering
    {
        internal static void Write(ReleasePreview preview)
        {
            ReleaseProposal? proposal = preview.Proposal;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(proposal?.CurrentVersion ?? "-") + " -> " + Markup.Escape(proposal?.Version ?? "?") + "[/] " + Markup.Escape(proposal?.Reason ?? ""));
            if (preview.FirstRelease) AnsiConsole.MarkupLine("This is the first release of a package here.");
            if (!String.IsNullOrWhiteSpace(preview.PermanenceNote)) AnsiConsole.MarkupLine(Markup.Escape(preview.PermanenceNote));
            foreach (ReleaseApprovalLine line in preview.Files) AnsiConsole.MarkupLine("  file     " + Markup.Escape(line.Label));
            foreach (ReleaseApprovalLine line in preview.Packages) AnsiConsole.MarkupLine("  package  " + Markup.Escape(line.Label + (line.Detail == null ? "" : " at " + line.Detail)));
            foreach (ReleaseCommandPreview command in preview.Commands) AnsiConsole.MarkupLine("  command  " + Markup.Escape(PublishingText.Stage(command.Stage) + ": " + command.Command));
            foreach (ReleaseSecretPreview secret in preview.Secrets) AnsiConsole.MarkupLine("  secret   " + Markup.Escape((secret.SecretName ?? "-") + (secret.Variable == null ? " (Armada pushes)" : " as " + secret.Variable) + (secret.Granted ? "" : ", not granted")));
            foreach (ReleaseConditionResult condition in preview.Conditions)
                if (!condition.Holds) AnsiConsole.MarkupLine("  [red]missing[/]  " + Markup.Escape(condition.Message));
            AnsiConsole.MarkupLine(preview.Ready ? "[green]Ready.[/] Nothing was started." : "[gold1]Not ready.[/] Nothing was started.");
        }

        internal static void Write(ReleaseRun run)
        {
            AnsiConsole.MarkupLine("[bold]" + run.ReleaseId + "[/] " + Markup.Escape(run.ApprovedVersion ?? run.ProposedVersion ?? "-") + " " + PublishingText.Stage(run.Stage) + ": " + PublishingText.RunState(run.State) + (run.DryRun ? " (dry run)" : ""));
            if (!String.IsNullOrWhiteSpace(run.Message)) AnsiConsole.MarkupLine(Markup.Escape(run.Message));
            foreach (ReleasePackage package in run.Packages) AnsiConsole.MarkupLine("  package  " + Markup.Escape(package.Package));
        }

        internal static void Write(ReleaseApproval card)
        {
            AnsiConsole.MarkupLine(card.Kind == ReleaseApprovalKindEnum.Withdrawal ? "[bold]Withdraw " + Markup.Escape(card.CurrentVersion ?? "-") + "?[/]" : "[bold]Release[/] " + Markup.Escape((card.CurrentVersion ?? "first") + " -> " + (card.ProposedVersion ?? "-")));
            if (!String.IsNullOrWhiteSpace(card.Reason)) AnsiConsole.MarkupLine(Markup.Escape(card.Reason));
            foreach (ReleaseApprovalLine line in card.Lines) AnsiConsole.MarkupLine("  " + PublishingText.Lines(line.Kind).PadRight(17) + Markup.Escape(line.Label + (line.Detail == null ? "" : " (" + line.Detail + ")")));
            if (!String.IsNullOrWhiteSpace(card.PermanenceNote)) AnsiConsole.MarkupLine("[gold1]" + Markup.Escape(card.PermanenceNote) + "[/]");
        }
    }
}
