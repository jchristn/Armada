namespace Armada.Core.Services.Pricing
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    /// A parsed rate version: the standard price of each billable dimension, in effect on the UTC days from
    /// <see cref="EffectiveFromUtc"/> (inclusive, null means no lower bound) to <see cref="EffectiveToUtc"/> (exclusive,
    /// null means still in effect).
    /// </summary>
    public class PricingRateVersion
    {
        #region Public-Members

        /// <summary>
        /// First UTC day the version applies, or null.
        /// </summary>
        public DateTime? EffectiveFromUtc { get; set; } = null;

        /// <summary>
        /// First UTC day the version no longer applies, or null.
        /// </summary>
        public DateTime? EffectiveToUtc { get; set; } = null;

        /// <summary>
        /// Prices keyed by Weathertop dimension (for example input_tokens), case-insensitive.
        /// </summary>
        public Dictionary<string, PricingUnitPrice> Prices { get; } = new Dictionary<string, PricingUnitPrice>(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public PricingRateVersion()
        {
        }

        /// <summary>
        /// Parse a Weathertop rate version. Prices that are not decimal strings, are negative, or have no positive unit
        /// count are left out (never guessed). Unparsable dates are treated as no bound.
        /// </summary>
        /// <param name="version">Weathertop version.</param>
        /// <returns>Parsed version.</returns>
        /// <exception cref="ArgumentNullException">Thrown when version is null.</exception>
        public static PricingRateVersion FromWeathertop(WeathertopRateVersion version)
        {
            if (version == null) throw new ArgumentNullException(nameof(version));
            PricingRateVersion result = new PricingRateVersion();
            result.EffectiveFromUtc = ParseDay(version.EffectiveFrom);
            result.EffectiveToUtc = ParseDay(version.EffectiveTo);
            foreach (WeathertopPriceComponent component in version.Prices ?? new List<WeathertopPriceComponent>())
            {
                if (component == null || String.IsNullOrWhiteSpace(component.Dimension) || component.Per <= 0) continue;
                if (!Decimal.TryParse(component.Price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal price)) continue;
                if (price < 0) continue;
                result.Prices[component.Dimension.Trim()] = new PricingUnitPrice(price, component.Per);
            }

            return result;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the version applies on the UTC day of a timestamp.
        /// </summary>
        /// <param name="timestampUtc">Timestamp.</param>
        /// <returns>True when in effect.</returns>
        public bool Covers(DateTime timestampUtc)
        {
            DateTime day = timestampUtc.Kind == DateTimeKind.Local ? timestampUtc.ToUniversalTime().Date : timestampUtc.Date;
            if (EffectiveFromUtc.HasValue && day < EffectiveFromUtc.Value) return false;
            if (EffectiveToUtc.HasValue && day >= EffectiveToUtc.Value) return false;
            return true;
        }

        /// <summary>
        /// Parse a yyyy-MM-dd day as a UTC date, or null.
        /// </summary>
        /// <param name="text">Day text.</param>
        /// <returns>UTC midnight, or null.</returns>
        public static DateTime? ParseDay(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            string value = text.Trim();
            if (value.Length > 10) value = value.Substring(0, 10);
            if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed))
                return DateTime.SpecifyKind(parsed.Date, DateTimeKind.Utc);
            return null;
        }

        #endregion
    }
}
