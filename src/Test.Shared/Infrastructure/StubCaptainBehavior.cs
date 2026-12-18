namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    /// <summary>
    /// Script for <see cref="StubCaptainRuntime"/>: what the stub captain does on a conversation-scoped turn (Ask Armada) and on
    /// a mission (by default it writes one file in the dock and commits it, so the mission produces work and lands).
    /// Shared by every runtime instance the server creates, and records what happened for assertions.
    /// </summary>
    public sealed class StubCaptainBehavior
    {
        #region Public-Members

        /// <summary>
        /// Thread-scoped turn script returning the reply text. Default replies "Done." without calling tools.
        /// </summary>
        public Func<StubCaptainTurn, Task<string>> OnTurn { get; set; } = turn => Task.FromResult("Done.");

        /// <summary>
        /// Stdout lines a conversation-scoped turn writes, given the turn and the reply <see cref="OnTurn"/> returned (for
        /// example Claude Code stream-json events with a result usage block). Null writes the reply's own lines.
        /// </summary>
        public Func<StubCaptainTurn, string, List<string>>? TurnOutput { get; set; } = null;

        /// <summary>
        /// Reply to a prompt that is neither a conversation-scoped turn nor a mission (planning, refinement, vessel context,
        /// categorization). Default replies with a short plan.
        /// </summary>
        public Func<string, string> OnPrompt { get; set; } = prompt => "Plan:\n1. Add a file written by the stub captain.";

        /// <summary>
        /// Prompts of every other (planning, refinement, context) launch, in order.
        /// </summary>
        public ConcurrentQueue<string> PromptTexts { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// When false, a mission exits with code 1 without committing (a failed mission). Default true.
        /// </summary>
        public bool MissionsSucceed { get; set; } = true;

        /// <summary>
        /// Prompts of every conversation-scoped turn, in order.
        /// </summary>
        public ConcurrentQueue<string> TurnPrompts { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// Working directories of every mission launch, in order.
        /// </summary>
        public ConcurrentQueue<string> MissionDirectories { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// Errors raised while running a turn or a mission (empty when everything ran).
        /// </summary>
        public ConcurrentQueue<string> Errors { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// Optional gate a mission launch awaits before it reports its exit, so a test can hold the stub process
        /// running (its exit callback not yet fired) and observe the server while it is live. Null exits normally.
        /// </summary>
        public Task? MissionExitGate { get; set; }

        /// <summary>
        /// Optional per-launch mission script (fault injection). Null keeps the default: commit one file and exit 0, or exit
        /// 1 when <see cref="MissionsSucceed"/> is false.
        /// </summary>
        public Func<StubMissionLaunch, StubMissionScript>? OnMission { get; set; } = null;

        /// <summary>
        /// Script of every mission and conversation turn, played step by step with the launch's own MCP token. When set it
        /// replaces <see cref="OnTurn"/> and <see cref="OnMission"/>. <see cref="ScriptedOrganization"/> sets it.
        /// </summary>
        public Func<ScriptedCaptainRun, ScriptedCaptainScript>? OnLaunch { get; set; } = null;

        /// <summary>
        /// Counts a captain's launch by name, for <see cref="ScriptedCaptainRun.LaunchNumber"/>.
        /// </summary>
        public Func<string, int> NextCaptainLaunch { get; set; } = name => 1;

        /// <summary>
        /// Mission launches seen so far (used for <see cref="StubMissionLaunch.LaunchNumber"/>).
        /// </summary>
        public int MissionLaunches => _MissionLaunches;

        #endregion

        #region Private-Members

        private int _MissionLaunches = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Count a mission launch and return its one-based number.
        /// </summary>
        /// <returns>The launch number.</returns>
        public int NextMissionLaunch()
        {
            return System.Threading.Interlocked.Increment(ref _MissionLaunches);
        }

        #endregion
    }
}
