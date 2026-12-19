namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// The tool servers a Harbor starts a run with (AG-6.28): those the Admiral named, with the secrets this host read or was
    /// sent filled in. A server whose secret could not be read is left out, because it would start without its credential.
    /// </summary>
    public static class HarborToolServers
    {
        /// <summary>
        /// The servers to start the run with.
        /// </summary>
        /// <param name="request">The launch.</param>
        /// <param name="secrets">The secrets read and received for it, or null when it has none.</param>
        /// <param name="note">Receives a line for the job's log, without any value.</param>
        /// <returns>The servers, filled in.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request or note is null.</exception>
        public static List<ToolServerLaunchEntry> Ready(HarborLaunchRequest request, SecretRunMaterial? secrets, Action<string> note)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(note);
            ToolServerLaunchSet set = new ToolServerLaunchSet();
            foreach (ToolServerLaunchEntry entry in request.ToolServers ?? new List<ToolServerLaunchEntry>())
            {
                int wanted = request.Secrets?.Count(s => s.ToolServerId == entry.ToolServerId) ?? 0;
                int held = secrets?.ToolServers.Count(s => s.ToolServerId == entry.ToolServerId) ?? 0;
                if (held < wanted)
                {
                    note("tool server " + entry.Name + " left out: a secret it needs could not be read here");
                    continue;
                }

                set.Entries.Add(entry);
            }

            if (secrets != null) ToolServerLaunchPlanner.Fill(set, secrets.ToolServers);
            if (set.Entries.Count > 0) note("tool servers: " + String.Join(", ", set.Entries.Select(e => e.Name)));
            return set.Entries;
        }
    }
}
