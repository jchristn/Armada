namespace Armada.Server.Routes
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using WatsonWebserver.Core;

    /// <summary>
    /// Refuses a mission created on its own that says nothing to do, or that has a field only a voyage's missions have. Those
    /// fields say how the missions of one request fit together, and leaving them out without a word would start work the
    /// caller believes is bounded.
    /// </summary>
    internal static class SingleMissionBody
    {
        private static readonly string[] _Names = new string[] { "key", "parentKey", "startFromMissionId", "ownedPaths", "estimate", "verifier" };

        /// <summary>
        /// Throw when the body of a single mission names no work or has such a field with a value.
        /// </summary>
        /// <param name="body">Request body.</param>
        /// <exception cref="WebserverException">The body is refused.</exception>
        internal static void Check(string? body)
        {
            if (String.IsNullOrWhiteSpace(body)) return;
            JsonObject? members;
            try
            {
                members = JsonNode.Parse(body) as JsonObject;
            }
            catch (JsonException)
            {
                // The route reports a body that is not JSON.
                return;
            }

            if (members != null && !Says(members, "title") && !Says(members, "description"))
                throw new WebserverException(ApiResultEnum.BadRequest, "A mission needs a title or a description: say what it must do.");
            string? found = members?.Where(m => m.Value != null && !(m.Value is JsonArray items && items.Count == 0))
                .Select(m => m.Key).FirstOrDefault(k => _Names.Contains(k, StringComparer.OrdinalIgnoreCase));
            if (found == null) return;
            throw new WebserverException(ApiResultEnum.BadRequest, found + " is read only for the missions of a voyage. Create a voyage with POST /api/v1/voyages and put this mission in its missions, or leave " + found + " out.");
        }

        private static bool Says(JsonObject members, string name)
        {
            return members.Any(m => String.Equals(m.Key, name, StringComparison.OrdinalIgnoreCase) && !String.IsNullOrWhiteSpace(m.Value?.ToString()));
        }
    }
}
