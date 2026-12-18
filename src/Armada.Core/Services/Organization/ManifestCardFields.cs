namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The <c>card</c> field of a manifest entry: Agent Card overrides as field names and texts. The two mode lists are
    /// written comma-separated. What is written over a card's skills is kept as it is, since a field and a text cannot hold it.
    /// </summary>
    internal static class ManifestCardFields
    {
        internal const string Description = "description";
        internal const string DocumentationUrl = "documentationUrl";
        internal const string IconUrl = "iconUrl";
        internal const string ProviderOrganization = "providerOrganization";
        internal const string ProviderUrl = "providerUrl";
        internal const string DefaultInputModes = "defaultInputModes";
        internal const string DefaultOutputModes = "defaultOutputModes";

        internal static readonly IReadOnlyList<string> Names = new List<string>
        {
            Description, DocumentationUrl, IconUrl, ProviderOrganization, ProviderUrl, DefaultInputModes, DefaultOutputModes
        }.AsReadOnly();

        internal static bool IsKnown(string key)
        {
            return Names.Contains(key, StringComparer.Ordinal);
        }

        // The overrides a manifest entry asks for. The skill overrides stay as they are.
        internal static AgentCardOverrides ToOverrides(Dictionary<string, string> fields, AgentCardOverrides current)
        {
            return new AgentCardOverrides
            {
                Description = Text(fields, Description),
                DocumentationUrl = Text(fields, DocumentationUrl),
                IconUrl = Text(fields, IconUrl),
                ProviderOrganization = Text(fields, ProviderOrganization),
                ProviderUrl = Text(fields, ProviderUrl),
                DefaultInputModes = Modes(fields, DefaultInputModes),
                DefaultOutputModes = Modes(fields, DefaultOutputModes),
                Skills = current.Skills.ToList()
            };
        }

        internal static Dictionary<string, string> ToFields(AgentCardOverrides overrides)
        {
            Dictionary<string, string> fields = new Dictionary<string, string>(StringComparer.Ordinal);
            Put(fields, Description, overrides.Description);
            Put(fields, DocumentationUrl, overrides.DocumentationUrl);
            Put(fields, IconUrl, overrides.IconUrl);
            Put(fields, ProviderOrganization, overrides.ProviderOrganization);
            Put(fields, ProviderUrl, overrides.ProviderUrl);
            if (overrides.DefaultInputModes != null && overrides.DefaultInputModes.Count > 0) fields[DefaultInputModes] = String.Join(", ", overrides.DefaultInputModes);
            if (overrides.DefaultOutputModes != null && overrides.DefaultOutputModes.Count > 0) fields[DefaultOutputModes] = String.Join(", ", overrides.DefaultOutputModes);
            return fields;
        }

        private static string? Text(Dictionary<string, string> fields, string key)
        {
            return fields.TryGetValue(key, out string? value) && !String.IsNullOrWhiteSpace(value) ? value.Trim() : null;
        }

        private static List<string>? Modes(Dictionary<string, string> fields, string key)
        {
            string? text = Text(fields, key);
            if (text == null) return null;
            List<string> modes = text.Split(',').Select(m => m.Trim()).Where(m => m.Length > 0).ToList();
            return modes.Count == 0 ? null : modes;
        }

        private static void Put(Dictionary<string, string> fields, string key, string? value)
        {
            if (!String.IsNullOrWhiteSpace(value)) fields[key] = value;
        }
    }
}
