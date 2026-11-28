namespace Armada.Core.Services.Pricing
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// An immutable snapshot of the Weathertop rate cards (every provider and model, deprecated ones included) with model
    /// matching cached per recorded model id.
    /// </summary>
    public class PricingCatalog
    {
        #region Public-Members

        /// <summary>
        /// When the rates were fetched (UTC).
        /// </summary>
        public DateTime RetrievedUtc { get; }

        /// <summary>
        /// Day the rates are in effect on, as Weathertop reported it.
        /// </summary>
        public string? AsOf { get; }

        /// <summary>
        /// Provider ids in the catalog, lower case.
        /// </summary>
        public HashSet<string> Providers { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Models in the catalog.
        /// </summary>
        public int ModelCount { get; }

        #endregion

        #region Private-Members

        private readonly Dictionary<string, List<PricingModelEntry>> _ByProvider = new Dictionary<string, List<PricingModelEntry>>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, PricingModelMatch> _Matches = new ConcurrentDictionary<string, PricingModelMatch>(StringComparer.Ordinal);
        private static readonly PricingModelMatch _NoMatch = new PricingModelMatch();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build a catalog from model entries.
        /// </summary>
        /// <param name="entries">Entries.</param>
        /// <param name="retrievedUtc">When they were fetched.</param>
        /// <param name="asOf">Day they are in effect on.</param>
        /// <exception cref="ArgumentNullException">Thrown when entries is null.</exception>
        public PricingCatalog(IEnumerable<PricingModelEntry> entries, DateTime retrievedUtc, string? asOf)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            RetrievedUtc = retrievedUtc;
            AsOf = asOf;
            int count = 0;
            foreach (PricingModelEntry entry in entries)
            {
                if (entry == null || String.IsNullOrWhiteSpace(entry.Provider) || String.IsNullOrWhiteSpace(entry.Model)) continue;
                string provider = entry.Provider.Trim().ToLowerInvariant();
                entry.Provider = provider;
                if (!_ByProvider.TryGetValue(provider, out List<PricingModelEntry>? list))
                {
                    list = new List<PricingModelEntry>();
                    _ByProvider[provider] = list;
                    Providers.Add(provider);
                }

                if (list.Any(existing => String.Equals(existing.Model, entry.Model, StringComparison.OrdinalIgnoreCase))) continue;
                list.Add(entry);
                count++;
            }

            ModelCount = count;
        }

        /// <summary>
        /// Build a catalog from a Weathertop /v1/rates response. Cards without a version or without a provider and model
        /// are skipped.
        /// </summary>
        /// <param name="rates">Response.</param>
        /// <param name="retrievedUtc">When it was fetched.</param>
        /// <returns>Catalog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when rates is null.</exception>
        public static PricingCatalog FromRates(WeathertopRateCardList rates, DateTime retrievedUtc)
        {
            if (rates == null) throw new ArgumentNullException(nameof(rates));
            List<PricingModelEntry> entries = new List<PricingModelEntry>();
            foreach (WeathertopRateCard card in rates.Rates ?? new List<WeathertopRateCard>())
            {
                if (card == null || card.Version == null) continue;
                entries.Add(new PricingModelEntry
                {
                    Provider = card.Provider,
                    Model = card.Model,
                    Deprecated = card.Deprecated,
                    Current = PricingRateVersion.FromWeathertop(card.Version)
                });
            }

            return new PricingCatalog(entries, retrievedUtc, rates.AsOf);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Find the catalog model a recorded model id matches under one provider.
        /// </summary>
        /// <param name="provider">Weathertop provider id.</param>
        /// <param name="model">Recorded model id.</param>
        /// <param name="match">The match, or null.</param>
        /// <returns>The entry, or null.</returns>
        public PricingModelEntry? Find(string provider, string? model, out PricingModelMatch? match)
        {
            match = null;
            if (String.IsNullOrWhiteSpace(provider) || String.IsNullOrWhiteSpace(model)) return null;
            if (!_ByProvider.TryGetValue(provider, out List<PricingModelEntry>? list)) return null;
            string key = provider.ToLowerInvariant() + "\n" + model.Trim();
            PricingModelMatch found = _Matches.GetOrAdd(key, _ => PricingModelMatcher.Match(model, list) ?? _NoMatch);
            if (ReferenceEquals(found, _NoMatch)) return null;
            match = found;
            return list.FirstOrDefault(entry => String.Equals(entry.Model, found.Model, StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
