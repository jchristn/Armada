namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console.Cli;

    /// <summary>
    /// Show a view of Insights. The name of the command is the name of the view.
    /// </summary>
    [Description("Show a view of Insights")]
    public class InsightsViewCommand : InsightsCommandBase<InsightsViewSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InsightsViewSettings settings, CancellationToken cancellationToken)
        {
            bool direct = String.Equals(settings.Executive?.Trim(), "direct", StringComparison.OrdinalIgnoreCase);
            Dictionary<string, string?> filters = new Dictionary<string, string?>
            {
                ["bucket"] = settings.Bucket, ["table"] = settings.Table, ["executiveId"] = direct ? "direct" : await EmployeeIdAsync(settings.Executive).ConfigureAwait(false), ["subtreeId"] = await EmployeeIdAsync(settings.Subtree).ConfigureAwait(false),
                ["employeeId"] = await EmployeeIdAsync(settings.Employee).ConfigureAwait(false), ["duty"] = settings.Duty, ["captainId"] = settings.Captain, ["loginId"] = settings.Login, ["vesselId"] = settings.Vessel,
                ["limit"] = (settings.Limit ?? 20).ToString(CultureInfo.InvariantCulture), ["viewerTimeZone"] = TimeZoneInfo.Local.HasIanaId ? TimeZoneInfo.Local.Id : null
            };
            // 168 cells of hours are a picture, not a list to read: --table heatmap prints them.
            return await ShowAsync(context.Name, settings, filters, settings.Csv, settings.Table == null, cancellationToken).ConfigureAwait(false);
        }
    }
}
