namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Server.Mcp.Tools;

    /// <summary>
    /// Lets a caller give a vessel's name where a tool takes vesselId. It runs before the authority check, so the check and the
    /// tool both see the id, and a wrong name is answered as that and not as a refusal or an empty list.
    /// </summary>
    internal sealed class VesselNameArgument
    {
        private const string _Property = "vesselId";
        private static readonly HashSet<string> _Tools = new HashSet<string>(StringComparer.Ordinal) { "dispatch", "create_mission", "list_objectives" };

        /// <summary>The arguments to go on with; the ones given when there was nothing to resolve.</summary>
        internal JsonElement? Args { get; private set; }

        /// <summary>Why the name cannot be used, or null.</summary>
        internal McpToolError? Error { get; private set; } = null;

        private VesselNameArgument(JsonElement? args)
        {
            Args = args;
        }

        internal static async Task<VesselNameArgument> ResolveAsync(DatabaseDriver database, AuthContext caller, string tool, JsonElement? args, CancellationToken token = default)
        {
            VesselNameArgument result = new VesselNameArgument(args);
            if (!args.HasValue || !_Tools.Contains(tool)) return result;
            JsonObject? given = JsonNode.Parse(args.Value.GetRawText()) as JsonObject;
            KeyValuePair<string, JsonNode?> found = given == null ? default : given.FirstOrDefault(p => String.Equals(p.Key, _Property, StringComparison.OrdinalIgnoreCase));
            if (!(found.Value is JsonValue value) || !value.TryGetValue(out string? name) || String.IsNullOrWhiteSpace(name)) return result;
            name = name.Trim();
            if (name.StartsWith(Constants.VesselIdPrefix, StringComparison.Ordinal)) return result;

            List<Vessel> all = caller.IsAdmin && String.IsNullOrEmpty(caller.TenantId)
                ? await database.Vessels.EnumerateAsync(token).ConfigureAwait(false)
                : await database.Vessels.EnumerateAsync(caller.TenantId!, token).ConfigureAwait(false);
            List<Vessel> visible = new List<Vessel>();
            foreach (Vessel vessel in all.Where(v => String.Equals(v.Name, name, StringComparison.OrdinalIgnoreCase)))
                if (await McpCallerScope.ReadVesselAsync(database, caller, vessel.Id).ConfigureAwait(false) != null) visible.Add(vessel);
            List<Vessel> exact = visible.Where(v => String.Equals(v.Name, name, StringComparison.Ordinal)).ToList();
            if (exact.Count > 0) visible = exact;

            if (visible.Count == 0)
                result.Error = McpToolError.NotFound("No vessel you can see has the id or name \"" + name + "\". Find its id with enumerate (entityType vessels).");
            else if (visible.Count > 1)
                result.Error = McpToolError.InvalidArgument(visible.Count + " vessels are named \"" + name + "\". Give the id of one: " + String.Join(", ", visible.Take(10).Select(v => v.Id)) + ".");
            else
            {
                given![found.Key] = visible[0].Id;
                result.Args = JsonSerializer.SerializeToElement(given);
            }

            return result;
        }
    }
}
