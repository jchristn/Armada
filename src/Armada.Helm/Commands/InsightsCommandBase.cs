namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Base of the commands that show a view of Insights.
    /// </summary>
    /// <typeparam name="T">Settings type.</typeparam>
    public abstract class InsightsCommandBase<T> : BaseCommand<T> where T : InsightsRangeSettings
    {
        /// <summary>
        /// Read a view and print it, as tables, as JSON or into a CSV file.
        /// </summary>
        /// <param name="view">Path of the view.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="filters">Query values by name; null and empty ones are left out.</param>
        /// <param name="limit">Rows per table, or null for the first 20, and for every row as JSON.</param>
        /// <param name="csv">File for the CSV, or null.</param>
        /// <param name="headline">Whether to print the headline values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Exit code.</returns>
        /// <exception cref="ArgumentNullException">Thrown when settings or filters is null.</exception>
        protected async Task<int> ShowAsync(string view, T settings, Dictionary<string, string?> filters, int? limit, string? csv, bool headline, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(filters);
            filters["range"] = settings.Range;
            filters["from"] = settings.From;
            filters["to"] = settings.To;
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, string?> filter in filters)
                if (!String.IsNullOrWhiteSpace(filter.Value)) parts.Add(filter.Key + "=" + Uri.EscapeDataString(filter.Value.Trim()));
            // A program that reads the JSON gets every row, as the file does; a terminal gets the first ones.
            bool whole = IsJsonMode(settings) && !limit.HasValue;
            if (!whole) parts.Add("limit=" + (limit ?? 20).ToString(CultureInfo.InvariantCulture));
            else if (csv == null) parts.Add("format=json");
            string query = "?" + String.Join("&", parts);
            if (csv != null)
            {
                if (File.Exists(csv))
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(csv) + " exists already.[/]");
                    return 1;
                }

                byte[] rows = await DownloadAsync("/api/v1/insights/" + view + "/export" + query, token).ConfigureAwait(false);
                await File.WriteAllBytesAsync(csv, rows, token).ConfigureAwait(false);
                AnsiConsole.MarkupLine("[green]Wrote " + Markup.Escape(csv) + "[/] (" + rows.Length.ToString("N0", CultureInfo.InvariantCulture) + " bytes)");
                return 0;
            }

            InsightsReport? report = await GetAsync<InsightsReport>("/api/v1/insights/" + view + (whole ? "/export" : "") + query).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(report);
                return 0;
            }

            if (report == null) return 1;
            InsightsRendering.Write(report, await GetAsync<List<InsightDefinition>>("/api/v1/insights/definitions").ConfigureAwait(false) ?? new List<InsightDefinition>(), headline);
            return 0;
        }

        /// <summary>
        /// The id of an employee named by id or name.
        /// </summary>
        /// <param name="idOrName">Id or name, or null.</param>
        /// <returns>The id, or null.</returns>
        protected async Task<string?> EmployeeIdAsync(string? idOrName)
        {
            if (String.IsNullOrWhiteSpace(idOrName) || idOrName.StartsWith(Armada.Core.Constants.EmployeeIdPrefix, StringComparison.Ordinal)) return idOrName;
            return (await GetAsync<Employee>("/api/v1/employees/by-name/" + Uri.EscapeDataString(idOrName.Trim())).ConfigureAwait(false))?.Id;
        }
    }
}
