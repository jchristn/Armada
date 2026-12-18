namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;

    /// <summary>
    /// The key of one tool call: the tool and its input, hashed. A run that was parked on a prompt asks for the same call
    /// again when it resumes, and finds the decision by this key. Keys are sorted at the top level and the free-text
    /// <c>description</c> a model writes beside a command is left out, because neither changes what runs.
    /// </summary>
    public static class CliPermissionInputKey
    {
        private const string _Description = "description";

        /// <summary>
        /// The key of a call.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="inputJson">Tool input JSON, or null.</param>
        /// <returns>64 hexadecimal characters.</returns>
        /// <exception cref="ArgumentNullException">The tool name is missing.</exception>
        public static string Of(string toolName, string? inputJson)
        {
            if (String.IsNullOrEmpty(toolName)) throw new ArgumentNullException(nameof(toolName));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(toolName + "\n" + Canonical(inputJson)))).ToLowerInvariant();
        }

        private static string Canonical(string? inputJson)
        {
            if (String.IsNullOrWhiteSpace(inputJson)) return "{}";
            try
            {
                Dictionary<string, JsonElement>? values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(inputJson);
                if (values == null) return "{}";
                return JsonSerializer.Serialize(values.Where(v => v.Key != _Description).OrderBy(v => v.Key, StringComparer.Ordinal).ToDictionary(v => v.Key, v => v.Value));
            }
            catch (JsonException)
            {
                return inputJson.Trim();
            }
        }
    }
}
