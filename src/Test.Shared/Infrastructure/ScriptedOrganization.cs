namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Runtimes;
    using Armada.Server;
    using SyslogLogging;

    /// <summary>
    /// The captains of a test organization, each with the scripts it plays, launch after launch. Installed on an
    /// in-process Admiral it replaces the Claude Code runtime, so everything around the captain (dispatch, tokens, MCP
    /// authorization, completion, landing) runs for real and nothing calls a model.
    /// </summary>
    public sealed class ScriptedOrganization
    {
        #region Public-Members

        /// <summary>
        /// Every launch, in the order it started.
        /// </summary>
        public ConcurrentQueue<ScriptedCaptainRun> Runs { get; } = new ConcurrentQueue<ScriptedCaptainRun>();

        /// <summary>
        /// Launches that could not be played: a captain with no script, or a step that threw. Empty in a passing test.
        /// </summary>
        public ConcurrentQueue<string> Errors => _Behavior.Errors;

        /// <summary>
        /// Chooses the script of a captain that has none of its own, or null. A Harbor does not tell the name of the captain it runs.
        /// </summary>
        public Func<ScriptedCaptainRun, ScriptedCaptainScript>? Otherwise { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();
        private readonly ConcurrentDictionary<string, Func<ScriptedCaptainRun, ScriptedCaptainScript>> _Scripts = new ConcurrentDictionary<string, Func<ScriptedCaptainRun, ScriptedCaptainScript>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, int> _Launches = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ScriptedOrganization()
        {
            _Behavior.OnLaunch = Choose;
            _Behavior.NextCaptainLaunch = name => _Launches.AddOrUpdate(name, 1, (string key, int count) => count + 1);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Give a captain the same script for every launch.
        /// </summary>
        /// <param name="captainName">Captain name, as the Admiral stores it.</param>
        /// <param name="script">Script.</param>
        /// <returns>This organization.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="script"/> is null.</exception>
        public ScriptedOrganization Play(string captainName, ScriptedCaptainScript script)
        {
            if (script == null) throw new ArgumentNullException(nameof(script));
            return Play(captainName, run => script);
        }

        /// <summary>
        /// Choose a captain's script per launch, for example by <see cref="ScriptedCaptainRun.LaunchNumber"/>, by whether
        /// it is a mission, or by what its prompt says.
        /// </summary>
        /// <param name="captainName">Captain name, as the Admiral stores it.</param>
        /// <param name="choose">Chooses the script.</param>
        /// <returns>This organization.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public ScriptedOrganization Play(string captainName, Func<ScriptedCaptainRun, ScriptedCaptainScript> choose)
        {
            if (String.IsNullOrEmpty(captainName)) throw new ArgumentNullException(nameof(captainName));
            _Scripts[captainName] = choose ?? throw new ArgumentNullException(nameof(choose));
            return this;
        }

        /// <summary>
        /// Install on a server. A restarted <see cref="InProcessArmadaServer"/> keeps it, from before its first dispatch.
        /// </summary>
        /// <param name="server">In-process server.</param>
        /// <param name="runtimes">Runtimes whose captains are scripted: Claude Code when none is named.</param>
        public void Install(ArmadaServer server, params AgentRuntimeEnum[] runtimes)
        {
            StubCaptainRuntime.Install(server, _Behavior, runtimes);
        }

        /// <summary>
        /// The runtime that plays the same scripts on a Harbor.
        /// </summary>
        /// <param name="logging">Logging.</param>
        /// <param name="nameOf">The captain that a working directory and a prompt are for.</param>
        /// <returns>The runtime of one launch.</returns>
        public HarborScriptedRuntime OnHarbor(SyslogLogging.LoggingModule logging, Func<string, string> nameOf)
        {
            return new HarborScriptedRuntime(logging, _Behavior, nameOf);
        }

        /// <summary>
        /// The runtimes of a Harbor that runs the same scripts.
        /// </summary>
        /// <param name="logging">Logging.</param>
        /// <returns>Runtimes whose captains play the scripts.</returns>
        public AgentRuntimeFactory RuntimesOf(LoggingModule logging)
        {
            AgentRuntimeFactory runtimes = new AgentRuntimeFactory(logging);
            runtimes.Override(AgentRuntimeEnum.ClaudeCode, () => new StubCaptainRuntime(logging, _Behavior));
            return runtimes;
        }

        /// <summary>
        /// A captain's launches, in order.
        /// </summary>
        /// <param name="captainName">Captain name.</param>
        /// <returns>The launches.</returns>
        public List<ScriptedCaptainRun> RunsOf(string captainName)
        {
            return Runs.Where(r => r.CaptainName == captainName).ToList();
        }

        #endregion

        #region Private-Methods

        private ScriptedCaptainScript Choose(ScriptedCaptainRun run)
        {
            Runs.Enqueue(run);
            if (!_Scripts.TryGetValue(run.CaptainName, out Func<ScriptedCaptainRun, ScriptedCaptainScript>? choose))
                choose = Otherwise;
            if (choose == null)
                throw new InvalidOperationException("captain " + run.CaptainName + " was launched and has no script");
            return choose(run);
        }

        #endregion
    }
}
