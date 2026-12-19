namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.ApiSurface;

    /// <summary>
    /// Finds the keys in a settings file that hold something and that this release ignores. The typed settings drop an unknown key, so it reads the
    /// text. Stateless and thread safe.
    /// </summary>
    public static class RetiredSettingsScan
    {
        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions { AllowTrailingCommas = true, ReadCommentHandling = JsonCommentHandling.Skip };

        /// <summary>
        /// Scan a file.
        /// </summary>
        /// <param name="path">Path of the settings file.</param>
        /// <returns>One entry for each retired key in it; empty when the file is missing or unreadable.</returns>
        public static List<RetiredSurfaceEntry> ScanFile(string path)
        {
            try
            {
                return File.Exists(path) ? Scan(File.ReadAllText(path)) : new List<RetiredSurfaceEntry>();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return new List<RetiredSurfaceEntry>();
            }
        }

        /// <summary>
        /// Scan the text of a settings file.
        /// </summary>
        /// <param name="json">Settings JSON.</param>
        /// <returns>One entry for each retired key in it; empty for text that is not a JSON object.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        public static List<RetiredSurfaceEntry> Scan(string json)
        {
            ArgumentNullException.ThrowIfNull(json);
            List<RetiredSurfaceEntry> found = new List<RetiredSurfaceEntry>();
            try
            {
                Dictionary<string, JsonElement>? root = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json, _Options);
                if (root != null) Walk(root, "", found);
            }
            catch (JsonException)
            {
                return found;
            }

            return found.Distinct().ToList();
        }

        // 1.x wrote every key to the file. One that is off, empty or zero changes nothing when it goes.
        private static bool IsSet(JsonElement value)
        {
            switch (value.GetRawText())
            {
                case "null":
                case "false":
                case "0":
                case "\"\"":
                case "[]":
                case "{}":
                    return false;
                default:
                    return true;
            }
        }

        private static void Walk(Dictionary<string, JsonElement> values, string prefix, List<RetiredSurfaceEntry> found)
        {
            foreach (KeyValuePair<string, JsonElement> value in values)
            {
                string key = prefix + value.Key;
                RetiredSurfaceEntry? entry = RetiredSurface.FindSetting(key);
                if (entry != null && IsSet(value.Value)) found.Add(entry);
                if (value.Value.ValueKind == JsonValueKind.Object) Walk(JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(value.Value)!, key + ".", found);
                if (value.Value.ValueKind != JsonValueKind.Array) continue;
                foreach (JsonElement item in JsonSerializer.Deserialize<List<JsonElement>>(value.Value)!.Where(i => i.ValueKind == JsonValueKind.Object))
                    Walk(JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(item)!, key + "[].", found);
            }
        }
    }
}
