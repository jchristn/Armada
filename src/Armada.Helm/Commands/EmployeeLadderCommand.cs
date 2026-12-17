namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Show or replace an employee's tier-up ladder.
    /// </summary>
    [Description("Show or replace an employee's tier-up ladder")]
    public class EmployeeLadderCommand : EmployeeMatcherCommandBase<EmployeeLadderSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeLadderSettings settings, CancellationToken cancellationToken)
        {
            bool hasRungs = settings.Rungs != null && settings.Rungs.Length > 0;
            if (hasRungs && settings.Clear)
            {
                HelmConsole.Error.MarkupLine("[red]Use --rung or --clear, not both.[/]");
                return 1;
            }

            Employee? current = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (!hasRungs && !settings.Clear)
            {
                if (IsJsonMode(settings))
                {
                    WriteJson(current?.Ladder);
                    return 0;
                }

                if (current == null)
                {
                    AnsiConsole.MarkupLine("[red]Employee not found.[/]");
                    return 1;
                }

                EmployeeRendering.Write(current, await EmployeeLoginAccountsAsync(current).ConfigureAwait(false));
                return 0;
            }

            if (current == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            List<EmployeeCaptainPriority> ladder = new List<EmployeeCaptainPriority>();
            if (hasRungs)
            {
                List<EmployeeCaptainPriority>? parsed = await ParseMatchersAsync("--rung", settings.Rungs!).ConfigureAwait(false);
                if (parsed == null) return 1;
                ladder = parsed;
            }

            // The update request carries only the ladder, so every other employee field keeps its value.
            Employee? updated = await PutAsync<Employee>(PathOf(current), new EmployeeLadderUpdate { Ladder = ladder }).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(updated);
                return 0;
            }

            AnsiConsole.MarkupLine(ladder.Count == 0
                ? $"[green]Tier-up ladder cleared for[/] [bold]{Markup.Escape(settings.Name)}[/]."
                : $"[green]Tier-up ladder saved for[/] [bold]{Markup.Escape(settings.Name)}[/] ({ladder.Count} rungs).");
            if (updated != null) EmployeeRendering.Write(updated, await EmployeeLoginAccountsAsync(updated).ConfigureAwait(false));
            return 0;
        }
    }
}
