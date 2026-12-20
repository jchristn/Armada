namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Services;

    /// <summary>
    /// Standing orders and wakes in the words a person uses. Every label here is an English catalog key or is translated
    /// by the localizer passed in. Thread-safe: no state.
    /// </summary>
    public static class WakeText
    {
        #region Public-Methods

        /// <summary>
        /// What a wake found, in a word or two.
        /// </summary>
        /// <param name="outcome">Outcome, or null while the wake runs.</param>
        /// <returns>English label.</returns>
        public static string Outcome(WakeOutcomeEnum? outcome)
        {
            switch (outcome)
            {
                case null: return "Awake now";
                case WakeOutcomeEnum.Quiet: return "Nothing found";
                case WakeOutcomeEnum.Acted: return "Acted";
                case WakeOutcomeEnum.Attention: return "Needs a person";
                case WakeOutcomeEnum.Escalated: return "Passed up";
                case WakeOutcomeEnum.Failed: return "Failed";
                case WakeOutcomeEnum.Skipped: return "Skipped";
                case WakeOutcomeEnum.Unreported: return "Not reported";
                default: return outcome.Value.ToString();
            }
        }

        /// <summary>
        /// What an outcome means for the next wake.
        /// </summary>
        /// <param name="outcome">Outcome, or null while the wake runs.</param>
        /// <returns>English sentence.</returns>
        public static string Meaning(WakeOutcomeEnum? outcome)
        {
            switch (outcome)
            {
                case null: return "The wake is still running.";
                case WakeOutcomeEnum.Quiet: return "It looked and found nothing to do. After a quiet wake it waits twice as long.";
                case WakeOutcomeEnum.Acted: return "It did work. It keeps looking as often as before.";
                case WakeOutcomeEnum.Attention: return "It found something a person must decide. The order waits until somebody answers in Needs You.";
                case WakeOutcomeEnum.Escalated: return "It passed the matter to its manager. The order waits until the matter is settled.";
                case WakeOutcomeEnum.Failed: return "The run broke off. It waits twice as long, and three failures in a row pause the order.";
                case WakeOutcomeEnum.Skipped: return "It was due but did not run, for example because of a freeze or a limit.";
                case WakeOutcomeEnum.Unreported: return "The run ended without saying what it found. Three in a row pause the order.";
                default: return outcome.Value.ToString();
            }
        }

        /// <summary>
        /// Theme status an outcome is drawn with: a quiet wake stays in the background.
        /// </summary>
        /// <param name="outcome">Outcome, or null while the wake runs.</param>
        /// <returns>Status name the theme knows.</returns>
        public static string Status(WakeOutcomeEnum? outcome)
        {
            switch (outcome)
            {
                case null: return "Running";
                case WakeOutcomeEnum.Acted: return "Complete";
                case WakeOutcomeEnum.Attention:
                case WakeOutcomeEnum.Escalated:
                case WakeOutcomeEnum.Unreported: return "Warning";
                case WakeOutcomeEnum.Failed: return "Failed";
                default: return "";
            }
        }

        /// <summary>
        /// Why a wake happened.
        /// </summary>
        /// <param name="source">Source.</param>
        /// <returns>English label.</returns>
        public static string Source(WakeSourceEnum source)
        {
            switch (source)
            {
                case WakeSourceEnum.Schedule: return "Its schedule";
                case WakeSourceEnum.Manual: return "A person asked";
                case WakeSourceEnum.Once: return "A one-time wake";
                case WakeSourceEnum.Webhook: return "A webhook";
                case WakeSourceEnum.Event: return "An event in Armada";
                case WakeSourceEnum.GitHub: return "GitHub";
                case WakeSourceEnum.Chat: return "Messages in a chat channel";
                default: return source.ToString();
            }
        }

        /// <summary>
        /// The state of an order: what it waits for comes before whether it is on.
        /// </summary>
        /// <param name="order">Order.</param>
        /// <returns>English label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="order"/> is null.</exception>
        public static string State(StandingOrder order)
        {
            ArgumentNullException.ThrowIfNull(order);
            return order.IsHeld && order.State != StandingOrderStateEnum.Paused ? "Waits for an answer" : order.State.ToString();
        }

        /// <summary>
        /// A length of time, such as "1 h 30 min".
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="minutes">Minutes; below zero counts as zero.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loc"/> is null.</exception>
        public static string Length(ITextLocalizer loc, int minutes)
        {
            ArgumentNullException.ThrowIfNull(loc);
            int left = Math.Max(0, minutes);
            List<string> parts = new List<string>();
            if (left >= 1440) parts.Add(loc.T("{{count}} d", LocalizationArgs.Of("count", left / 1440)));
            left %= 1440;
            if (left >= 60) parts.Add(loc.T("{{count}} h", LocalizationArgs.Of("count", left / 60)));
            left %= 60;
            if (left > 0 || parts.Count == 0) parts.Add(loc.T("{{count}} min", LocalizationArgs.Of("count", left)));
            return String.Join(" ", parts);
        }

        /// <summary>
        /// A time to come, such as "in 25 min".
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="utc">When, or null.</param>
        /// <returns>Translated text, "-" for null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static string Until(TuiContext context, DateTime? utc)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!utc.HasValue) return "-";
            int minutes = (int)Math.Ceiling((utc.Value - context.Clock.UtcNow).TotalMinutes);
            if (minutes <= 0) return context.Loc.T("Due now");
            // Above a day the hours do not help anybody, and above an hour on a day count neither do the minutes.
            int rounded = minutes >= 1440 ? minutes / 1440 * 1440 : minutes;
            return context.Loc.T("in {{time}}", LocalizationArgs.Of("time", Length(context.Loc, rounded)));
        }

        /// <summary>
        /// When an order wakes, in a sentence.
        /// </summary>
        /// <param name="loc">Localizer.</param>
        /// <param name="definition">Definition.</param>
        /// <param name="minMinutes">Shortest interval that applies.</param>
        /// <param name="maxMinutes">Longest interval that applies.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Schedule(ITextLocalizer loc, StandingOrderDefinition definition, int minMinutes, int maxMinutes)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(definition);
            if (definition.Schedule == StandingOrderScheduleEnum.Cron)
            {
                // The dashboard's words: a repeat the form names, with its time, or the expression as it is.
                string zone = String.IsNullOrEmpty(definition.TimeZone) ? "UTC" : definition.TimeZone;
                if (StandingOrderScheduleWords.TryReadNamed(definition.CronExpression, out string days, out string time))
                    return loc.T("{{days}} at {{time}} ({{zone}})", LocalizationArgs.Of("days", loc.T(days), "time", time, "zone", zone));
                return loc.T("Cron {{expression}} ({{zone}})", LocalizationArgs.Of("expression", definition.CronExpression ?? "", "zone", zone));
            }

            if (minMinutes == maxMinutes) return loc.T("Every {{time}}", LocalizationArgs.Of("time", Length(loc, minMinutes)));
            return loc.T("Every {{min}}, less often while nothing happens, up to {{max}}", LocalizationArgs.Of("min", Length(loc, minMinutes), "max", Length(loc, maxMinutes)));
        }

        /// <summary>
        /// Read a length of time a person typed: minutes, or a number with m, h or d.
        /// </summary>
        /// <param name="text">Text, such as 30, 90m, 2h or 1d.</param>
        /// <returns>Minutes, or null when it does not read as one.</returns>
        public static int? ParseLength(string? text)
        {
            string value = (text ?? "").Trim().ToLowerInvariant();
            if (value.Length == 0) return null;
            int factor = 1;
            char unit = value[value.Length - 1];
            if (unit == 'm' || unit == 'h' || unit == 'd')
            {
                factor = unit == 'd' ? 1440 : unit == 'h' ? 60 : 1;
                value = value.Substring(0, value.Length - 1).Trim();
            }

            return Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number <= 1000000 ? number * factor : null;
        }

        /// <summary>
        /// A length of time as a person would type it back: whole hours and days keep their unit.
        /// </summary>
        /// <param name="minutes">Minutes, or null.</param>
        /// <returns>Text <see cref="ParseLength"/> reads, empty for null.</returns>
        public static string Typed(int? minutes)
        {
            if (!minutes.HasValue) return "";
            int value = minutes.Value;
            if (value > 0 && value % 1440 == 0) return (value / 1440).ToString(CultureInfo.InvariantCulture) + "d";
            if (value > 0 && value % 60 == 0) return (value / 60).ToString(CultureInfo.InvariantCulture) + "h";
            return value.ToString(CultureInfo.InvariantCulture) + "m";
        }

        #endregion
    }
}
