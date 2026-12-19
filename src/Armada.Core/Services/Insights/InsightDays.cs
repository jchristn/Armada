namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    /// Days of a tenant: where they begin and end in UTC.
    /// </summary>
    internal static class InsightDays
    {
        internal const string Format = "yyyy-MM-dd";

        internal const string Utc = "UTC";

        /// <summary>
        /// The time zone with an IANA name.
        /// </summary>
        /// <param name="name">Name; null or empty is UTC.</param>
        /// <returns>The zone.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is not known.</exception>
        internal static TimeZoneInfo Parse(string? name)
        {
            if (String.IsNullOrWhiteSpace(name) || String.Equals(name.Trim(), Utc, StringComparison.OrdinalIgnoreCase)) return TimeZoneInfo.Utc;
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(name.Trim());
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException)
            {
                throw new ArgumentException("The time zone \"" + name.Trim() + "\" is not known. Use an IANA name such as \"America/Los_Angeles\" or \"UTC\".", nameof(name));
            }
        }

        // A name that this host does not know any more must not stop the rollups.
        internal static TimeZoneInfo OrUtc(string? name)
        {
            try
            {
                return Parse(name);
            }
            catch (ArgumentException)
            {
                return TimeZoneInfo.Utc;
            }
        }

        internal static string NameOf(TimeZoneInfo zone)
        {
            return zone.Equals(TimeZoneInfo.Utc) ? Utc : zone.Id;
        }

        internal static DateOnly Of(DateTime utc, TimeZoneInfo zone)
        {
            return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone));
        }

        // A zone can skip its midnight when its clocks go forward. The day then begins with the first time that exists.
        internal static DateTime StartUtc(DateOnly day, TimeZoneInfo zone)
        {
            DateTime local = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            while (zone.IsInvalidTime(local)) local = local.AddMinutes(15);
            if (zone.IsAmbiguousTime(local))
            {
                // Midnight comes twice when the clocks go back over it. The day begins with the first one.
                TimeSpan offset = TimeSpan.MinValue;
                foreach (TimeSpan candidate in zone.GetAmbiguousTimeOffsets(local)) if (candidate > offset) offset = candidate;
                return DateTime.SpecifyKind(local - offset, DateTimeKind.Utc);
            }

            return TimeZoneInfo.ConvertTimeToUtc(local, zone);
        }

        internal static DateTime EndUtc(DateOnly day, TimeZoneInfo zone)
        {
            return StartUtc(day.AddDays(1), zone);
        }

        internal static string Text(DateOnly day)
        {
            return day.ToString(Format, CultureInfo.InvariantCulture);
        }

        internal static DateOnly Read(string day)
        {
            return DateOnly.ParseExact(day, Format, CultureInfo.InvariantCulture);
        }

        internal static IEnumerable<DateOnly> Range(DateOnly first, DateOnly last)
        {
            for (DateOnly day = first; day <= last; day = day.AddDays(1)) yield return day;
        }
    }
}
