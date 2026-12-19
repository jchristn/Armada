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
    using Armada.Tui.Services;

    /// <summary>
    /// Place a freeze. The name of the command is the scope.
    /// </summary>
    [Description("Hold work until the freeze is released")]
    public class FreezeCommand : EmployeeCommandBase<FreezeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, FreezeSettings settings, CancellationToken cancellationToken)
        {
            FreezeScopeEnum scope = Enum.Parse<FreezeScopeEnum>(context.Name, true);
            string? scopeId = settings.Id;
            string? name = settings.Id;
            if (!String.IsNullOrWhiteSpace(settings.Id) && (scope == FreezeScopeEnum.Employee || scope == FreezeScopeEnum.Subtree))
            {
                Employee? employee = await ReadEmployeeAsync(settings.Id).ConfigureAwait(false);
                if (employee == null) return 1;
                scopeId = employee.Id;
                name = employee.Name;
            }

            FreezeRequest request = new FreezeRequest
            {
                Scope = scope,
                ScopeId = scopeId,
                Reason = String.IsNullOrWhiteSpace(settings.Reason) ? "Placed with armada freeze." : settings.Reason,
                Cancel = settings.Cancel
            };
            if (settings.DryRun)
            {
                FreezePreview? preview = await PostAsync<FreezePreview>("/api/v1/freezes/preview", request).ConfigureAwait(false);
                if (IsJsonMode(settings)) WriteResponseJson(preview);
                else if (preview != null)
                {
                    AnsiConsole.MarkupLine("[bold]" + Markup.Escape(FreezeText.Scope(null, scope, name)) + "[/]: nothing new would start until somebody releases the freeze.");
                    WriteWork(preview.Work, "would wait", settings.Cancel ? "would be stopped" : "would finish first");
                    AnsiConsole.MarkupLine("[dim]Nothing was changed.[/]");
                }

                return 0;
            }

            if (!HelmConfirmation.Ask(settings.Yes || !settings.Cancel, IsJsonMode(settings), "Stop the work that runs now and freeze " + FreezeText.Scope(null, scope, name) + "?",
                "The running missions end as Cancelled, with what they did kept on their branches. See them first with --dry-run.")) return 1;

            FreezeDetail? placed = await PostAsync<FreezeDetail>("/api/v1/freezes", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(placed);
                return placed != null && placed.Failures.Count == 0 ? 0 : 1;
            }

            if (placed == null) return 1;
            AnsiConsole.MarkupLine("[green]Frozen:[/] " + Markup.Escape(FreezeText.Scope(null, placed.Freeze.Scope, name)) + ". Nothing new starts until somebody releases it. [dim](" + Markup.Escape(placed.Freeze.Id) + ")[/]");
            WriteWork(placed.Work, "waits", settings.Cancel ? "still stopping" : "finishes first");
            foreach (string failure in placed.Failures) AnsiConsole.MarkupLine("  [red]" + Markup.Escape(failure) + "[/] Armada tries it again.");
            AnsiConsole.MarkupLine(MemberHints.Release(await ReadMemberAsync().ConfigureAwait(false), placed.Freeze.Id, placed.Freeze.Scope));
            return placed.Failures.Count == 0 ? 0 : 1;
        }

        private static void WriteWork(FreezeWork work, string held, string running)
        {
            AnsiConsole.MarkupLine("  Waiting work: " + work.HeldCount + ". Running work: " + work.RunningCount + ".");
            foreach (FreezableWorkItem item in work.Held) WriteItem(item, held);
            foreach (FreezableWorkItem item in work.Running) WriteItem(item, running);
        }

        private static void WriteItem(FreezableWorkItem item, string what)
        {
            AnsiConsole.MarkupLine("  " + OrganizationWords.Say(item.Kind) + " [bold]" + Markup.Escape(item.Title) + "[/] " + what + " [dim]" + Markup.Escape(item.Id) + "[/]");
        }
    }
}
