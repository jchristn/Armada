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
    /// Create an executive, or show what one could do.
    /// </summary>
    [Description("Create an executive")]
    public class ExecutiveCreateCommand : BaseCommand<ExecutiveCreateSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveCreateSettings settings, CancellationToken cancellationToken)
        {
            ExecutiveCreateRequest request = new ExecutiveCreateRequest
            {
                Name = settings.Name,
                Title = settings.Title,
                Description = settings.Description,
                OwnerUserId = settings.Owner,
                Template = settings.Template,
                HeadcountLimit = settings.Headcount,
                StartStandingOrder = settings.StartOrder,
                Reason = settings.Reason
            };
            StandingOrderDefinition? order = await TemplateOrderAsync(settings.Template).ConfigureAwait(false);
            if (settings.StartOrder && order == null)
            {
                HelmConsole.Error.MarkupLine("[red]--start-order starts the standing order of a template. Name one with --template.[/]");
                return 1;
            }

            if (order?.Schedule == StandingOrderScheduleEnum.Cron && String.IsNullOrEmpty(order.TimeZone) && TimeZoneInfo.Local.HasIanaId)
            {
                order.TimeZone = TimeZoneInfo.Local.Id;
                request.StandingOrder = new StandingOrderRequest { TimeZone = order.TimeZone };
            }

            string? wrong = ReadChoices(settings, request) ?? await ReadReachAsync(settings, request).ConfigureAwait(false);
            if (wrong != null)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(wrong) + "[/]");
                return 1;
            }

            bool json = IsJsonMode(settings);
            if (settings.DryRun || !json)
            {
                ExecutivePreview? preview = await PostAsync<ExecutivePreview>("/api/v1/executives/preview", request).ConfigureAwait(false);
                if (preview == null) return 1;
                if (json) WriteResponseJson(preview);
                else Show(preview, order, settings.StartOrder);
                if (settings.DryRun) return 0;
            }

            Employee? created = await PostAsync<Employee>("/api/v1/executives", request).ConfigureAwait(false);
            if (created == null) return 1;
            if (json) WriteResponseJson(created);
            else
            {
                AnsiConsole.MarkupLine("[green]Created[/] [bold]" + Markup.Escape(created.Name) + "[/] [dim](" + Markup.Escape(created.Id) + ")[/]");
                if (order != null && !settings.StartOrder) AnsiConsole.MarkupLine("Nothing wakes it until you start its standing order. Find it with: armada order list --employee " + Markup.Escape(created.Id));
            }

            return 0;
        }

        private static string? ReadChoices(ExecutiveCreateSettings settings, ExecutiveCreateRequest request)
        {
            if (!String.IsNullOrWhiteSpace(settings.Start))
            {
                switch (settings.Start.Trim().ToLowerInvariant())
                {
                    case "ask-first": request.StartingPoint = ExecutiveStartingPointEnum.AskFirst; break;
                    case "dispatch": request.StartingPoint = ExecutiveStartingPointEnum.Dispatch; break;
                    case "run-a-team": request.StartingPoint = ExecutiveStartingPointEnum.RunATeam; break;
                    case "ship": request.StartingPoint = ExecutiveStartingPointEnum.Ship; break;
                    default: return "--start must be ask-first, dispatch, run-a-team or ship.";
                }
            }

            if (String.IsNullOrWhiteSpace(settings.ShipBy)) return null;
            switch (settings.ShipBy.Trim().ToLowerInvariant())
            {
                case "pull-request": request.ShipBy = AuthorityKindEnum.OpenPullRequest; return null;
                case "merge": request.ShipBy = AuthorityKindEnum.Land; return null;
                default: return "--ship-by must be pull-request or merge.";
            }
        }

        private async Task<string?> ReadReachAsync(ExecutiveCreateSettings settings, ExecutiveCreateRequest request)
        {
            bool named = settings.Fleets?.Length > 0 || settings.Vessels?.Length > 0;
            if (settings.Anywhere && named) return "Use --anywhere, or name fleets and vessels, not both.";
            if (settings.Anywhere) request.Reach.Add(new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            if (!settings.Anywhere && !named && request.StartingPoint > ExecutiveStartingPointEnum.AskFirst) return "Say where it may work: --fleet, --vessel, or --anywhere.";

            if (settings.Fleets?.Length > 0)
            {
                List<Fleet> fleets = (await GetAllAsync<Fleet>("/api/v1/fleets").ConfigureAwait(false)).Objects;
                foreach (string wanted in settings.Fleets)
                {
                    Fleet? fleet = EntityResolver.ResolveFleet(fleets, wanted);
                    if (fleet == null) return "Fleet not found: " + wanted + ". List them with: armada fleet list";
                    request.Reach.Add(new AuthorityScope(AuthorityScopeKindEnum.Fleet, fleet.Id));
                }
            }

            if (settings.Vessels?.Length > 0)
            {
                List<Vessel> vessels = (await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false)).Objects;
                foreach (string wanted in settings.Vessels)
                {
                    Vessel? vessel = EntityResolver.ResolveVessel(vessels, wanted);
                    if (vessel == null) return "Vessel not found: " + wanted + ". List them with: armada vessel list";
                    request.Reach.Add(new AuthorityScope(AuthorityScopeKindEnum.Vessel, vessel.Id));
                }
            }

            if (settings.Captains?.Length > 0)
            {
                List<Captain> captains = (await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false)).Objects;
                foreach (string wanted in settings.Captains)
                {
                    Captain? captain = EntityResolver.ResolveCaptain(captains, wanted);
                    if (captain == null) return "Captain not found: " + wanted + ". List them with: armada captain list";
                    request.CaptainPriorities.Add(new EmployeeCaptainPriority { CaptainId = captain.Id });
                }
            }

            return null;
        }

        private async Task<StandingOrderDefinition?> TemplateOrderAsync(string? template)
        {
            if (String.IsNullOrWhiteSpace(template)) return null;
            ExecutiveTemplateList? list = await GetAsync<ExecutiveTemplateList>("/api/v1/executives/templates").ConfigureAwait(false);
            StandingOrderDefinition? order = list?.Templates.Find(t => String.Equals(t.Id, template.Trim(), StringComparison.OrdinalIgnoreCase))?.StandingOrder;
            return String.IsNullOrEmpty(order?.Objective) ? null : order;
        }

        private static void Show(ExecutivePreview preview, StandingOrderDefinition? order, bool start)
        {
            AuthorityRendering.Write(preview.Lines, preview.NotCovered, preview.Containment);
            if (preview.Captains.SupportApproval == 0)
                AnsiConsole.MarkupLine("[yellow]No captain it may use can hold an act for approval, so it cannot answer yet.[/] Add a captain on one of these runtimes: " + String.Join(", ", preview.Captains.SupportedRuntimes) + ".");
            if (order == null) return;
            string when = order.Schedule == StandingOrderScheduleEnum.Cron ? order.CronExpression + " (" + (order.TimeZone ?? "UTC") + ")" : "every " + order.MinIntervalMinutes + " to " + order.MaxIntervalMinutes + " minutes";
            AnsiConsole.MarkupLine("[bold]Standing order of the template:[/] " + Markup.Escape(order.Title) + ", " + Markup.Escape(when));
            AnsiConsole.MarkupLine(Markup.Escape(order.Objective));
            AnsiConsole.MarkupLine("[dim]" + (start ? "It starts as soon as the executive is created. Each wake runs an agent and uses your allowance." : "It is kept as a draft and wakes nobody. Add --start-order to start it at once.") + "[/]");
        }
    }
}
