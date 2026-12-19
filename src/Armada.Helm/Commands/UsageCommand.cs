namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Show tokens and their API-equivalent cost, added up by employee, subtree, organization, lineage or login.
    /// </summary>
    [Description("Show tokens and their API-equivalent cost")]
    public class UsageCommand : InsightsCommandBase<UsageSettings>
    {
        private static readonly string[] _By = new[] { "employee", "subtree", "executive", "lineage", "login" };

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, UsageSettings settings, CancellationToken cancellationToken)
        {
            string by = (settings.By ?? "employee").Trim().ToLowerInvariant();
            if (!_By.Contains(by))
            {
                HelmConsole.Error.MarkupLine("[red]--by is one of " + String.Join(", ", _By) + ".[/]");
                return 1;
            }

            return await ShowAsync("cost", settings, new Dictionary<string, string?> { ["table"] = "by_" + by, ["limit"] = (settings.Limit ?? 20).ToString(CultureInfo.InvariantCulture) }, settings.Csv, true, cancellationToken).ConfigureAwait(false);
        }
    }
}
