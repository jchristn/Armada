namespace Armada.Helm.Commands
{
    using System;
    using Spectre.Console;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Prints a trigger, and a signing secret the one time it is shown.
    /// </summary>
    internal static class TriggerOutput
    {
        /// <summary>
        /// Print a trigger.
        /// </summary>
        /// <param name="trigger">The trigger.</param>
        /// <param name="secret">Its signing secret, or null.</param>
        /// <param name="server">Address of the Admiral, for the endpoint a sender posts to.</param>
        /// <param name="names">Names of the employees the trigger wakes or gives work to; an unknown one shows its id.</param>
        internal static void Write(Trigger trigger, string? secret, string server, EntityNames names)
        {
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(trigger.Name) + "[/] " + Markup.Escape(trigger.Id) + (trigger.Enabled ? "" : " [yellow](off)[/]"));
            AnsiConsole.MarkupLine("  Kind: " + trigger.Kind + "   Starts: " + trigger.TargetKind + (trigger.IntakeAction != null ? " (" + trigger.IntakeAction + ")" : ""));
            AnsiConsole.MarkupLine("  Employee: " + Markup.Escape(names.Of(trigger.EmployeeId) ?? trigger.EmployeeId ?? "none") + "   Authority: " + Markup.Escape(trigger.AuthorityKinds.Count == 0 ? "none" : String.Join(", ", trigger.AuthorityKinds)));
            if (trigger.PipelineId != null) AnsiConsole.MarkupLine("  Pipeline: " + Markup.Escape(trigger.PipelineId));
            if (trigger.WorkEmployeeId != null || trigger.WorkDuty != null)
                AnsiConsole.MarkupLine("  Work done by: " + Markup.Escape(OrderText.Worker(names.Of(trigger.WorkEmployeeId) ?? trigger.WorkEmployeeId, trigger.WorkDuty)));
            if (trigger.EventTypes.Count > 0) AnsiConsole.MarkupLine("  Events: " + Markup.Escape(String.Join(", ", trigger.EventTypes)));
            if (!String.IsNullOrEmpty(trigger.Filter)) AnsiConsole.MarkupLine("  Filter: " + Markup.Escape(trigger.Filter));
            if (!String.IsNullOrEmpty(trigger.ChatLinkId)) AnsiConsole.MarkupLine("  Channel: " + Markup.Escape(trigger.ChatLinkId) + (String.IsNullOrEmpty(trigger.ChatSender) ? "" : "   Sender: " + Markup.Escape(trigger.ChatSender)));
            if (trigger.WebhookPath != null) AnsiConsole.MarkupLine("  Post to: " + Markup.Escape(server.TrimEnd('/') + trigger.WebhookPath) + (trigger.HasSigningSecret ? "" : " [red](no signing secret: every delivery is refused)[/]"));
            AnsiConsole.MarkupLine("  Rate: " + trigger.RatePerMinute + "/min   Last fired: " + (trigger.LastFiredUtc == null ? "never" : ListNotes.When(trigger.LastFiredUtc)) + (trigger.LastOutcome != null ? " " + trigger.LastOutcome : ""));
            if (secret != null)
            {
                AnsiConsole.MarkupLine("[yellow]Signing secret, shown this once:[/]");
                Console.WriteLine(secret);
            }
        }
    }
}
