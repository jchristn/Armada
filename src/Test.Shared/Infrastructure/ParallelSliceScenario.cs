namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// One live parallel-slice scenario for <see cref="StubCaptainRuntime"/> (R17-5.16): the stub Architect answers with a
    /// plan of slices that own the given paths, each slice Worker writes its file (and may wait on a gate), the Judge passes,
    /// and a rework Worker sent back after a landing conflict merges the target branch and keeps both sides. Every launch is
    /// recognized by the scenario's token, which the voyage's request and each slice's description carry.
    /// </summary>
    public sealed class ParallelSliceScenario
    {
        #region Public-Members

        /// <summary>Unique token in the request and every slice description.</summary>
        public string Token { get; } = "PSLICE" + Guid.NewGuid().ToString("N").Substring(0, 8);

        /// <summary>The slices, in plan order.</summary>
        public List<ParallelSliceSpec> Slices { get; } = new List<ParallelSliceSpec>();

        /// <summary>Bare origin of the vessel (a rework merges its target branch from here).</summary>
        public string BarePath { get; set; } = "";

        /// <summary>Slice Worker launches (not reworks, not integration) wait here until this many are live, or the window ends.</summary>
        public CountdownEvent? LiveTogether { get; set; } = null;

        /// <summary>How long a slice Worker waits on <see cref="LiveTogether"/>.</summary>
        public int LiveWindowMs { get; set; } = 60000;

        /// <summary>Set when every slice Worker the countdown expects was live at the same time.</summary>
        public bool Overlapped { get; private set; } = false;

        /// <summary>Slice keys whose Worker waits on <see cref="HoldGate"/> before it commits.</summary>
        public HashSet<string> Held { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Gate held slice Workers wait on.</summary>
        public ManualResetEventSlim HoldGate { get; } = new ManualResetEventSlim(false);

        /// <summary>Launch log: role, slice key and UTC time, in order.</summary>
        public ConcurrentQueue<string> Launches { get; } = new ConcurrentQueue<string>();

        /// <summary>Docks the slice Workers ran in, by slice key.</summary>
        public ConcurrentDictionary<string, string> WorkerDocks { get; } = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Launch and exit times of each slice Worker, by slice key.</summary>
        public ConcurrentDictionary<string, DateTime[]> WorkerWindows { get; } = new ConcurrentDictionary<string, DateTime[]>(StringComparer.Ordinal);

        /// <summary>When each slice's Judge launched, by slice key (the latest launch).</summary>
        public ConcurrentDictionary<string, DateTime> JudgeLaunches { get; } = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);

        /// <summary>Rework Workers that merged a landing conflict.</summary>
        public int ConflictReworks => _ConflictReworks;

        /// <summary>Errors raised by the script.</summary>
        public ConcurrentQueue<string> Errors { get; } = new ConcurrentQueue<string>();

        #endregion

        #region Private-Members

        private int _ConflictReworks = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the launch belongs to this scenario.
        /// </summary>
        /// <param name="text">Launch prompt and instructions.</param>
        /// <returns>True when the token appears.</returns>
        public bool Owns(string text)
        {
            return text != null && text.Contains(Token, StringComparison.Ordinal);
        }

        /// <summary>
        /// Script one launch of this scenario.
        /// </summary>
        /// <param name="launch">The launch.</param>
        /// <param name="text">Launch prompt and instructions.</param>
        /// <returns>The script.</returns>
        public StubMissionScript Run(StubMissionLaunch launch, string text)
        {
            if (launch == null) throw new ArgumentNullException(nameof(launch));
            if (text.Contains("You are an Armada judge agent", StringComparison.Ordinal))
            {
                ParallelSliceSpec? reviewed = Slices.FirstOrDefault(s => text.Contains(s.Marker(Token), StringComparison.Ordinal));
                Launches.Enqueue("judge " + (reviewed?.Key ?? "integration") + " " + DateTime.UtcNow.ToString("O"));
                if (reviewed != null) JudgeLaunches[reviewed.Key] = DateTime.UtcNow;
                return Output(PassingJudge(reviewed?.FilePath ?? "README.md"), false);
            }

            if (text.Contains("You are an Armada architect agent", StringComparison.Ordinal))
            {
                Launches.Enqueue("architect " + DateTime.UtcNow.ToString("O"));
                return Output("```" + ArchitectPlanParser.FenceInfo + "\n" + PlanJson() + "\n```", false);
            }

            if (text.Contains("after a landing conflict", StringComparison.Ordinal))
            {
                Launches.Enqueue("conflict-rework " + DateTime.UtcNow.ToString("O"));
                MergeTargetKeepingBoth(launch.WorkingDirectory);
                Interlocked.Increment(ref _ConflictReworks);
                return Output("Merged main and kept both slices.\n" + StageOutputContract.ResultMarker + " COMPLETE", false);
            }

            ParallelSliceSpec? slice = Slices.FirstOrDefault(s => text.Contains(s.Marker(Token), StringComparison.Ordinal));
            bool rework = text.Contains(ReworkPromptBuilder.SectionPrefix, StringComparison.Ordinal);
            if (slice == null || rework)
            {
                Launches.Enqueue((slice == null ? "integration" : "rework " + slice.Key) + " " + DateTime.UtcNow.ToString("O"));
                return Output(StageOutputContract.ResultMarker + " COMPLETE", true);
            }

            DateTime started = DateTime.UtcNow;
            Launches.Enqueue("worker " + slice.Key + " " + started.ToString("O"));
            WorkerDocks[slice.Key] = launch.WorkingDirectory;
            if (LiveTogether != null)
            {
                try { LiveTogether.Signal(); }
                catch (InvalidOperationException) { }
                if (LiveTogether.Wait(LiveWindowMs)) Overlapped = true;
            }

            if (Held.Contains(slice.Key)) HoldGate.Wait(TimeSpan.FromMinutes(3));
            string path = Path.Combine(launch.WorkingDirectory, slice.FilePath.Replace('/', Path.DirectorySeparatorChar));
            string? dir = Path.GetDirectoryName(path);
            if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, slice.Content);
            WorkerWindows[slice.Key] = new DateTime[] { started, DateTime.UtcNow };
            return Output("Wrote " + slice.FilePath + ".\n" + StageOutputContract.ResultMarker + " COMPLETE", true);
        }

        /// <summary>
        /// The plan the stub Architect submits: one implementation slice per <see cref="Slices"/> entry and a final
        /// integration slice, contract version 4.
        /// </summary>
        /// <returns>Plan JSON.</returns>
        public string PlanJson()
        {
            ArchitectPlan plan = new ArchitectPlan
            {
                ContractVersion = StageOutputContract.PlanContractVersion,
                Requirements = new List<string> { "REQ-1" },
                Decisions = new List<string> { "Each slice writes only the file it owns." }
            };
            for (int i = 0; i < Slices.Count; i++)
            {
                ParallelSliceSpec slice = Slices[i];
                plan.Missions.Add(Mission("Slice " + slice.Key, slice.Marker(Token) + " Write " + slice.FilePath + ".", "implementation",
                    false, slice.OwnedPaths, slice.ReadsPaths, "AC-" + (i + 1)));
            }
            plan.Missions.Add(Mission("Integration", "Integrate the slices of " + Token + ".", "integration", true, new List<string>(), new List<string>(), "AC-INT"));
            return JsonSerializer.Serialize(plan);
        }

        #endregion

        #region Private-Methods

        private static ArchitectPlanMission Mission(string title, string description, string kind, bool waits, List<string> owned, List<string> reads, string criterion)
        {
            return new ArchitectPlanMission
            {
                Title = title,
                Description = description,
                Kind = kind,
                WaitForOtherMissions = waits,
                OwnedPaths = owned,
                ReadsPaths = reads,
                ValidationCommands = new List<string> { "git --version" },
                AcceptanceCriteria = new List<ArchitectAcceptanceCriterion> { new ArchitectAcceptanceCriterion
                {
                    Id = criterion,
                    RequirementIds = new List<string> { "REQ-1" },
                    DecisionIndexes = new List<int> { 1 },
                    Scenario = "Read the file the slice writes",
                    Expected = "It holds the slice's text",
                    Verification = "git --version",
                    NegativeCasesNotApplicableReason = "Static file content; no execution path."
                } }
            };
        }

        private static string PassingJudge(string file)
        {
            StringBuilder text = new StringBuilder();
            foreach (string lens in JudgeContract.RequiredLenses)
                text.Append("## ").Append(lens).Append("\nInspected `").Append(file).Append("` and ran `git --version` (exit 0); the change does what the slice asks.\n");
            text.Append("## Verdict\nThe criterion is met.\n").Append(StageOutputContract.VerdictMarker).Append(" PASS");
            return text.ToString();
        }

        private static StubMissionScript Output(string text, bool commit)
        {
            StubMissionScript script = new StubMissionScript();
            script.Commit = commit;
            script.Lines = new List<string>(text.Split('\n'));
            script.FinalMessage = text;
            return script;
        }

        // A landing conflict: bring the origin's main into this branch and keep both sides of every conflicted file.
        private void MergeTargetKeepingBoth(string dock)
        {
            LiveServerSetup.Git(dock, out string fetch, "fetch", BarePath, "main");
            int merge = LiveServerSetup.Git(dock, out string mergeOutput, "-c", "user.name=Stub Captain", "-c", "user.email=stub@armada.test",
                "merge", "--no-edit", "FETCH_HEAD");
            if (merge == 0) return;
            LiveServerSetup.Git(dock, out string conflicted, "diff", "--name-only", "--diff-filter=U");
            foreach (string file in conflicted.Split('\n').Select(f => f.Trim()).Where(f => f.Length > 0))
            {
                string path = Path.Combine(dock, file);
                string resolved = String.Join("\n", File.ReadAllLines(path)
                    .Where(l => !l.StartsWith("<<<<<<<", StringComparison.Ordinal) && !l.StartsWith("=======", StringComparison.Ordinal) && !l.StartsWith(">>>>>>>", StringComparison.Ordinal))) + "\n";
                File.WriteAllText(path, resolved);
                LiveServerSetup.Git(dock, out string _, "add", "--", file);
            }

            int commit = LiveServerSetup.Git(dock, out string commitOutput, "-c", "user.name=Stub Captain", "-c", "user.email=stub@armada.test",
                "-c", "commit.gpgsign=false", "commit", "--no-edit");
            if (commit != 0) Errors.Enqueue("conflict merge commit failed: " + fetch + " " + mergeOutput + " " + commitOutput);
        }

        #endregion
    }
}
