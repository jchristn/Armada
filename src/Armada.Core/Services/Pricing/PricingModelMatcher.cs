namespace Armada.Core.Services.Pricing
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Matches the model ids Armada records (harness ids such as "claude-sonnet-4-5-20250929", "opus",
    /// "claude-opus-5-5[1m]", "gpt-5-codex") to one provider's Weathertop model ids. Rules, in order; the first that
    /// matches wins and nothing else is tried:
    /// <list type="number">
    /// <item>Exact: equal ignoring case.</item>
    /// <item>Normalized: lower case, trimmed, a provider prefix ("anthropic/") removed, a trailing bracketed suffix
    /// ("[1m]") removed, a trailing "@..." suffix removed, a trailing date suffix ("-20250929" or "-2025-09-29") removed;
    /// then compared with the catalog ids, and once more with dots between digits written as dashes ("claude-sonnet-4.5"
    /// is "claude-sonnet-4-5").</item>
    /// <item>Alias: a bare single word that is a Claude family (opus, sonnet, haiku, or any word w with catalog ids
    /// claude-w-N) resolves to the newest non-deprecated claude-w-N model, versions compared number by number. This is
    /// what the alias names today, so an old record that ran an older model of the family is priced at today's model.</item>
    /// <item>Prefix: the longest catalog id the normalized id extends with "-", when no extra segment names a price
    /// tier (mini, nano, lite, pro, max, flash, fast, turbo, plus, ultra, large, medium, small, light); so
    /// "gpt-5-codex" is priced as gpt-5 but "gpt-5-codex-mini" is not priced.</item>
    /// </list>
    /// Anything else stays unpriced: a price is never guessed.
    /// </summary>
    public static class PricingModelMatcher
    {
        #region Private-Members

        private static readonly Regex _Bracketed = new Regex(@"\[[^\]]*\]$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _DateSuffix = new Regex(@"-(\d{8}|\d{4}-\d{2}-\d{2})$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _DottedVersion = new Regex(@"(?<=\d)\.(?=\d)", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _Word = new Regex(@"^[a-z]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly HashSet<string> _TierWords = new HashSet<string>(StringComparer.Ordinal)
        {
            "mini", "nano", "lite", "pro", "max", "flash", "fast", "turbo", "plus", "ultra", "large", "medium", "small", "light"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Normalize a recorded model id: lower case, trimmed, provider prefix, bracketed suffix, "@" suffix and date suffix
        /// removed.
        /// </summary>
        /// <param name="model">Recorded model id.</param>
        /// <returns>Normalized id; empty for null or blank.</returns>
        public static string Normalize(string? model)
        {
            if (String.IsNullOrWhiteSpace(model)) return String.Empty;
            string value = model.Trim().ToLowerInvariant();
            int slash = value.LastIndexOf('/');
            if (slash >= 0 && slash < value.Length - 1) value = value.Substring(slash + 1);
            value = _Bracketed.Replace(value, String.Empty).Trim();
            int at = value.IndexOf('@');
            if (at > 0) value = value.Substring(0, at);
            value = _DateSuffix.Replace(value, String.Empty);
            return value.Trim();
        }

        /// <summary>
        /// Match a recorded model id against one provider's catalog models.
        /// </summary>
        /// <param name="model">Recorded model id.</param>
        /// <param name="catalog">The provider's catalog models.</param>
        /// <returns>The match, or null when no rule matches.</returns>
        public static PricingModelMatch? Match(string? model, IReadOnlyCollection<PricingModelEntry> catalog)
        {
            if (String.IsNullOrWhiteSpace(model) || catalog == null || catalog.Count == 0) return null;

            string trimmed = model.Trim();
            foreach (PricingModelEntry entry in catalog)
                if (String.Equals(entry.Model, trimmed, StringComparison.OrdinalIgnoreCase))
                    return new PricingModelMatch { Model = entry.Model, Rule = PricingModelMatchRuleEnum.Exact };

            string normalized = Normalize(model);
            if (normalized.Length == 0) return null;
            PricingModelEntry? found = FindNormalized(normalized, catalog);
            if (found == null)
            {
                string dashed = _DottedVersion.Replace(normalized, "-");
                if (!String.Equals(dashed, normalized, StringComparison.Ordinal)) found = FindNormalized(dashed, catalog);
                if (found != null) normalized = dashed;
            }

            if (found != null) return new PricingModelMatch { Model = found.Model, Rule = PricingModelMatchRuleEnum.Normalized };

            if (_Word.IsMatch(normalized))
            {
                PricingModelEntry? alias = NewestFamilyModel(normalized, catalog);
                if (alias != null) return new PricingModelMatch { Model = alias.Model, Rule = PricingModelMatchRuleEnum.Alias };
                return null;
            }

            PricingModelEntry? prefix = LongestPrefix(normalized, catalog) ?? LongestPrefix(_DottedVersion.Replace(normalized, "-"), catalog);
            if (prefix != null) return new PricingModelMatch { Model = prefix.Model, Rule = PricingModelMatchRuleEnum.Prefix };
            return null;
        }

        #endregion

        #region Private-Methods

        private static PricingModelEntry? FindNormalized(string normalized, IReadOnlyCollection<PricingModelEntry> catalog)
        {
            foreach (PricingModelEntry entry in catalog)
                if (String.Equals(entry.Model, normalized, StringComparison.OrdinalIgnoreCase)) return entry;
            foreach (PricingModelEntry entry in catalog)
                if (String.Equals(Normalize(entry.Model), normalized, StringComparison.Ordinal)) return entry;
            return null;
        }

        private static PricingModelEntry? NewestFamilyModel(string family, IReadOnlyCollection<PricingModelEntry> catalog)
        {
            string prefix = "claude-" + family + "-";
            PricingModelEntry? best = null;
            List<int>? bestVersion = null;
            foreach (PricingModelEntry entry in catalog)
            {
                if (entry.Deprecated) continue;
                string id = entry.Model.ToLowerInvariant();
                if (!id.StartsWith(prefix, StringComparison.Ordinal)) continue;
                List<int>? version = ParseVersion(id.Substring(prefix.Length));
                if (version == null) continue;
                if (best == null || CompareVersions(version, bestVersion!) > 0)
                {
                    best = entry;
                    bestVersion = version;
                }
            }

            return best;
        }

        private static List<int>? ParseVersion(string text)
        {
            List<int> parts = new List<int>();
            foreach (string part in text.Split('-', '.'))
            {
                if (!Int32.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out int number)) return null;
                parts.Add(number);
            }

            return parts.Count == 0 ? null : parts;
        }

        private static int CompareVersions(List<int> left, List<int> right)
        {
            int count = Math.Max(left.Count, right.Count);
            for (int i = 0; i < count; i++)
            {
                int l = i < left.Count ? left[i] : 0;
                int r = i < right.Count ? right[i] : 0;
                if (l != r) return l.CompareTo(r);
            }

            return 0;
        }

        private static PricingModelEntry? LongestPrefix(string normalized, IReadOnlyCollection<PricingModelEntry> catalog)
        {
            PricingModelEntry? best = null;
            foreach (PricingModelEntry entry in catalog)
            {
                string id = entry.Model.ToLowerInvariant();
                if (!normalized.StartsWith(id + "-", StringComparison.Ordinal)) continue;
                string rest = normalized.Substring(id.Length + 1);
                if (rest.Split('-').Any(segment => _TierWords.Contains(segment))) continue;
                if (best == null || id.Length > best.Model.Length) best = entry;
            }

            return best;
        }

        #endregion
    }
}
