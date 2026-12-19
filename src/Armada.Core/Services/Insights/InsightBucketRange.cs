namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One point of a trend: the days it covers within the range.
    /// </summary>
    internal sealed class InsightBucketRange
    {
        internal DateOnly First { get; set; } = DateOnly.MinValue;

        internal DateOnly Last { get; set; } = DateOnly.MinValue;

        internal static List<InsightBucketRange> Cut(DateOnly from, DateOnly to, InsightBucketEnum bucket)
        {
            List<InsightBucketRange> ranges = new List<InsightBucketRange>();
            DateOnly at = from;
            while (at <= to)
            {
                DateOnly next = bucket switch
                {
                    InsightBucketEnum.Day => at.AddDays(1),
                    InsightBucketEnum.Week => at.AddDays(7 - ((int)at.DayOfWeek + 6) % 7),
                    _ => new DateOnly(at.Year, at.Month, 1).AddMonths(1)
                };
                DateOnly last = next.AddDays(-1);
                ranges.Add(new InsightBucketRange { First = at, Last = last > to ? to : last });
                at = next;
            }

            return ranges;
        }
    }
}
