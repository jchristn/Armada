namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Restart the Admiral server: stop it if it is running, wait for it to exit, then start it again.
    /// Reuses <see cref="ServerStartCommand"/> for the start half so restart and start stay in lockstep.
    /// </summary>
    [Description("Restart the Admiral server")]
    public class ServerRestartCommand : BaseCommand<ServerRestartSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ServerRestartSettings settings, CancellationToken cancellationToken)
        {
            AdmiralTarget target = GetTarget();
            if (!HelmConfirmation.Ask(settings.Yes, IsJsonMode(settings), "Restart the Admiral" + (target.IsLocal ? "" : " at " + target.Describe()) + "?",
                "The dashboard, the API and every client lose it until it answers again.")) return 1;

            if (!target.IsLocal) return await RestartRemoteAsync(target, cancellationToken).ConfigureAwait(false);
            if (!await StopRunningServerAsync(target, cancellationToken).ConfigureAwait(false)) return 1;
            ServerStartCommand start = new ServerStartCommand();
            start.Validate(context, settings);
            return await start.ExecuteAsync(context, settings, cancellationToken).ConfigureAwait(false);
        }

        private async Task<int> RestartRemoteAsync(AdmiralTarget target, CancellationToken cancellationToken)
        {
            using (HttpClient client = CreateAdminHttpClient(TimeSpan.FromSeconds(10)))
            {
                HttpResponseMessage response;
                try
                {
                    response = await client.PostAsync(target.BaseUrl + "/api/v1/server/restart", null, cancellationToken).ConfigureAwait(false);
                }
                catch (HttpRequestException)
                {
                    throw new AdmiralTargetException(AdmiralTargetErrorEnum.Unreachable, "Cannot reach the Admiral at " + target.Describe() + "; nothing was restarted.");
                }

                if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                    throw CredentialError(target, response.StatusCode, "POST /api/v1/server/restart");
                if (!response.IsSuccessStatusCode)
                {
                    HelmConsole.Error.MarkupLine("[red]The Admiral could not restart:[/] HTTP " + (int)response.StatusCode + " " + Markup.Escape(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false)));
                    return 1;
                }
            }

            AnsiConsole.MarkupLine("[green]Restart requested[/] on " + Markup.Escape(target.Describe()) + "; waiting for it to answer again...");
            using HttpClient poll = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            RestartWaitResultEnum result = await WaitForRestartAsync(
                async token =>
                {
                    try
                    {
                        return (await poll.GetAsync(target.BaseUrl + "/api/v1/status/health", token).ConfigureAwait(false)).IsSuccessStatusCode;
                    }
                    catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
                    {
                        return false;
                    }
                },
                TimeSpan.FromSeconds(60),
                TimeSpan.FromSeconds(1),
                TimeProvider.System,
                cancellationToken).ConfigureAwait(false);

            if (result == RestartWaitResultEnum.BackUp)
            {
                AnsiConsole.MarkupLine("[green]Admiral is back up.[/]");
                return 0;
            }

            AnsiConsole.MarkupLine(result == RestartWaitResultEnum.DidNotReturn
                ? "[gold1]The Admiral stopped but did not answer again within 60 seconds; check it on its host.[/]"
                : "[gold1]The Admiral kept answering; the restart may not have happened. Check admiral.log on its host.[/]");
            return 1;
        }

        /// <summary>
        /// Poll until the Admiral has gone down and answered again, or the timeout elapses. The timeout is measured on
        /// the monotonic clock of <paramref name="time"/>: a wall-clock deadline expired early when the clock jumped (the
        /// laptop running the CLI slept and woke).
        /// </summary>
        /// <param name="isUp">Health probe; true when the Admiral answers.</param>
        /// <param name="timeout">How long to wait.</param>
        /// <param name="interval">Delay before each probe.</param>
        /// <param name="time">Time source.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The outcome.</returns>
        internal static async Task<RestartWaitResultEnum> WaitForRestartAsync(
            Func<CancellationToken, Task<bool>> isUp,
            TimeSpan timeout,
            TimeSpan interval,
            TimeProvider time,
            CancellationToken token = default)
        {
            if (isUp == null) throw new ArgumentNullException(nameof(isUp));
            if (time == null) throw new ArgumentNullException(nameof(time));

            long started = time.GetTimestamp();
            bool wentDown = false;
            while (time.GetElapsedTime(started) < timeout)
            {
                await Task.Delay(interval, token).ConfigureAwait(false);
                bool up = await isUp(token).ConfigureAwait(false);
                if (!up) wentDown = true;
                else if (wentDown) return RestartWaitResultEnum.BackUp;
            }

            return wentDown ? RestartWaitResultEnum.DidNotReturn : RestartWaitResultEnum.NeverWentDown;
        }

        // The replacement starts only when the old Admiral is gone: one that still answers would be taken for the new one.
        private async Task<bool> StopRunningServerAsync(AdmiralTarget target, CancellationToken cancellationToken)
        {
            HttpStatusCode? refused = null;
            bool stopped = await StopLocalServerAndWaitAsync(async () =>
            {
                AnsiConsole.MarkupLine("[green]Stopping Admiral server...[/]");
                using HttpClient client = CreateAdminHttpClient(TimeSpan.FromSeconds(5));
                using HttpResponseMessage response = await client.PostAsync(GetBaseUrl() + "/api/v1/server/stop", null, cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode) return;
                if (response.StatusCode == HttpStatusCode.Unauthorized && await OldAdmiral.StopAsync(GetBaseUrl(), cancellationToken).ConfigureAwait(false)) return;
                refused = response.StatusCode;
                throw new HttpRequestException("stop refused", null, response.StatusCode);
            }, cancellationToken).ConfigureAwait(false);
            if (stopped) return true;

            if (refused == HttpStatusCode.Unauthorized || refused == HttpStatusCode.Forbidden)
                throw CredentialError(target, refused.Value, "POST /api/v1/server/stop");
            HelmConsole.Error.MarkupLine(refused != null
                ? "[red]Not restarted: the Admiral refused to stop (HTTP " + (int)refused.Value + ").[/]"
                : "[red]Not restarted: the Admiral still answers. Stop it with [green]armada server stop[/], then run [green]armada server start[/].[/]");
            return false;
        }
    }
}
