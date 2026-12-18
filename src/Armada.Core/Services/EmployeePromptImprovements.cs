namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Reflection;
    using System.Text.Json;

    internal static class EmployeePromptImprovements
    {
        internal const string Marker = "## Evidence and execution contract";

        internal static IReadOnlyDictionary<string, string> Additions { get; } = Load();

        internal static IReadOnlyDictionary<string, string> Briefs { get; } = Load("employee-briefs.json");

        internal static IReadOnlyDictionary<string, string> PreviousBriefs { get; } = Load("employee-briefs-v1.json");

        internal static IReadOnlyDictionary<string, string> RecentBriefs { get; } = Load("employee-briefs-v2.json");

        internal static IReadOnlyDictionary<string, string> EvidenceBriefs { get; } = Load("employee-briefs-v3.json");

        internal static IReadOnlyDictionary<string, string> ScopedBriefs { get; } = Load("employee-briefs-v4.json");

        internal static IReadOnlyDictionary<string, string> DecisionBriefs { get; } = Load("employee-briefs-v5.json");

        internal static IReadOnlyDictionary<string, string> ConcurrencyBriefs { get; } = Load("employee-briefs-v6.json");

        // The briefs before RS-6.1 moved every output contract into StageOutputContract.
        internal static IReadOnlyDictionary<string, string> ContractBriefs { get; } = Load("employee-briefs-v7.json");

        // The briefs before AG-2.28 said what the mark around outside text means.
        internal static IReadOnlyDictionary<string, string> OwnershipBriefs { get; } = Load("employee-briefs-v8.json");

        // The original hardcoded employee defaults, kept only so an untouched install from that release is recognized.
        internal static IReadOnlyDictionary<string, string> OriginalDefaults { get; } = Load("employee-defaults-v0.json");

        // Earlier built-in contents of other templates, keyed by template name and version.
        internal static IReadOnlyDictionary<string, string> PreviousTemplates { get; } = Load("progress-signals-previous.json");

        internal static string Apply(string name, string content)
        {
            if (!Additions.TryGetValue(name, out string? addition)) return content;
            if (content.Contains(Marker, StringComparison.Ordinal)) return content;
            return content + addition;
        }

        internal static Dictionary<string, string> Load(string resource = "employee-improvements.json")
        {
            Assembly assembly = typeof(EmployeePromptImprovements).Assembly;
            using Stream stream = assembly.GetManifestResourceStream("Armada.Core.Prompts." + resource)
                ?? throw new InvalidOperationException("Embedded employee improvements are missing.");
            return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
                ?? throw new InvalidOperationException("Embedded employee improvements are invalid.");
        }
    }
}
