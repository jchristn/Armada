namespace Armada.Core.Services.Pricing
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Resolves the Weathertop provider a token-usage record is priced against. The record's own Provider wins (with
    /// common aliases: claude is anthropic, chatgpt and codex are openai, gemini is google), and a recorded provider
    /// Weathertop does not list leaves the record unpriced. Without a recorded provider, the provider is
    /// inferred from the model family (<see cref="ModelFamily.FromModel"/>: claude, opus, sonnet and haiku are anthropic;
    /// gpt, o-series, codex and chatgpt are openai; gemini is google; grok is xai), then from the vendor runtime
    /// (ClaudeCode is anthropic, Codex is openai, Gemini is google). An Ollama-style "name:tag" model id is never
    /// inferred. Anything else stays unpriced.
    /// </summary>
    public static class PricingProviderResolver
    {
        #region Private-Members

        private static readonly Dictionary<string, string> _ProviderAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "claude", "anthropic" },
            { "chatgpt", "openai" },
            { "codex", "openai" },
            { "gemini", "google" },
            { "grok", "xai" }
        };

        private static readonly Dictionary<string, string> _FamilyProviders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "claude", "anthropic" },
            { "gpt", "openai" },
            { "gemini", "google" },
            { "grok", "xai" }
        };

        private static readonly Dictionary<string, string> _RuntimeProviders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "claudecode", "anthropic" },
            { "codex", "openai" },
            { "gemini", "google" }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Resolve the provider of a record.
        /// </summary>
        /// <param name="provider">Recorded provider, or null.</param>
        /// <param name="runtime">Recorded runtime, or null.</param>
        /// <param name="model">Recorded model id, or null.</param>
        /// <param name="knownProviders">Weathertop provider ids in the catalog.</param>
        /// <returns>A known Weathertop provider id, or null.</returns>
        public static string? Resolve(string? provider, string? runtime, string? model, ICollection<string> knownProviders)
        {
            if (knownProviders == null || knownProviders.Count == 0) return null;

            if (!String.IsNullOrWhiteSpace(provider))
            {
                string candidate = provider.Trim().ToLowerInvariant();
                if (_ProviderAliases.TryGetValue(candidate, out string? aliased)) candidate = aliased;
                // A recorded provider Weathertop does not price (a local model server, for example) is never re-inferred
                // from the model name: that would price local work at a cloud provider's rates.
                return knownProviders.Contains(candidate) ? candidate : null;
            }

            // An Ollama-style "name:tag" id is a local or self-hosted model, whatever its family.
            if (!String.IsNullOrWhiteSpace(model) && model.Contains(':')) return null;
            string? family = ModelFamily.FromModel(model);
            if (family != null && _FamilyProviders.TryGetValue(family, out string? fromFamily) && knownProviders.Contains(fromFamily))
                return fromFamily;

            if (!String.IsNullOrWhiteSpace(runtime))
            {
                string key = runtime.Trim().Replace("-", String.Empty).Replace("_", String.Empty);
                if (_RuntimeProviders.TryGetValue(key, out string? fromRuntime) && knownProviders.Contains(fromRuntime))
                    return fromRuntime;
            }

            return null;
        }

        #endregion
    }
}
