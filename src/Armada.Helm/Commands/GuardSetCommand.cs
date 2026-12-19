namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Change, switch or remove a limit.
    /// </summary>
    [Description("Change a guard limit for the tenant or an executive's team")]
    public class GuardSetCommand : BaseCommand<GuardSetSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, GuardSetSettings settings, CancellationToken cancellationToken)
        {
            if ((settings.Off ? 1 : 0) + (settings.On ? 1 : 0) + (settings.Default ? 1 : 0) > 1 || (settings.Default && settings.Limit.HasValue))
                return Usage("Give a limit, --on, --off or --default, not several of them.");
            if (!settings.Off && !settings.On && !settings.Default && !settings.Limit.HasValue)
                return Usage("Give a limit, for example: armada guard set " + settings.Setting + " 100. Or --off, --on or --default.");
            string where = String.IsNullOrWhiteSpace(settings.Employee) ? "the tenant" : "the team of " + settings.Employee;
            if (settings.Default)
            {
                GuardLimitInForce? now = await DeleteWithResultAsync<GuardLimitInForce>("/api/v1/guards/" + Uri.EscapeDataString(settings.Setting) + GuardText.Query(new KeyValuePair<string, string?>("employeeId", settings.Employee))).ConfigureAwait(false);
                if (IsJsonMode(settings)) WriteResponseJson(now);
                else if (now != null) AnsiConsole.MarkupLine("[green]Removed.[/] " + Markup.Escape(now.Setting) + " for " + Markup.Escape(where) + " is " + GuardText.Limit(now) + " again (from " + GuardText.Source(now) + ").");
                return now == null ? 1 : 0;
            }

            GuardLimit? set = await PutAsync<GuardLimit>("/api/v1/guards", new GuardSetRequest { Setting = settings.Setting, Limit = settings.Limit, Enabled = settings.Off ? false : settings.On ? true : null, EmployeeId = settings.Employee }).ConfigureAwait(false);
            if (IsJsonMode(settings)) WriteResponseJson(set);
            else if (set != null) AnsiConsole.MarkupLine("[green]Set.[/] " + Markup.Escape(set.Setting) + " for " + Markup.Escape(where) + " is " + (set.Enabled ? set.Limit.ToString() : "off") + ".");
            return set == null ? 1 : 0;
        }

        private static int Usage(string text)
        {
            Armada.Helm.Infrastructure.HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(text) + "[/]");
            return 1;
        }
    }
}
