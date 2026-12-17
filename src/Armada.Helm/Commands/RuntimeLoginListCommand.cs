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
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List runtime logins.
    /// </summary>
    [Description("List runtime logins")]
    public class RuntimeLoginListCommand : RuntimeLoginCommandBase<RuntimeLoginListSettings>
    {
        /// <inheritdoc />
        protected override async Task<int> RunAsync(CommandContext context, RuntimeLoginListSettings settings, CancellationToken cancellationToken)
        {
            List<string> query = new List<string>();
            if (!String.IsNullOrWhiteSpace(settings.Runtime))
            {
                if (!AgentRuntimeParser.TryParse(settings.Runtime, out AgentRuntimeEnum runtime))
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(AgentRuntimeParser.DescribeInvalid(settings.Runtime)) + "[/]");
                    return 1;
                }

                query.Add("runtime=" + runtime);
            }

            if (!String.IsNullOrWhiteSpace(settings.Status))
            {
                if (!RuntimeLoginStatusParser.TryParse(settings.Status, out RuntimeLoginStatusEnum status))
                {
                    HelmConsole.Error.MarkupLine("[red]--status must be one of: " + Markup.Escape(RuntimeLoginStatusParser.AcceptedValues) + ".[/]");
                    return 1;
                }

                query.Add("status=" + status);
            }

            string sort = (settings.Sort ?? "name").Trim().ToLowerInvariant();
            if (!IsKnownSort(sort))
            {
                HelmConsole.Error.MarkupLine("[red]--sort must be one of: name, usage, five-hour, weekly, expiry, status, checked.[/]");
                return 1;
            }

            if (!String.IsNullOrWhiteSpace(settings.Harbor))
            {
                string? harborId = await ResolveHarborAsync(settings.Harbor.Trim()).ConfigureAwait(false);
                if (harborId == null) return 1;
                query.Add("harborId=" + Uri.EscapeDataString(harborId));
            }

            if (settings.AdmiralHost) query.Add("admiralHostOnly=true");
            if (!String.IsNullOrWhiteSpace(settings.Name)) query.Add("name=" + Uri.EscapeDataString(settings.Name.Trim()));
            // usage (the binding window, most used first) and expiry (soonest first) sort on the server across every
            // page; the per-window and status orders sort the page shown.
            if (sort == "usage")
            {
                query.Add("sortBy=Usage");
                query.Add("order=CreatedDescending");
            }
            else if (sort == "expiry")
            {
                query.Add("sortBy=LoginExpiresUtc");
                query.Add("order=CreatedAscending");
            }
            else
            {
                query.Add("sortBy=Name");
                query.Add("order=CreatedAscending");
            }

            query.Add("includeUsage=true");
            if (!settings.MaxResults.HasValue) query.Add("maxResults=100");

            string path = AppendPagination("/api/v1/runtime-logins?" + String.Join("&", query), settings);
            EnumerationResult<RuntimeLogin>? page = await GetAsync<EnumerationResult<RuntimeLogin>>(path).ConfigureAwait(false);
            if (page != null) page.Objects = Order(page.Objects, sort);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(page);
                return page == null ? 1 : 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No runtime logins found.[/]");
                AnsiConsole.MarkupLine("Captains without a login use the host default login. Add one with [green]armada runtime-login add <name> --runtime claude[/],");
                AnsiConsole.MarkupLine("or find existing ones with [green]armada runtime-login discover[/].");
                return 0;
            }

            Dictionary<string, string> harborNames = await HarborNamesAsync(page.Objects).ConfigureAwait(false);
            RuntimeLoginRendering.WriteTable(page, harborNames);
            return 0;
        }

        private static bool IsKnownSort(string sort)
        {
            return sort == "name" || sort == "usage" || sort == "expiry" || sort == "five-hour" || sort == "5h" || sort == "weekly" || sort == "week" || sort == "status" || sort == "checked";
        }

        private static List<RuntimeLogin> Order(List<RuntimeLogin> rows, string sort)
        {
            switch (sort)
            {
                case "five-hour":
                case "5h":
                    return ByLeft(rows, l => l.Usage?.FiveHourUsedPercent);
                case "weekly":
                case "week":
                    return ByLeft(rows, l => l.Usage?.WeeklyUsedPercent);
                case "status":
                    return rows.OrderBy(l => RuntimeLoginRendering.StatusText(l.Status), StringComparer.OrdinalIgnoreCase).ThenBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
                case "checked":
                    return rows.OrderBy(l => l.LastVerifiedUtc ?? DateTime.MinValue).ThenBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
                default:
                    return rows;
            }
        }

        private static List<RuntimeLogin> ByLeft(List<RuntimeLogin> rows, Func<RuntimeLogin, double?> used)
        {
            // Least left first is most used first; logins with no usage reported go last.
            List<RuntimeLogin> known = rows.Where(l => used(l).HasValue).OrderByDescending(l => used(l)!.Value).ThenBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
            known.AddRange(rows.Where(l => !used(l).HasValue));
            return known;
        }

        private async Task<string?> ResolveHarborAsync(string harbor)
        {
            if (harbor.StartsWith(Constants.HarborIdPrefix, StringComparison.OrdinalIgnoreCase)) return harbor;
            List<Harbor>? harbors = await EnumerateAllAsync<Harbor>("/api/v1/harbors/enumerate").ConfigureAwait(false);
            List<Harbor> matches = (harbors ?? new List<Harbor>()).Where(h => String.Equals(h.Name, harbor, StringComparison.OrdinalIgnoreCase)).ToList();
            if (matches.Count == 1) return matches[0].Id;
            if (matches.Count == 0)
                HelmConsole.Error.MarkupLine("[red]No Harbor is named " + Markup.Escape(harbor) + ". Check the name on the dashboard's Harbors page, or pass the Harbor ID (hbr_...).[/]");
            else
                HelmConsole.Error.MarkupLine("[red]" + matches.Count + " Harbors are named " + Markup.Escape(harbor) + ". Pass the Harbor ID instead.[/]");
            return null;
        }
    }
}
