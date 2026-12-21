namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Server.Responses;

    /// <summary>
    /// The doctor rows about the agent CLIs: where each is installed, on the Admiral's host and on every Harbor, and whether
    /// a captain that needs one has a host to start on. A CLI that no captain needs is never a warning.
    /// </summary>
    internal sealed class RuntimeHostCheck
    {
        private const int _MaxNamed = 10;

        private static readonly IReadOnlyList<KeyValuePair<AgentRuntimeEnum, string>> _Runtimes = new List<KeyValuePair<AgentRuntimeEnum, string>>
        {
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.ClaudeCode, "Claude Code"),
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.Codex, "Codex"),
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.Gemini, "Gemini CLI"),
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.Cursor, "Cursor"),
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.Mux, "Mux"),
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.OpenCode, "OpenCode"),
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.Pi, "Pi"),
            new KeyValuePair<AgentRuntimeEnum, string>(AgentRuntimeEnum.Antigravity, "Antigravity")
        };

        private readonly IReadOnlyList<HarborCapability> _Admiral;
        private readonly IReadOnlyList<Harbor> _Harbors;
        private readonly Func<string, bool> _IsConnected;
        private readonly bool _HarborRequired;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">What the Admiral's own host has, as <see cref="HarborRuntimeDetector"/> reports it.</param>
        /// <param name="harbors">Harbors that may run the captains, with what each reported when it connected.</param>
        /// <param name="isConnected">Whether a Harbor has a live link now.</param>
        /// <param name="harborRequired">Whether captains never start on the Admiral's host.</param>
        /// <exception cref="ArgumentNullException">A list or the function is null.</exception>
        public RuntimeHostCheck(IReadOnlyList<HarborCapability> admiral, IReadOnlyList<Harbor> harbors, Func<string, bool> isConnected, bool harborRequired)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Harbors = (harbors ?? throw new ArgumentNullException(nameof(harbors))).Where(h => h.Enabled).OrderBy(h => h.Name, StringComparer.Ordinal).ToList();
            _IsConnected = isConnected ?? throw new ArgumentNullException(nameof(isConnected));
            _HarborRequired = harborRequired;
        }

        /// <summary>
        /// One row for each agent CLI.
        /// </summary>
        /// <param name="captains">Captains the caller may know of.</param>
        /// <param name="mayName">Whether the caller may see the name of a Harbor and the paths on it.</param>
        /// <returns>The rows.</returns>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public List<DoctorCheckResult> Inspect(IReadOnlyList<Captain> captains, Func<Harbor, bool> mayName)
        {
            ArgumentNullException.ThrowIfNull(captains);
            ArgumentNullException.ThrowIfNull(mayName);
            return _Runtimes.Select(r => Row(r.Key, r.Value, captains.Where(c => c.Active && c.Runtime == r.Key).ToList(), mayName)).ToList();
        }

        private DoctorCheckResult Row(AgentRuntimeEnum runtime, string name, List<Captain> captains, Func<Harbor, bool> mayName)
        {
            List<string> places = new List<string>();
            foreach (Harbor harbor in _Harbors)
            {
                HarborCapability? has = Find(harbor.Capabilities, runtime);
                if (has == null) continue;
                bool named = mayName(harbor);
                places.Add((named ? "on Harbor " + harbor.Name + (String.IsNullOrEmpty(has.Detail) ? "" : " at " + has.Detail) : "on a Harbor") + (_IsConnected(harbor.Id) ? "" : " (not connected now)"));
            }

            HarborCapability? own = Find(_Admiral, runtime);
            if (own != null) places.Add("on the Admiral's host" + (String.IsNullOrEmpty(own.Detail) ? "" : " at " + own.Detail));

            string found = places.Count > 0
                ? name + " found " + String.Join(", ", places.Distinct(StringComparer.Ordinal))
                : name + " not found on the Admiral's host" + (_Harbors.Count > 0 ? " or on a Harbor" : "");
            List<Captain> stranded = captains.Where(c => !CanStart(c, runtime, own != null)).OrderBy(c => c.Name, StringComparer.Ordinal).ToList();
            if (stranded.Count > 0)
            {
                string who = String.Join(", ", stranded.Take(_MaxNamed).Select(c => c.Name)) + (stranded.Count > _MaxNamed ? " and " + (stranded.Count - _MaxNamed) + " more" : "");
                return new DoctorCheckResult
                {
                    Name = name,
                    Status = DoctorCheckStatusEnum.Warn,
                    Message = found + ". No host can start " + (stranded.Count == 1 ? "this captain" : "these " + stranded.Count + " captains") + " now: " + who + ". Connect or update the Harbor it runs on, or install the CLI there."
                };
            }

            return new DoctorCheckResult { Name = name, Status = DoctorCheckStatusEnum.Pass, Message = found + (captains.Count == 0 ? ". No captain uses it." : "") };
        }

        // The rule of the launch router: a captain with a login starts on that host, any other on a Harbor that has the CLI, else on the Admiral.
        private bool CanStart(Captain captain, AgentRuntimeEnum runtime, bool onAdmiral)
        {
            if (captain.LaunchHarborId != null)
                return _Harbors.Any(h => h.Id == captain.LaunchHarborId && _IsConnected(h.Id) && Find(h.Capabilities, runtime) != null);
            return (onAdmiral && !_HarborRequired) || _Harbors.Any(h => !h.PublishingHost && _IsConnected(h.Id) && Find(h.Capabilities, runtime) != null);
        }

        private static HarborCapability? Find(IEnumerable<HarborCapability> capabilities, AgentRuntimeEnum runtime)
        {
            return capabilities.FirstOrDefault(c => c.Available && String.Equals(c.Name, runtime.ToString(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
