namespace Armada.Core.Services
{
    using System;
    using System.Globalization;
    using System.Text.RegularExpressions;

    /// <summary>
    /// A cron schedule of a standing order in the dashboard's words (<c>lib/standingOrders.ts</c> <c>scheduleText</c>): every
    /// day, Monday to Friday or one weekday ("Every Friday") with a time, and any other expression as it is. The words are English catalog keys. Thread-safe: no state.
    /// </summary>
    public static class StandingOrderScheduleWords
    {
        #region Private-Members

        private static readonly string[] _Weekdays = new[] { "Every Sunday", "Every Monday", "Every Tuesday", "Every Wednesday", "Every Thursday", "Every Friday", "Every Saturday", "Every Sunday" };

        private static readonly Regex _Named = new Regex(@"^(\d{1,2}) (\d{1,2}) \* \* (\*|1-5|[0-7])$", RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a cron expression that can be said in words: every day, Monday to Friday or one weekday.
        /// </summary>
        /// <param name="expression">Cron expression, such as "0 6 * * 1".</param>
        /// <param name="days">The repeat as an English catalog key, such as "Every Monday"; empty when not named.</param>
        /// <param name="time">The time as HH:mm, such as "06:00"; empty when not named.</param>
        /// <returns>True when the expression can be said in words.</returns>
        public static bool TryReadNamed(string? expression, out string days, out string time)
        {
            days = "";
            time = "";
            Match match = _Named.Match((expression ?? "").Trim());
            if (!match.Success) return false;
            int minute = Int32.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            int hour = Int32.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            if (minute > 59 || hour > 23) return false;
            string repeat = match.Groups[3].Value;
            days = repeat == "*" ? "Every day" : repeat == "1-5" ? "Monday to Friday" : _Weekdays[Int32.Parse(repeat, CultureInfo.InvariantCulture)];
            time = hour.ToString("00", CultureInfo.InvariantCulture) + ":" + minute.ToString("00", CultureInfo.InvariantCulture);
            return true;
        }

        /// <summary>
        /// A cron schedule in English words, such as "Every Monday at 06:00 (UTC)" or "Cron */15 * * * * (UTC)".
        /// </summary>
        /// <param name="expression">Cron expression.</param>
        /// <param name="timeZone">Time zone, or null or empty for UTC.</param>
        /// <returns>The words.</returns>
        public static string Cron(string? expression, string? timeZone)
        {
            string zone = String.IsNullOrEmpty(timeZone) ? "UTC" : timeZone;
            if (TryReadNamed(expression, out string days, out string time)) return days + " at " + time + " (" + zone + ")";
            return "Cron " + (expression ?? "").Trim() + " (" + zone + ")";
        }

        #endregion
    }
}
