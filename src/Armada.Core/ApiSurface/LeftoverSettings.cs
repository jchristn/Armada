namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// Finds the settings an earlier release read and this one does not, in a settings file.
    /// </summary>
    public static class LeftoverSettings
    {
        /// <summary>
        /// The removed settings a file still holds, parents before what they contain. A file that cannot be read holds none
        /// that are known.
        /// </summary>
        /// <param name="settingsPath">Path of settings.json.</param>
        /// <returns>The entries of the removal list, which name no value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the path is empty.</exception>
        public static List<RetiredSurfaceEntry> Find(string settingsPath)
        {
            if (String.IsNullOrWhiteSpace(settingsPath)) throw new ArgumentNullException(nameof(settingsPath));
            JsonObject? file;
            try
            {
                if (!File.Exists(settingsPath)) return new List<RetiredSurfaceEntry>();
                file = JsonNode.Parse(File.ReadAllText(settingsPath), new JsonNodeOptions { PropertyNameCaseInsensitive = true }, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                return new List<RetiredSurfaceEntry>();
            }

            if (file == null) return new List<RetiredSurfaceEntry>();
            List<RetiredSurfaceEntry> found = new List<RetiredSurfaceEntry>();
            foreach (RetiredSurfaceEntry entry in RetiredSurface.Entries.Where(e => e.Kind == RetiredSurfaceKindEnum.Setting && e.InEffect).OrderBy(e => e.Name.Length))
            {
                if (found.Any(f => entry.Name.StartsWith(f.Name + ".", StringComparison.Ordinal))) continue;
                if (Holds(file, entry.Name.Split('.'))) found.Add(entry);
            }

            return found.OrderBy(e => e.Name, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Whether an entry is a secret that moved into the vault (AG-8.3). Unlike the other removed settings, a value that is
        /// still in the file is read: the next start moves it.
        /// </summary>
        /// <param name="entry">Entry of the removal list.</param>
        /// <returns>True for such a secret.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the entry is null.</exception>
        public static bool IsSecret(RetiredSurfaceEntry entry)
        {
            ArgumentNullException.ThrowIfNull(entry);
            return entry.Kind == RetiredSurfaceKindEnum.Setting && SettingsSecretSlot.All.Any(slot => String.Equals(slot.Path, entry.Name, StringComparison.OrdinalIgnoreCase));
        }

        private static bool Holds(JsonObject file, string[] path)
        {
            JsonNode? node = file;
            foreach (string part in path)
            {
                if (!(node is JsonObject parent) || !parent.TryGetPropertyValue(part, out node)) return false;
            }

            return node != null && !String.IsNullOrEmpty(node.ToString());
        }
    }
}
