namespace Armada.Core.Services.Insights
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The number rules of Insights: every value says what it was counted from, a rate over fewer than five is withheld, a
    /// missing value is unavailable with a reason and never zero, and two values differ only when their intervals do not overlap.
    /// </summary>
    internal static class InsightNumbers
    {
        private const double _MicrosPerDollar = 1000000;

        internal static InsightValue From(InsightMeasure measure, InsightTally tally)
        {
            if (measure.Missing != null && tally.Of(measure.Top) == 0 && tally.Of(new[] { measure.Missing }) != 0) return Unavailable(measure.Definition, measure.MissingReason ?? "It is not known.");
            InsightValue value = Compute(measure.Definition, tally.Of(measure.Top), measure.Bottom.Length == 0 ? null : tally.Of(measure.Bottom), measure.Scale);
            value.Estimated = tally.IsEstimated(measure.Top) || tally.IsEstimated(measure.Bottom);
            return value;
        }

        internal static InsightValue Compute(InsightDefinition definition, long numerator, long? denominator, double scale = 1)
        {
            ArgumentNullException.ThrowIfNull(definition);
            InsightValue value = new InsightValue { DefinitionId = definition.Id, Unit = definition.Unit, Numerator = numerator, Denominator = denominator };
            if (denominator == null)
            {
                value.Value = definition.Unit == InsightUnitEnum.Usd ? numerator / _MicrosPerDollar : numerator;
                value.Text = definition.Unit == InsightUnitEnum.Usd ? "$" + value.Value.Value.ToString("N2", CultureInfo.InvariantCulture) : definition.Unit == InsightUnitEnum.Milliseconds ? Duration(numerator) : Number(numerator);
                return value;
            }

            string counts = Number(numerator) + (definition.Kind == InsightKindEnum.Proportion || definition.Kind == InsightKindEnum.Share ? " of " : " for ") + Number(denominator.Value);
            if (denominator.Value == 0 || denominator.Value < definition.SmallestDenominator)
            {
                value.Withheld = true;
                value.Text = counts + (denominator.Value == 0 ? "" : " (too few for a rate)");
                return value;
            }

            double rate = numerator * scale / denominator.Value;
            value.Value = rate;
            switch (definition.Kind)
            {
                case InsightKindEnum.Proportion:
                    // Two counts of two tables can disagree by a row that was still being written.
                    int of = (int)Math.Min(Int32.MaxValue, denominator.Value);
                    int part = (int)Math.Clamp(numerator, 0, of);
                    value.Lower = WilsonScoreInterval.Lower(part, of);
                    value.Upper = WilsonScoreInterval.Upper(part, of);
                    value.Text = counts + " (" + Percent(rate) + "%, " + Percent(value.Lower.Value) + " to " + Percent(value.Upper.Value) + ")";
                    break;
                case InsightKindEnum.Ratio:
                    value.Lower = PoissonLower(numerator) * scale / denominator.Value;
                    value.Upper = PoissonUpper(numerator) * scale / denominator.Value;
                    value.Text = counts + " (" + Decimal(rate) + ", " + Decimal(value.Lower.Value) + " to " + Decimal(value.Upper.Value) + ")";
                    break;
                case InsightKindEnum.Share:
                    value.Text = Percent(rate) + "%";
                    break;
                default:
                    value.Text = counts + " (" + Decimal(rate) + ")";
                    break;
            }

            return value;
        }

        internal static InsightValue FromDurations(InsightDefinition definition, InsightDurations? measured)
        {
            if (measured == null || measured.Count == 0) return Unavailable(definition, "Nothing to measure in this range.");
            return new InsightValue
            {
                DefinitionId = definition.Id, Unit = definition.Unit, Numerator = measured.Count, Value = measured.MedianMs, P90 = measured.P90Ms,
                Text = Duration(measured.MedianMs) + " (90th percentile " + Duration(measured.P90Ms) + ", " + Number(measured.Count) + " measured)"
            };
        }

        internal static InsightValue Unavailable(InsightDefinition definition, string reason)
        {
            return new InsightValue { DefinitionId = definition.Id, Unit = definition.Unit, Unavailable = true, UnavailableReason = reason, Text = "Unavailable: " + reason };
        }

        internal static InsightComparison Compare(InsightDefinition definition, InsightValue before, InsightValue after)
        {
            InsightComparison comparison = new InsightComparison { Key = definition.Id, DefinitionId = definition.Id, Before = before, After = after };
            if (before.Unavailable || after.Unavailable)
            {
                comparison.Verdict = InsightVerdictEnum.Unavailable;
                comparison.Text = definition.Name + ": " + (after.Unavailable ? after.UnavailableReason : "no value before. " + before.UnavailableReason);
                return comparison;
            }

            string sizes = " (" + Size(definition, before) + " before, " + Size(definition, after) + " after)";
            bool interval = definition.Kind == InsightKindEnum.Proportion || definition.Kind == InsightKindEnum.Ratio;
            if (!interval)
            {
                comparison.Verdict = before.Withheld || after.Withheld ? InsightVerdictEnum.NotEnoughData : InsightVerdictEnum.NotCompared;
                comparison.Text = definition.Name + ": " + after.Text + ", " + before.Text + " before";
                return comparison;
            }

            if (before.Withheld || after.Withheld)
            {
                comparison.Verdict = InsightVerdictEnum.NotEnoughData;
                comparison.Text = definition.Name + ": not enough data yet" + sizes;
                return comparison;
            }

            bool higher = after.Lower > before.Upper;
            bool lower = after.Upper < before.Lower;
            if (!higher && !lower)
            {
                comparison.Verdict = InsightVerdictEnum.NoMeasurableChange;
                comparison.Text = definition.Name + ": no measurable change yet" + sizes;
                return comparison;
            }

            if (definition.HigherIsBetter == null)
            {
                comparison.Verdict = InsightVerdictEnum.NotCompared;
                comparison.Text = definition.Name + ": " + (higher ? "higher" : "lower") + ", " + after.Text + ", " + before.Text + " before";
                return comparison;
            }

            comparison.Verdict = higher == definition.HigherIsBetter ? InsightVerdictEnum.Better : InsightVerdictEnum.Worse;
            comparison.Text = definition.Name + ": " + (comparison.Verdict == InsightVerdictEnum.Better ? "better" : "worse") + ", " + after.Text + ", " + before.Text + " before";
            return comparison;
        }

        /// <summary>
        /// Two units at most, without a second one that is zero.
        /// </summary>
        internal static string Duration(double milliseconds)
        {
            TimeSpan span = TimeSpan.FromMilliseconds(milliseconds);
            if (span.TotalDays >= 1) return Units((long)span.TotalDays, "d", span.Hours, "h");
            if (span.TotalHours >= 1) return Units(span.Hours, "h", span.Minutes, "min");
            if (span.TotalMinutes >= 1) return Units(span.Minutes, "min", span.Seconds, "s");
            if (milliseconds > 0 && milliseconds < 100) return Math.Ceiling(milliseconds).ToString("0", CultureInfo.InvariantCulture) + " ms";
            return span.TotalSeconds.ToString(span.TotalSeconds < 10 ? "0.#" : "0", CultureInfo.InvariantCulture) + " s";
        }

        /// <summary>
        /// The value of the range before, when only a part of that range was counted. A sum over fewer days is no sum of the range.
        /// A rate, a median and a headcount stand for themselves.
        /// </summary>
        internal static InsightValue WholeOnly(InsightDefinition definition, InsightValue before, int counted, int days)
        {
            if (before.Unavailable || counted >= days || definition.Kind != InsightKindEnum.Count || definition.Id == InsightCatalog.Employees) return before;
            return Unavailable(definition, "Only " + counted.ToString(CultureInfo.InvariantCulture) + " of the " + days.ToString(CultureInfo.InvariantCulture) + " days before were counted, so there is nothing to compare with.");
        }

        private static string Units(long first, string firstUnit, int second, string secondUnit)
        {
            return Number(first) + " " + firstUnit + (second == 0 ? "" : " " + second.ToString(CultureInfo.InvariantCulture) + " " + secondUnit);
        }

        // Byar's approximation of the exact 95% Poisson interval of a count.
        private static double PoissonLower(long count)
        {
            if (count <= 0) return 0;
            double root = 1 - 1.0 / (9.0 * count) - WilsonScoreInterval.Z95 / (3.0 * Math.Sqrt(count));
            return Math.Max(0, count * root * root * root);
        }

        private static double PoissonUpper(long count)
        {
            double next = count + 1.0;
            double root = 1 - 1.0 / (9.0 * next) + WilsonScoreInterval.Z95 / (3.0 * Math.Sqrt(next));
            return next * root * root * root;
        }

        private static string Size(InsightDefinition definition, InsightValue value)
        {
            return Number(value.Denominator ?? value.Numerator ?? 0) + " " + (definition.Denominator ?? "items").ToLowerInvariant();
        }

        private static string Percent(double rate)
        {
            return Math.Round(rate * 100, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        }

        private static string Decimal(double value)
        {
            return value.ToString(value >= 10 ? "0.0" : "0.00", CultureInfo.InvariantCulture);
        }

        private static string Number(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
