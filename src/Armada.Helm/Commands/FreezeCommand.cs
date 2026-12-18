namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Place a freeze. The name of the command is the scope.
    /// </summary>
    [Description("Hold work until the freeze is released")]
    public class FreezeCommand : BaseCommand<FreezeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FreezeSettings settings, CancellationToken cancellationToken)
        {
            FreezeRequest request = new FreezeRequest
            {
                Scope = Enum.Parse<FreezeScopeEnum>(context.Name, true),
                ScopeId = settings.Id,
                Reason = String.IsNullOrWhiteSpace(settings.Reason) ? "Placed with armada freeze." : settings.Reason,
                Cancel = settings.Cancel
            };
            if (settings.DryRun)
            {
                FreezePreview? preview = await PostAsync<FreezePreview>("/api/v1/freezes/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings)) WriteResponseJson(preview);
                else if (preview != null) WriteWork(preview.Work, "would wait", settings.Cancel ? "would be stopped" : "would finish first");
                return 0;
            }

            FreezeDetail? placed = await PostAsync<FreezeDetail>("/api/v1/freezes", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(placed);
                return placed != null && placed.Failures.Count == 0 ? 0 : 1;
            }

            if (placed == null) return 1;
            AnsiConsole.MarkupLine("[green]Frozen:[/] " + placed.Freeze.Scope + " " + Markup.Escape(placed.Freeze.ScopeId ?? placed.Freeze.TenantId ?? "") + " [dim](" + Markup.Escape(placed.Freeze.Id) + ")[/]");
            WriteWork(placed.Work, "waits", settings.Cancel ? "still stopping" : "finishes first");
            foreach (string failure in placed.Failures) AnsiConsole.MarkupLine("  [red]" + Markup.Escape(failure) + "[/] Armada tries it again.");
            AnsiConsole.MarkupLine("Release it with [bold]armada unfreeze " + Markup.Escape(placed.Freeze.Id) + "[/].");
            return placed.Failures.Count == 0 ? 0 : 1;
        }

        private static void WriteWork(FreezeWork work, string held, string running)
        {
            AnsiConsole.MarkupLine("  " + work.HeldCount + " " + held + ", " + work.RunningCount + " " + running + ".");
            foreach (FreezableWorkItem item in work.Held) WriteItem(item, held);
            foreach (FreezableWorkItem item in work.Running) WriteItem(item, running);
        }

        private static void WriteItem(FreezableWorkItem item, string what)
        {
            AnsiConsole.MarkupLine("  " + item.Kind + " " + Markup.Escape(item.Id) + " [dim]" + Markup.Escape(item.Title) + "[/] " + what);
        }
    }
}
