namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the tenant's triggers.
    /// </summary>
    [Description("List triggers")]
    public class TriggerListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<Trigger> triggers = await EnumerateAllAsync<Trigger>("/api/v1/triggers/enumerate").ConfigureAwait(false) ?? new List<Trigger>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(triggers);
                return 0;
            }

            if (ListNotes.WroteEmpty(triggers.Count, "No triggers.", "Create one with: armada trigger create --name <name> --kind Webhook --target Employee --employee <name>")) return 0;
            Table table = TableRenderer.CreateTable("Triggers (" + triggers.Count + ")", null);
            foreach (string column in new[] { "Name", "Kind", "Starts", "On", "Last fired", "Id" }) table.AddColumn(column);
            foreach (Trigger trigger in triggers)
            {
                string last = trigger.LastFiredUtc == null ? "never" : trigger.LastFiredUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") + " " + trigger.LastOutcome;
                table.AddRow(Markup.Escape(trigger.Name), trigger.Kind.ToString(), trigger.TargetKind.ToString(), trigger.Enabled ? "yes" : "no", Markup.Escape(last), Markup.Escape(trigger.Id));
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
