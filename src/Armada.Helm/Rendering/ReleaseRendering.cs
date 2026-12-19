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
        internal static void Write(ReleasePreview preview, Func<string?, string> employee)
        {
            ReleaseProposal? proposal = preview.Proposal;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(proposal?.CurrentVersion ?? "-") + " -> " + Markup.Escape(proposal?.Version ?? "?") + "[/] " + Markup.Escape(proposal?.Reason ?? ""));
            if (preview.FirstRelease) AnsiConsole.MarkupLine("This is the first release of a package here.");
            if (!String.IsNullOrWhiteSpace(preview.PermanenceNote)) AnsiConsole.MarkupLine(Markup.Escape(preview.PermanenceNote));
            AnsiConsole.MarkupLine("  who      " + Markup.Escape(employee(preview.EmployeeId) + " publishes, " + employee(preview.VerifierEmployeeId) + " verifies"));
            foreach (ReleaseApprovalLine line in preview.Files) AnsiConsole.MarkupLine("  file     " + Markup.Escape(line.Label));
            foreach (ReleaseApprovalLine line in preview.Packages) AnsiConsole.MarkupLine("  package  " + Markup.Escape(line.Label + (line.Detail == null ? "" : " at " + line.Detail)));
            foreach (ReleaseCommandPreview command in preview.Commands) AnsiConsole.MarkupLine("  command  " + Markup.Escape(PublishingText.Stage(command.Stage) + ": " + command.Command));
            foreach (ReleaseSecretPreview secret in preview.Secrets) AnsiConsole.MarkupLine("  secret   " + Markup.Escape((secret.SecretName ?? "-") + (secret.Variable == null ? " (Armada pushes)" : " as " + secret.Variable) + (secret.Granted ? "" : ", not granted")));
            foreach (ReleaseDependent dependent in preview.Dependents) AnsiConsole.MarkupLine("  update   " + Markup.Escape(dependent.Name + (String.IsNullOrEmpty(dependent.Detail) ? "" : ", which uses " + dependent.Detail)));
            if (preview.Packages.Count == 0) AnsiConsole.MarkupLine("[gold1]No registry lists a package of this vessel, so only the tag would be pushed.[/] Add one: armada registry add.");
            if (preview.Secrets.Count > 0 && !String.IsNullOrWhiteSpace(preview.Containment)) AnsiConsole.MarkupLine(Markup.Escape(preview.Containment));
            if (proposal?.TotalChanges == 0) AnsiConsole.MarkupLine("  [red]missing[/]  Nothing changed since the last release, so there is nothing to release.");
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
            AnsiConsole.MarkupLine(card.Kind == ReleaseApprovalKindEnum.LostPush ? "[bold]Was the push of " + Markup.Escape(card.CurrentVersion ?? "-") + " lost?[/]" : card.Kind == ReleaseApprovalKindEnum.Withdrawal ? "[bold]Withdraw " + Markup.Escape(card.CurrentVersion ?? "-") + "?[/]" : "[bold]Release[/] " + Markup.Escape((card.CurrentVersion ?? "first") + " -> " + (card.ProposedVersion ?? "-")));
            if (!String.IsNullOrWhiteSpace(card.Reason)) AnsiConsole.MarkupLine(Markup.Escape(card.Reason));
            foreach (ReleaseApprovalLine line in card.Lines) AnsiConsole.MarkupLine("  " + PublishingText.Lines(line.Kind).PadRight(19) + Markup.Escape(line.Label + (line.Detail == null ? "" : " (" + line.Detail + ")")));
            if (!String.IsNullOrWhiteSpace(card.PermanenceNote)) AnsiConsole.MarkupLine("[gold1]" + Markup.Escape(card.PermanenceNote) + "[/]");
        }
    }
}
