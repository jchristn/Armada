namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Helm.Infrastructure;
    using Armada.Server.Responses;

    /// <summary>
    /// Land the finished work of a mission that has not landed. The Admiral decides whether it can; a refusal ends the
    /// command with the Admiral's message and a failing exit code.
    /// </summary>
    [Description("Retry the landing of a mission's finished work")]
    public class MissionRetryLandingCommand : BaseCommand<MissionRetryLandingSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, MissionRetryLandingSettings settings, CancellationToken cancellationToken)
        {
            bool json = IsJsonMode(settings);
            string missionId = await ResolveMissionIdAsync(settings.Id).ConfigureAwait(false);
            string path = "/api/v1/missions/" + Uri.EscapeDataString(missionId);

            Mission? mission;
            try
            {
                mission = await GetAsync<Mission>(path).ConfigureAwait(false);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
            {
                mission = null;
            }

            if (mission == null)
            {
                HelmConsole.Error.MarkupLine($"[red]Mission not found:[/] {Markup.Escape(missionId)}");
                return 1;
            }

            if (!json)
            {
                AnsiConsole.MarkupLine($"[dodgerblue1]Mission:[/]  {Markup.Escape(mission.Id)}");
                AnsiConsole.MarkupLine($"[dodgerblue1]Title:[/]    {Markup.Escape(mission.Title)}");
                AnsiConsole.MarkupLine($"[dodgerblue1]Status:[/]   {StatusWords.Name(mission.Status.ToString())}");
            }

            if (!HelmConfirmation.Ask(settings.Yes, json, "Retry the landing of this mission?",
                "It can merge the work into the target branch and push it, or open a pull request.")) return 1;

            MissionLandingResult? result;
            try
            {
                result = await PostAsync<MissionLandingResult>(path + "/retry-landing", new { }).ConfigureAwait(false);
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                HelmConsole.Error.MarkupLine("[red]The Admiral did not answer in time.[/] The landing may still be running.");
                HelmConsole.Error.MarkupLine("  See [green]armada mission show " + Markup.Escape(mission.Id) + "[/] before you try again.");
                return 1;
            }

            if (result == null || String.IsNullOrEmpty(result.Status))
            {
                HelmConsole.Error.MarkupLine("[red]The Admiral did not say what happened to the landing.[/] See [green]armada mission show " + Markup.Escape(mission.Id) + "[/].");
                return 1;
            }

            if (json)
            {
                WriteResponseJson(result);
                return 0;
            }

            await WriteResultAsync(result, mission.Id, path).ConfigureAwait(false);
            return 0;
        }

        private async Task WriteResultAsync(MissionLandingResult result, string missionId, string path)
        {
            string status = result.MissionStatus.HasValue ? " Mission status: [bold]" + result.MissionStatus.Value + "[/]" : "";
            switch (result.Status)
            {
                case "landed":
                    AnsiConsole.MarkupLine("[green]The work landed.[/]" + status);
                    return;
                case "queued":
                    AnsiConsole.MarkupLine("[gold1]The work is queued.[/] It has not landed yet; the merge queue lands it." + status);
                    AnsiConsole.MarkupLine("  Follow it with [green]armada mission show " + Markup.Escape(missionId) + "[/].");
                    return;
                case "pull_request_open":
                    string? url = await ReadPullRequestAsync(path).ConfigureAwait(false);
                    AnsiConsole.MarkupLine("[gold1]A pull request is open.[/] The work lands when it is merged." + status);
                    if (!String.IsNullOrWhiteSpace(url)) AnsiConsole.Profile.Out.Writer.WriteLine("  " + url);
                    return;
                default:
                    AnsiConsole.MarkupLine("[gold1]The Admiral answered:[/] " + Markup.Escape(result.Status) + "." + status);
                    return;
            }
        }

        // The landing went through: a failure to read the address must not turn it into an error.
        private async Task<string?> ReadPullRequestAsync(string path)
        {
            try
            {
                return (await GetAsync<Mission>(path).ConfigureAwait(false))?.PrUrl;
            }
            catch (Exception ex) when (ex is AdmiralTargetException || ex is HttpRequestException || ex is TaskCanceledException)
            {
                return null;
            }
        }

        private async Task<string> ResolveMissionIdAsync(string identifier)
        {
            if (identifier.StartsWith("msn_", StringComparison.Ordinal)) return identifier;

            EnumerationResult<Mission> missions = await GetAllAsync<Mission>("/api/v1/missions").ConfigureAwait(false);
            return EntityResolver.ResolveMission(missions.Objects, identifier)?.Id ?? identifier;
        }
    }
}
