namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads the strings 1.x stored for the inputs of a workflow profile: <c>env:NAME</c>, <c>file:PATH</c>, <c>dir:PATH</c>, a
    /// bare variable name, and <c>json:{...}</c>. Only the upgrade reads them. Stateless and thread safe.
    /// </summary>
    internal static class LegacyWorkflowInput
    {
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        internal static string Convert(string legacy)
        {
            List<string>? values = JsonSerializer.Deserialize<List<string>>(legacy, _Json);
            return JsonSerializer.Serialize((values ?? new List<string>()).Where(value => !String.IsNullOrWhiteSpace(value)).Select(Parse).ToList());
        }

        private static WorkflowInputReference Parse(string value)
        {
            string trimmed = value.Trim();
            if (trimmed.StartsWith("json:", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    WorkflowInputReference? structured = JsonSerializer.Deserialize<WorkflowInputReference>(trimmed.Substring(5), _Json);
                    if (structured != null && !String.IsNullOrWhiteSpace(structured.Key)) return structured;
                }
                catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
                {
                    // 1.x read such a text as the name of a variable.
                }
            }

            int separator = trimmed.IndexOf(':');
            string key = separator < 0 ? "" : trimmed.Substring(separator + 1).Trim();
            if (separator > 0 && key.Length > 0)
            {
                switch (trimmed.Substring(0, separator).Trim().ToLowerInvariant())
                {
                    case "env":
                    case "environment":
                    case "environmentvariable": return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.EnvironmentVariable, Key = key };
                    case "file":
                    case "filepath": return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.FilePath, Key = key };
                    case "dir":
                    case "directory":
                    case "directorypath": return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.DirectoryPath, Key = key };
                }
            }

            return new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.EnvironmentVariable, Key = trimmed };
        }
    }
}
