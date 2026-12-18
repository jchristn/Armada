namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Cronos;

    /// <summary>
    /// When a standing order is due: the bounds of its interval, the next instant of an interval or a cron schedule, whether a
    /// due instant was missed by a gap, and the checks that refuse a schedule outside the floor and the ceiling.
    /// </summary>
    public static class StandingOrderSchedule
    {
        #region Public-Members

        /// <summary>
        /// How many occurrences of a cron expression are read to find its shortest gap.
        /// </summary>
        public const int CronSamples = 48;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The order's minimum interval in minutes.
        /// </summary>
        /// <param name="definition">The definition.</param>
        /// <param name="settings">Wake settings.</param>
        /// <returns>Minutes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static int MinMinutes(StandingOrderDefinition definition, WakeSettings settings)
        {
            ArgumentNullException.ThrowIfNull(definition);
            ArgumentNullException.ThrowIfNull(settings);
            return Math.Clamp(definition.MinIntervalMinutes ?? settings.MinIntervalMinutes, WakeSettings.FloorMinutes, WakeSettings.CeilingHours * 60);
        }

        /// <summary>
        /// The order's maximum interval in minutes, never under its minimum.
        /// </summary>
        /// <param name="definition">The definition.</param>
        /// <param name="settings">Wake settings.</param>
        /// <returns>Minutes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static int MaxMinutes(StandingOrderDefinition definition, WakeSettings settings)
        {
            ArgumentNullException.ThrowIfNull(definition);
            ArgumentNullException.ThrowIfNull(settings);
            int max = Math.Clamp(definition.MaxIntervalMinutes ?? settings.MaxIntervalHours * 60, WakeSettings.FloorMinutes, WakeSettings.CeilingHours * 60);
            return Math.Max(max, MinMinutes(definition, settings));
        }

        /// <summary>
        /// Refuse a schedule outside the bounds, a cron expression that does not parse or never fires, and a time zone that
        /// does not exist. The message says what to change.
        /// </summary>
        /// <param name="definition">The definition.</param>
        /// <param name="nowUtc">Now.</param>
        /// <exception cref="ArgumentNullException">Thrown when definition is null.</exception>
        /// <exception cref="StandingOrderRefusedException">The schedule is refused.</exception>
        public static void Check(StandingOrderDefinition definition, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(definition);
            int ceiling = WakeSettings.CeilingHours * 60;
            if (definition.MinIntervalMinutes.HasValue && definition.MinIntervalMinutes.Value < WakeSettings.FloorMinutes)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.ScheduleOutOfBounds,
                    "An order wakes at most every " + WakeSettings.FloorMinutes + " minutes, and " + definition.MinIntervalMinutes.Value + " was asked for. Waking more often costs a model run each time "
                    + "and rarely finds anything new; set MinIntervalMinutes to " + WakeSettings.FloorMinutes + " or more, or use a trigger to wake it when something happens.", "MinIntervalMinutes");
            if (definition.MaxIntervalMinutes.HasValue && definition.MaxIntervalMinutes.Value > ceiling)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.ScheduleOutOfBounds,
                    "An order wakes at least every 7 days (" + ceiling + " minutes), and " + definition.MaxIntervalMinutes.Value + " minutes was asked for. Set MaxIntervalMinutes to " + ceiling + " or less.", "MaxIntervalMinutes");
            if (definition.MaxIntervalMinutes.HasValue && definition.MaxIntervalMinutes.Value < WakeSettings.FloorMinutes)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.ScheduleOutOfBounds,
                    "MaxIntervalMinutes is " + definition.MaxIntervalMinutes.Value + ", under the floor of " + WakeSettings.FloorMinutes + " minutes.", "MaxIntervalMinutes");
            if (definition.MinIntervalMinutes.HasValue && definition.MaxIntervalMinutes.HasValue && definition.MinIntervalMinutes.Value > definition.MaxIntervalMinutes.Value)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.ScheduleOutOfBounds,
                    "MinIntervalMinutes (" + definition.MinIntervalMinutes.Value + ") is more than MaxIntervalMinutes (" + definition.MaxIntervalMinutes.Value + ").", "MinIntervalMinutes");
            if (definition.Schedule != StandingOrderScheduleEnum.Cron) return;

            if (String.IsNullOrWhiteSpace(definition.CronExpression))
                throw new ArgumentException("A Cron order needs CronExpression, for example \"0 7 * * *\" for every morning at seven.", "CronExpression");
            TimeZoneInfo zone = ZoneOf(definition);
            CronExpression cron = Parse(definition.CronExpression);
            DateTime? first = cron.GetNextOccurrence(nowUtc, zone);
            if (!first.HasValue)
                throw new StandingOrderRefusedException(StandingOrderRefusedException.CronNeverFires,
                    "The cron expression \"" + definition.CronExpression.Trim() + "\" never comes due: no date matches all of its fields (for example the 30th of February). Check the day of month and the month.", "CronExpression");
            DateTime previous = first.Value;
            for (int i = 0; i < CronSamples; i++)
            {
                DateTime? next = cron.GetNextOccurrence(previous, zone);
                if (!next.HasValue) break;
                if ((next.Value - previous).TotalMinutes < WakeSettings.FloorMinutes)
                    throw new StandingOrderRefusedException(StandingOrderRefusedException.ScheduleOutOfBounds,
                        "The cron expression \"" + definition.CronExpression.Trim() + "\" comes due " + (int)(next.Value - previous).TotalMinutes + " minute(s) apart, and an order wakes at most every "
                        + WakeSettings.FloorMinutes + " minutes. Use a step of 5 minutes or more, for example \"*/15 * * * *\".", "CronExpression");
                previous = next.Value;
            }
        }

        /// <summary>
        /// The next due instant after an instant: the interval plus jitter for an Interval order, the next occurrence for a Cron
        /// order.
        /// </summary>
        /// <param name="order">The order, with its current interval.</param>
        /// <param name="settings">Wake settings.</param>
        /// <param name="fromUtc">The instant.</param>
        /// <param name="sample">A number in [0, 1) for the jitter.</param>
        /// <returns>The instant, or null when a cron expression no longer fires.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static DateTime? NextAfter(StandingOrder order, WakeSettings settings, DateTime fromUtc, double sample)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(settings);
            if (order.Definition.Schedule == StandingOrderScheduleEnum.Cron) return CronNext(order.Definition, fromUtc);
            int interval = Math.Clamp(order.CurrentIntervalMinutes, MinMinutes(order.Definition, settings), MaxMinutes(order.Definition, settings));
            return fromUtc.AddMinutes(interval).Add(WakeBackoff.Jitter(interval, sample));
        }

        /// <summary>
        /// The next occurrence of a cron order after an instant.
        /// </summary>
        /// <param name="definition">The definition.</param>
        /// <param name="fromUtc">The instant.</param>
        /// <returns>The instant in UTC, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when definition is null.</exception>
        public static DateTime? CronNext(StandingOrderDefinition definition, DateTime fromUtc)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (String.IsNullOrWhiteSpace(definition.CronExpression)) return null;
            try
            {
                return Parse(definition.CronExpression).GetNextOccurrence(DateTime.SpecifyKind(fromUtc, DateTimeKind.Utc), ZoneOf(definition));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>
        /// Whether a due instant was missed by a gap (a stopped Admiral or a host that slept) rather than merely reached late:
        /// for an interval order when it is late by its whole interval, for a cron order when a later occurrence has passed too.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="settings">Wake settings.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>True for a gap.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool IsGap(StandingOrder order, WakeSettings settings, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(order);
            ArgumentNullException.ThrowIfNull(settings);
            if (!order.NextDueUtc.HasValue || order.NextDueUtc.Value > nowUtc) return false;
            if (order.Definition.Schedule == StandingOrderScheduleEnum.Cron)
            {
                DateTime? after = CronNext(order.Definition, order.NextDueUtc.Value);
                return after.HasValue && after.Value <= nowUtc;
            }

            int interval = Math.Clamp(order.CurrentIntervalMinutes, MinMinutes(order.Definition, settings), MaxMinutes(order.Definition, settings));
            return nowUtc - order.NextDueUtc.Value >= TimeSpan.FromMinutes(interval);
        }

        #endregion

        #region Private-Methods

        private static CronExpression Parse(string expression)
        {
            string text = expression.Trim();
            CronFormat format = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length == 6 ? CronFormat.IncludeSeconds : CronFormat.Standard;
            try
            {
                return CronExpression.Parse(text, format);
            }
            catch (CronFormatException ex)
            {
                throw new ArgumentException("The cron expression \"" + text + "\" does not parse: " + ex.Message + " Use five fields (minute hour day month weekday), for example \"0 7 * * 1-5\".", "CronExpression");
            }
        }

        private static TimeZoneInfo ZoneOf(StandingOrderDefinition definition)
        {
            if (String.IsNullOrWhiteSpace(definition.TimeZone)) return TimeZoneInfo.Utc;
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(definition.TimeZone.Trim());
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException)
            {
                throw new ArgumentException("The time zone \"" + definition.TimeZone.Trim() + "\" is not known. Use an IANA name such as \"America/Los_Angeles\", or leave it out for UTC.", "TimeZone");
            }
        }

        #endregion
    }
}
