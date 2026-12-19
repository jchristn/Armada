namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client.Models;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Show or set the share of planted defects a reviewer must have found before it may review work of a tier. Armada sets
    /// none; only a signed-in person does.
    /// </summary>
    [Description("Show or set the share of planted defects a reviewer must have found")]
    public class BatteryMinimumCommand : BaseCommand<BatteryMinimumSettings>
    {
        private const string _Path = "/api/v1/settings";

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, BatteryMinimumSettings settings, CancellationToken cancellationToken)
        {
            bool change = settings.Economy != null || settings.Standard != null || settings.Premium != null;
            foreach (string? value in new[] { settings.Economy, settings.Standard, settings.Premium })
            {
                if (value == null || IsOff(value) || Percent(value).HasValue) continue;
                HelmConsole.Error.MarkupLine("[red]Not a percent from 0 to 100, or off: " + Markup.Escape(value) + "[/]");
                return 1;
            }

            VerificationSettings? now = (await GetAsync<SettingsData>(_Path).ConfigureAwait(false))?.Verification;
            if (now == null)
            {
                HelmConsole.Error.MarkupLine("[red]This Admiral has no minimum for reviewers, or you may not read it.[/]");
                return 1;
            }

            if (change)
            {
                // The server replaces the whole object, so the tiers that were not named go along as they are.
                TierRateSettings wanted = new TierRateSettings
                {
                    Economy = Next(settings.Economy, now.MinDetectionRate.Economy),
                    Standard = Next(settings.Standard, now.MinDetectionRate.Standard),
                    Premium = Next(settings.Premium, now.MinDetectionRate.Premium)
                };
                SettingsData? saved = await PutAsync<SettingsData>(_Path, new SettingsData { Verification = new VerificationSettings { MinDetectionRate = wanted } }).ConfigureAwait(false);
                if (saved?.Verification == null) return 1;
                now = saved.Verification;
            }

            if (IsJsonMode(settings))
            {
                WriteJson(now);
                return 0;
            }

            if (change) AnsiConsole.MarkupLine("[green]Saved.[/] It applies from the next review.");
            AnsiConsole.MarkupLine("The share of planted defects a reviewer must have found before it may review work of a tier:");
            AnsiConsole.MarkupLine("  Economy:  " + Say(now.MinDetectionRate.Economy));
            AnsiConsole.MarkupLine("  Standard: " + Say(now.MinDetectionRate.Standard));
            AnsiConsole.MarkupLine("  Premium:  " + Say(now.MinDetectionRate.Premium));
            AnsiConsole.MarkupLine("[dim]A reviewer measured below it does not get the review: the work waits, or goes on with a note, as the Judge strength rule of the pipeline says. A reviewer that was never measured is not refused.[/]");
            return 0;
        }

        private static bool IsOff(string value)
        {
            return String.Equals(value.Trim(), "off", StringComparison.OrdinalIgnoreCase);
        }

        private static double? Percent(string value)
        {
            return Double.TryParse(value.Trim().TrimEnd('%'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double percent) && percent >= 0 && percent <= 100 ? percent : null;
        }

        private static double? Next(string? asked, double? now)
        {
            if (asked == null) return now;
            return IsOff(asked) ? null : Percent(asked) / 100;
        }

        private static string Say(double? share)
        {
            return share.HasValue ? Math.Round(share.Value * 100, 1).ToString(CultureInfo.InvariantCulture) + "%" : "not set, nobody is refused";
        }
    }
}
