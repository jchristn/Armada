namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Ask for a one-time wake of an employee.
    /// </summary>
    [Description("Wake an employee once, at a time or after a delay")]
    public class WakeScheduleCommand : BaseCommand<WakeScheduleSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, WakeScheduleSettings settings, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(settings.After) == String.IsNullOrWhiteSpace(settings.At)) throw new ArgumentException("Give --after, for example --after 2h, or --at, for example --at \"2027-01-04 09:00\".");
            ScheduleWakeRequest request = new ScheduleWakeRequest { EmployeeId = settings.Employee, Note = settings.Note };
            if (!String.IsNullOrWhiteSpace(settings.After)) request.AfterMinutes = ParseMinutes(settings.After);
            else request.AtUtc = ParseTime(settings.At!);
            Wake? wake = await PostAsync<Wake>("/api/v1/wakes", request).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteResponseJson(wake);
                return 0;
            }

            if (wake == null) return 1;
            AnsiConsole.MarkupLine("[green]" + Markup.Escape(settings.Employee) + "[/] wakes once " + ListNotes.When(wake.DueUtc) + " (" + Markup.Escape(wake.Id) + ").");
            AnsiConsole.MarkupLine("[dim]Cancel it with: armada wake cancel " + Markup.Escape(wake.Id) + "[/]");
            return 0;
        }

        /// <summary>
        /// Minutes of a delay such as 30m, 2h or 3d. A number alone is minutes.
        /// </summary>
        /// <param name="text">The delay.</param>
        /// <returns>Minutes.</returns>
        /// <exception cref="ArgumentException">Thrown when it is no delay.</exception>
        internal static int ParseMinutes(string text)
        {
            string value = (text ?? "").Trim().ToLowerInvariant();
            int factor = value.EndsWith('d') ? 24 * 60 : value.EndsWith('h') ? 60 : 1;
            string number = value.TrimEnd('d', 'h', 'm');
            if (value.Length - number.Length > 1 || !Int32.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out int amount) || amount > 1000000)
                throw new ArgumentException("--after takes a number of minutes, hours or days, for example 30m, 2h or 3d.");
            return (int)Math.Min((long)amount * factor, Int32.MaxValue);
        }

        /// <summary>
        /// A time, in this computer's time zone unless it has an offset.
        /// </summary>
        /// <param name="text">The time.</param>
        /// <returns>The time in UTC.</returns>
        /// <exception cref="ArgumentException">Thrown when it is no time.</exception>
        internal static DateTime ParseTime(string text)
        {
            if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTimeOffset time))
                throw new ArgumentException("--at takes a time, for example \"2027-01-04 09:00\".");
            return time.UtcDateTime;
        }
    }
}
