namespace Test.Shared.Infrastructure.Scenarios
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Plays the parts of a scenario: finds out which employee a launched captain runs for, and does what its next part says.
    /// A conversation turn with no part left only takes note. A mission or a wake with no part is an error.
    /// </summary>
    public sealed class ScenarioPlayer
    {
        private static readonly Regex _Placeholder = new Regex(@"\{\{(vessel|fleet|employee|saved|prompt):([^}]+)\}\}", RegexOptions.Compiled);

        private readonly string _Organization;
        private readonly DatabaseDriver _Database;
        private readonly Dictionary<string, AgentRuntimeEnum> _Runtimes;
        private readonly object _Lock = new object();
        private readonly List<ScenarioPart> _Waiting = new List<ScenarioPart>();
        private int _Running = 0;

        /// <summary>
        /// Names of the employees that have run.
        /// </summary>
        public ConcurrentDictionary<string, int> Worked { get; } = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// Runtimes whose captains finished a part, by runtime.
        /// </summary>
        public ConcurrentDictionary<AgentRuntimeEnum, int> PlayedOn { get; } = new ConcurrentDictionary<AgentRuntimeEnum, int>();

        /// <summary>
        /// What went wrong in a run.
        /// </summary>
        public ConcurrentQueue<string> Errors { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// One line per run, for a failure message.
        /// </summary>
        public ConcurrentQueue<string> Story { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// Ids that calls answered with, by key.
        /// </summary>
        public ConcurrentDictionary<string, string> Saved { get; } = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Takes a run that the scenario itself does not play, such as a stage of a release. Null when it takes none.
        /// </summary>
        public Func<ScriptedCaptainRun, Mission, Task<bool>>? Special { get; set; } = null;

        /// <summary>
        /// Whether a captain runs now.
        /// </summary>
        public bool Busy => Volatile.Read(ref _Running) > 0;

        /// <summary>
        /// Create the player.
        /// </summary>
        /// <param name="organization">Organization, by its directory.</param>
        /// <param name="database">Database of the Admiral.</param>
        /// <param name="captains">Captains of the scenario.</param>
        public ScenarioPlayer(string organization, DatabaseDriver database, IEnumerable<ScenarioCaptain> captains)
        {
            _Organization = organization ?? throw new ArgumentNullException(nameof(organization));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Runtimes = (captains ?? throw new ArgumentNullException(nameof(captains))).ToDictionary(c => c.Name, c => c.Runtime, StringComparer.Ordinal);
        }

        /// <summary>
        /// Hand out the parts of a step.
        /// </summary>
        /// <param name="parts">The parts.</param>
        public void Expect(IEnumerable<ScenarioPart> parts)
        {
            lock (_Lock) _Waiting.AddRange(parts ?? throw new ArgumentNullException(nameof(parts)));
        }

        /// <summary>
        /// The parts nobody played yet.
        /// </summary>
        /// <returns>Who, and what its prompt should hold.</returns>
        public List<string> Waiting()
        {
            lock (_Lock) return _Waiting.Select(p => p.Who + (p.When == null ? "" : " (" + p.When + ")")).ToList();
        }

        /// <summary>
        /// The script of a run.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <returns>The script.</returns>
        public ScriptedCaptainScript Choose(ScriptedCaptainRun run)
        {
            ArgumentNullException.ThrowIfNull(run);
            return new ScriptedCaptainScript().Then(PlayAsync);
        }

        private async Task PlayAsync(ScriptedCaptainRun run)
        {
            Interlocked.Increment(ref _Running);
            string who = "?";
            try
            {
                AgentRuntimeEnum runtime = _Runtimes[run.CaptainName];
                Mission? mission = run.IsMission ? await MissionAsync(run).ConfigureAwait(false) : null;
                who = await WhoAsync(run, mission).ConfigureAwait(false);
                Worked.AddOrUpdate(who, 1, (string name, int count) => count + 1);
                PlayedOn.AddOrUpdate(runtime, 1, (AgentRuntimeEnum key, int count) => count + 1);
                if (mission != null && Special != null && await Special(run, mission).ConfigureAwait(false)) return;
                ScenarioPart? part = Take(who, run.Prompt);
                bool wake = !run.IsMission && run.Prompt.Contains("armada_submit_wake_outcome", StringComparison.Ordinal);
                if (part == null)
                {
                    if (run.IsMission || wake) throw new InvalidOperationException("the scenario has no part for this " + (wake ? "wake" : "mission") + (mission == null ? "" : " (" + mission.Title + ", " + mission.Status + ", before: "
                        + String.Join("; ", (await _Database.Events.EnumerateByMissionAsync(mission.Id).ConfigureAwait(false)).OrderBy(e => e.CreatedUtc).Select(e => e.EventType + " " + e.Message)) + "; " + MissionNotes.Get(mission, MissionNoteKindEnum.OutputRepair) + ")") + ": " + Tail(run.Prompt));
                    run.Say("Noted.");
                    return;
                }

                foreach (ScenarioAct act in part.Do) await ActAsync(run, runtime, act).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Errors.Enqueue(who + ": " + ex.Message);
                throw;
            }
            finally
            {
                Story.Enqueue(who + " on " + run.CaptainName + (run.IsMission ? " mission: " : " turn: ") + String.Join("; ", run.Calls.Where(c => c.Tool != "whoami").Select(c => c.Tool + " -> " + (c.Text.Length > 400 ? c.Text.Substring(0, 400) : c.Text))));
                Interlocked.Decrement(ref _Running);
            }
        }

        // A turn may ask who it is. A mission may not, and is found by its captain. The update of a repository that uses a release
        // goes to the organization's nearest builder, or to the built-in Worker when it has none.
        private async Task<string> WhoAsync(ScriptedCaptainRun run, Mission? mission)
        {
            if (mission != null) return mission.EmployeeId == null ? "Armada" : (await _Database.Employees.ReadAsync(mission.EmployeeId).ConfigureAwait(false))!.Name;
            ScriptedCaptainCall self = await run.CallAsync("whoami").ConfigureAwait(false);
            if (self.IsError) throw new InvalidOperationException("whoami: " + self.Text);
            return JsonHelper.Deserialize<EmployeeSelf>(self.Text).Employee.Name;
        }

        private async Task<Mission> MissionAsync(ScriptedCaptainRun run)
        {
            Captain captain = (await _Database.Captains.ReadByNameAsync(run.CaptainName).ConfigureAwait(false))!;
            return (await _Database.Missions.EnumerateByCaptainAsync(captain.Id).ConfigureAwait(false)).OrderByDescending(m => m.LastUpdateUtc).First(m => !MissionEnds.IsAtRest(m.Status));
        }

        private ScenarioPart? Take(string who, string prompt)
        {
            lock (_Lock)
            {
                ScenarioPart? part = _Waiting.FirstOrDefault(p => p.Who == who && (p.When == null || prompt.Contains(p.When, StringComparison.Ordinal)));
                if (part != null) _Waiting.Remove(part);
                return part;
            }
        }

        private async Task ActAsync(ScriptedCaptainRun run, AgentRuntimeEnum runtime, ScenarioAct act)
        {
            if (act.Commit != null)
            {
                run.WriteFile(act.Commit, act.Content);
                run.Commit("Change " + act.Commit);
            }

            if (act.CommitFolder != null)
            {
                foreach (KeyValuePair<string, string> file in OrganizationLibrary.Files(_Organization, act.CommitFolder)) run.WriteFile(file.Key, file.Value);
                run.Commit(act.Message);
            }

            if (act.Say != null) run.Say(await FillAsync(act.Say, run.Prompt).ConfigureAwait(false));
            if (act.Call == null) return;
            if (runtime == AgentRuntimeEnum.Antigravity) throw new InvalidOperationException("an Antigravity captain holds no token and calls no tool");
            JsonNode? arguments = act.With == null ? null : JsonNode.Parse(await FillAsync(act.With.ToJsonString(), run.Prompt).ConfigureAwait(false));
            ScriptedCaptainCall call = await run.CallAsync(act.Call, arguments).ConfigureAwait(false);
            bool refused = call.IsError || call.Text.Contains("\"accepted\":false", StringComparison.Ordinal) || call.Text.Contains("Proposed as", StringComparison.Ordinal) || call.Text.Contains("\"outcome\":\"Proposed\"", StringComparison.OrdinalIgnoreCase)
                || call.Text.Contains("\"outcome\":\"Requested\"", StringComparison.OrdinalIgnoreCase);
            if (refused != act.Refused) throw new InvalidOperationException(act.Call + (refused ? " was refused: " : " was taken, and the scenario says it is refused: ") + call.Text);
            if (act.Gets != null && !call.Text.Contains(act.Gets, StringComparison.Ordinal)) throw new InvalidOperationException(act.Call + " answered without '" + act.Gets + "': " + call.Text);
            foreach (KeyValuePair<string, string> keep in act.Save)
            {
                Match found = Regex.Match(call.Text, keep.Value + "[A-Za-z0-9_]+");
                if (!found.Success) throw new InvalidOperationException(act.Call + " answered without a " + keep.Value + " id: " + call.Text);
                Saved[keep.Key] = found.Value;
            }
        }

        private async Task<string> FillAsync(string text, string prompt)
        {
            foreach (Match match in _Placeholder.Matches(text))
            {
                string name = match.Groups[2].Value;
                string? value = null;
                switch (match.Groups[1].Value)
                {
                    case "vessel": value = (await _Database.Vessels.EnumerateAsync().ConfigureAwait(false)).FirstOrDefault(v => v.Name == name)?.Id; break;
                    case "fleet": value = (await _Database.Fleets.EnumerateAsync().ConfigureAwait(false)).FirstOrDefault(f => f.Name == name)?.Id; break;
                    case "employee": value = (await _Database.Employees.ReadByNameAsync(Constants.DefaultTenantId, name).ConfigureAwait(false))?.Id; break;
                    case "prompt": value = Regex.Matches(prompt, Regex.Escape(name) + "[A-Za-z0-9_]+").LastOrDefault()?.Value; break;
                    default: value = Saved.TryGetValue(name, out string? saved) ? saved : null; break;
                }

                text = text.Replace(match.Value, value ?? throw new InvalidOperationException("nothing fills " + match.Value), StringComparison.Ordinal);
            }

            return text;
        }

        private static string Tail(string prompt)
        {
            return prompt.Length > 1200 ? prompt.Substring(prompt.Length - 1200) : prompt;
        }
    }
}
