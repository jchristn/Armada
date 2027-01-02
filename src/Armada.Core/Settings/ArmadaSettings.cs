namespace Armada.Core.Settings
{
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.Json.Serialization.Metadata;
    using Armada.Core.Enums;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;

    /// <summary>
    /// Top-level application settings.
    /// </summary>
    public class ArmadaSettings
    {
        #region Public-Members

        /// <summary>
        /// Root data directory for Armada.
        /// </summary>
        public string DataDirectory
        {
            get => _DataDirectory;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(DataDirectory));
                _DataDirectory = value;
            }
        }

        /// <summary>
        /// Database file path.
        /// </summary>
        public string DatabasePath
        {
            get => _DatabasePath;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(DatabasePath));
                _DatabasePath = value;
                _DatabasePathConfigured = true;
            }
        }

        /// <summary>
        /// Log directory path.
        /// </summary>
        public string LogDirectory
        {
            get => _LogDirectory;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(LogDirectory));
                _LogDirectory = value;
            }
        }

        /// <summary>
        /// Directory for git worktree docks.
        /// </summary>
        public string DocksDirectory
        {
            get => _DocksDirectory;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(DocksDirectory));
                _DocksDirectory = value;
            }
        }

        /// <summary>
        /// Directory for bare repository clones.
        /// </summary>
        public string ReposDirectory
        {
            get => _ReposDirectory;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(ReposDirectory));
                _ReposDirectory = value;
            }
        }

        /// <summary>
        /// Admiral REST API port.
        /// </summary>
        public int AdmiralPort
        {
            get => _AdmiralPort;
            set
            {
                if (value < 1 || value > 65535) throw new ArgumentOutOfRangeException(nameof(AdmiralPort));
                _AdmiralPort = value;
            }
        }

        /// <summary>
        /// MCP server port.
        /// </summary>
        public int McpPort
        {
            get => _McpPort;
            set
            {
                if (value < 1 || value > 65535) throw new ArgumentOutOfRangeException(nameof(McpPort));
                _McpPort = value;
            }
        }

        /// <summary>
        /// Whether the WebSocket endpoint (/ws) is enabled on the Admiral port.
        /// When true, clients can connect to ws://host:port/ws for real-time events.
        /// </summary>
        public bool WebSocketEnabled { get; set; } = true;

        /// <summary>
        /// Minimum available physical memory in bytes required before launching a captain. When available
        /// memory falls below this floor, dispatch defers the mission (leaves it pending for a later tick)
        /// rather than launching a captain likely to be OOM-killed mid-run. Zero (the default) disables the
        /// gate; the check also fails open if host memory cannot be measured. Clamped to non-negative.
        /// </summary>
        public long MinAvailableMemoryBytesForLaunch
        {
            get => _MinAvailableMemoryBytesForLaunch;
            set => _MinAvailableMemoryBytesForLaunch = value < 0 ? 0 : value;
        }

        /// <summary>
        /// How long, in minutes, a captain is quarantined after a provider usage-limit / auth failure or a
        /// crash loop before it is eligible for dispatch again. Clamped to a minimum of 1. Defaults to 15.
        /// </summary>
        public int CaptainQuarantineMinutes
        {
            get => _CaptainQuarantineMinutes;
            set => _CaptainQuarantineMinutes = value < 1 ? 1 : value;
        }

        /// <summary>
        /// Number of non-clean captain crashes within <see cref="CaptainCrashLoopWindowMinutes"/> that trips
        /// crash-loop detection and quarantines the captain. Set to 0 to disable crash-loop quarantine.
        /// Clamped to [0, 20]. Defaults to 3.
        /// </summary>
        public int CaptainCrashLoopThreshold
        {
            get => _CaptainCrashLoopThreshold;
            set => _CaptainCrashLoopThreshold = value < 0 ? 0 : (value > 20 ? 20 : value);
        }

        /// <summary>
        /// The sliding window, in minutes, over which captain crashes are counted for crash-loop detection.
        /// Clamped to a minimum of 1. Defaults to 15.
        /// </summary>
        public int CaptainCrashLoopWindowMinutes
        {
            get => _CaptainCrashLoopWindowMinutes;
            set => _CaptainCrashLoopWindowMinutes = value < 1 ? 1 : value;
        }

        /// <summary>
        /// Heartbeat check interval in seconds. Must be >= 5.
        /// </summary>
        public int HeartbeatIntervalSeconds
        {
            get => _HeartbeatIntervalSeconds;
            set
            {
                if (value < 5) throw new ArgumentOutOfRangeException(nameof(HeartbeatIntervalSeconds), "Must be >= 5");
                _HeartbeatIntervalSeconds = value;
            }
        }

        /// <summary>
        /// Stall detection threshold in minutes. Must be >= 1.
        /// </summary>
        public int StallThresholdMinutes
        {
            get => _StallThresholdMinutes;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(StallThresholdMinutes), "Must be >= 1");
                _StallThresholdMinutes = value;
            }
        }

        /// <summary>
        /// Hard limit in minutes for suppressing an output stall while a runtime tool is outstanding. Must be >= 1.
        /// Configure larger than StallThresholdMinutes to allow long quiet commands. Default: 60.
        /// </summary>
        public int ToolWaitHardLimitMinutes
        {
            get => _ToolWaitHardLimitMinutes;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(ToolWaitHardLimitMinutes), "Must be >= 1");
                _ToolWaitHardLimitMinutes = value;
            }
        }

        /// <summary>
        /// Output rate, in tokens per second, at or above which a model keeps the global timeouts (RS-8.8). A model
        /// profile measured slower gets its stall threshold, tool-wait hard limit and maximum runtime scaled up by this
        /// rate divided by its own, at most four times, unless the profile sets the value itself. 0 turns the scaling off.
        /// 0 to 1000. Default: 30.
        /// </summary>
        public int TimeoutScaleReferenceTokensPerSecond
        {
            get => _TimeoutScaleReferenceTokensPerSecond;
            set
            {
                if (value < 0 || value > 1000) throw new ArgumentOutOfRangeException(nameof(TimeoutScaleReferenceTokensPerSecond), "Must be between 0 and 1000");
                _TimeoutScaleReferenceTokensPerSecond = value;
            }
        }

        /// <summary>
        /// Token budget for the prior stage's handoff delivered to a captain whose served context is not known (CLI
        /// runtimes, endpoints without a context length). A reader with a known served context gets one eighth of it
        /// instead. Findings and required actions are delivered first, then relevant diff sections, then a pointer to
        /// the complete handoff artifact and the list of what did not fit. Clamped to [0, 1000000]; 0 delivers only the
        /// pointer and the did-not-fit list.
        /// </summary>
        public int HandoffBudgetTokens
        {
            get => _HandoffBudgetTokens;
            set => _HandoffBudgetTokens = value < 0 ? 0 : (value > 1000000 ? 1000000 : value);
        }

        /// <summary>
        /// Served context, in tokens, at or below which a mission renders the Compact employee prompt variant when nothing
        /// else chooses one (no voyage override, captain <c>promptVariant</c> option, or model profile rendering template).
        /// The served context is the captain's endpoint context (configured, else discovered), else its model profile's.
        /// Default 32768; 0 turns the automatic Compact choice off. Must be in range [0, 2097152].
        /// </summary>
        public int PromptVariantCompactMaxContextTokens
        {
            get => _PromptVariantCompactMaxContextTokens;
            set
            {
                if (value < 0 || value > 2097152) throw new ArgumentOutOfRangeException(nameof(PromptVariantCompactMaxContextTokens), "Must be between 0 and 2097152");
                _PromptVariantCompactMaxContextTokens = value;
            }
        }

        /// <summary>
        /// Served context, in tokens, at or below which a mission renders the Lean employee prompt variant when nothing
        /// else chooses one and the Compact threshold (<see cref="PromptVariantCompactMaxContextTokens"/>) does not apply.
        /// Default 65536; 0 turns the automatic Lean choice off. Must be in range [0, 2097152].
        /// </summary>
        public int PromptVariantLeanMaxContextTokens
        {
            get => _PromptVariantLeanMaxContextTokens;
            set
            {
                if (value < 0 || value > 2097152) throw new ArgumentOutOfRangeException(nameof(PromptVariantLeanMaxContextTokens), "Must be between 0 and 2097152");
                _PromptVariantLeanMaxContextTokens = value;
            }
        }

        /// <summary>
        /// Shared execution time limit, in minutes, for the stage-check commands and baseline checks a vessel's workflow profile defines (its build and unit-test
        /// commands, run in the dock after a stage's agent exits). A command that runs longer is reported as a timed-out
        /// check. Set it above the slowest command's real duration, or give the profile a narrower test command.
        /// Must be in range [1, 240].
        /// </summary>
        public int StageCheckTimeoutMinutes
        {
            get => _StageCheckTimeoutMinutes;
            set
            {
                if (value < 1 || value > 240) throw new ArgumentOutOfRangeException(nameof(StageCheckTimeoutMinutes), "Must be between 1 and 240");
                _StageCheckTimeoutMinutes = value;
            }
        }

        /// <summary>
        /// Maximum simultaneously executing stage checks per Harbor (including the local host). Queued checks wait.
        /// </summary>
        public int StageCheckConcurrencyPerHarbor
        {
            get => _StageCheckConcurrencyPerHarbor;
            set => _StageCheckConcurrencyPerHarbor = value >= 1 && value <= 64 ? value : throw new ArgumentOutOfRangeException(nameof(StageCheckConcurrencyPerHarbor));
        }

        private int _MergeQueueLeaseSeconds = 900;
        private int _MergeQueueRequeueLimit = 3;
        private int _MergeQueueBatchSize = 1;
        private int _StageCheckConcurrencyPerHarbor = 1;

        /// <summary>
        /// Recovery limit (the landing did not happen): How often is a landing run again after the target branch moved, or
        /// after the landing was lost? Counted for each run of the merge queue when a push is refused because the target
        /// branch moved (not a fast-forward), which is retried from a fresh fetch; and for each landing of a WorkProduced
        /// mission that was lost, which is enqueued again (merge queue) or landed again (other publishing modes) before it
        /// is held as LandingFailed. A lost landing also spends <see cref="MaxAdmiralRestartRecoveries"/>. Default 3. 0
        /// fails at once, as before 1.5.0. Values outside [0, 10] are clamped.
        /// </summary>
        public int MergeQueueRequeueLimit
        {
            get => _MergeQueueRequeueLimit;
            set
            {
                if (value < 0) value = 0;
                if (value > 10) value = 10;
                _MergeQueueRequeueLimit = value;
            }
        }

        /// <summary>
        /// Batched landing: the merge queue merges up to this many queued entries of one vessel and target branch into
        /// one integration worktree, verifies the result once, and publishes it with one push. A batch whose
        /// verification fails is split in half and each half is retried, down to single entries, so a failing entry is
        /// found without failing the others. Default 1 (off: each entry is merged, verified, and landed on its own).
        /// Values outside [1, 20] are clamped.
        /// </summary>
        public int MergeQueueBatchSize
        {
            get => _MergeQueueBatchSize;
            set
            {
                if (value < 1) value = 1;
                if (value > 20) value = 20;
                _MergeQueueBatchSize = value;
            }
        }

        /// <summary>
        /// Lifetime in seconds of the merge queue's processing lease. The Admiral that holds it renews it before every
        /// entry, so a long pass is never taken over while it is working; a crashed holder's lease expires after this
        /// long, after which another instance takes over and re-processes entries left in Testing. Default 900 (15
        /// minutes). Values outside [5, 14400] are clamped.
        /// </summary>
        public int MergeQueueLeaseSeconds
        {
            get => _MergeQueueLeaseSeconds;
            set
            {
                if (value < 5) value = 5;
                if (value > 14400) value = 14400;
                _MergeQueueLeaseSeconds = value;
            }
        }

        /// <summary>
        /// Recovery limit (the landing did not happen): How often is a landing retried that waited because the target
        /// checkout had uncommitted changes? These are not all landing retries: only a LocalMerge landing refused because
        /// of changes in tracked files counts, for each deferral. The health-loop sweep retries it once the checkout is
        /// clean, and never after <see cref="LandingDeferralDeadlineHours"/>. Target-branch drift needs no retry: landing
        /// integrates the current target before it publishes. Default 3. Set to 0 to disable automatic retries. Values
        /// outside [0, 10] are clamped.
        /// </summary>
        public int MaxLandingRetries
        {
            get => _MaxLandingRetries;
            set
            {
                if (value < 0) value = 0;
                if (value > 10) value = 10;
                _MaxLandingRetries = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often is a stage started again after its agent went silent? Silent means
        /// a stall: no output for the stall threshold, or no first output in its time. A provider timeout that ends the run
        /// is not counted here but against <see cref="MaxRecoveryAttempts"/>. Used up, a work stage tiers up and any other
        /// stage fails (R17-2.4). Cap: <see cref="MaxRecoveryAttempts"/>, so a higher value does nothing. Default 3;
        /// minimum 0; maximum 10.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 0 or above 10.</exception>
        public int MaxModelTimeoutRecoveries
        {
            get => _MaxModelTimeoutRecoveries;
            set
            {
                if (value < 0 || value > 10) throw new ArgumentOutOfRangeException(nameof(MaxModelTimeoutRecoveries), "Must be in range [0, 10].");
                _MaxModelTimeoutRecoveries = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often is a stage started again after its agent was interrupted, vanished
        /// or was signed out? An exit with an error code is not counted here: it is resumed within
        /// <see cref="MaxRecoveryAttempts"/>, or not at all. Used up, a work stage tiers up and any other stage fails (R17-2.4).
        /// Default 3; minimum 0; maximum 10.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 0 or above 10.</exception>
        public int MaxProcessExitRecoveries
        {
            get => _MaxProcessExitRecoveries;
            set
            {
                if (value < 0 || value > 10) throw new ArgumentOutOfRangeException(nameof(MaxProcessExitRecoveries), "Must be in range [0, 10].");
                _MaxProcessExitRecoveries = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often is a stage started again, or its landing resumed, after the
        /// Admiral restarted? A restart never spends any other cause's allowance (R17-2.5). Used up, a running stage fails
        /// and a landing is held as LandingFailed with its branch kept. Default 5; minimum 1; maximum 20.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 or above 20.</exception>
        public int MaxAdmiralRestartRecoveries
        {
            get => _MaxAdmiralRestartRecoveries;
            set
            {
                if (value < 1 || value > 20) throw new ArgumentOutOfRangeException(nameof(MaxAdmiralRestartRecoveries), "Must be in range [1, 20].");
                _MaxAdmiralRestartRecoveries = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often does a stage wait for a Harbor that is away when its agent has to
        /// be started again? Each wait also spends one of <see cref="MaxRecoveryAttempts"/>. Used up, the stage fails
        /// (R17-2.4). Cap: <see cref="MaxRecoveryAttempts"/>, so a higher value does nothing. Default 3; minimum 0; maximum
        /// 10.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 0 or above 10.</exception>
        public int MaxHostLostRecoveries
        {
            get => _MaxHostLostRecoveries;
            set
            {
                if (value < 0 || value > 10) throw new ArgumentOutOfRangeException(nameof(MaxHostLostRecoveries), "Must be in range [0, 10].");
                _MaxHostLostRecoveries = value;
            }
        }

        /// <summary>
        /// Server default first-response timeout for every stage, in milliseconds (R17-4.1), used when no stage, employee,
        /// captain or endpoint sets one. Null (the default) applies none, as in 1.6.0. Range 1,000 to 1,800,000.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        public int? FirstResponseTimeoutMs
        {
            get => _FirstResponseTimeoutMs;
            set => _FirstResponseTimeoutMs = StageTimeLimits.CheckFirstResponseTimeoutMs(value, nameof(FirstResponseTimeoutMs));
        }

        /// <summary>
        /// Server default stage budget in minutes (R17-4.1), used when no stage, employee or captain sets one. Null (the
        /// default) applies none, as in 1.6.0. Range 1 to 1,440.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside the range.</exception>
        public int? StageBudgetMinutes
        {
            get => _StageBudgetMinutes;
            set => _StageBudgetMinutes = StageTimeLimits.CheckStageBudgetMinutes(value, nameof(StageBudgetMinutes));
        }

        /// <summary>
        /// Server default overrun action (R17-4.1, decision D2). Default <see cref="StageOverrunActionEnum.RerouteThenTierUp"/>.
        /// </summary>
        public StageOverrunActionEnum StageOverrunAction { get; set; } = StageOverrunActionEnum.RerouteThenTierUp;

        /// <summary>
        /// What a dispatch does with work whose text clearly asks for another duty than the one that would do it. Default
        /// <see cref="DispatchRoutingModeEnum.RerouteAndWarn"/>.
        /// </summary>
        public DispatchRoutingModeEnum DispatchRouting { get; set; } = DispatchRoutingModeEnum.RerouteAndWarn;

        /// <summary>
        /// Stage attempts the observed first-response p50 and p95 are computed over, per captain and per endpoint
        /// (R17-4.7). Default 50; minimum 5; maximum 1,000.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 5 or above 1000.</exception>
        public int FirstResponseObservationWindow
        {
            get => _FirstResponseObservationWindow;
            set
            {
                if (value < 5 || value > 1000) throw new ArgumentOutOfRangeException(nameof(FirstResponseObservationWindow), "Must be in range [5, 1000].");
                _FirstResponseObservationWindow = value;
            }
        }

        /// <summary>
        /// Completed stages the observed stage duration p50 and p95 are computed over, per captain and employee (R17-5.17).
        /// Routing breaks ties by it and the Fastest strategy ranks by it (R17-5.18). Default 50; minimum 5; maximum 1,000.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 5 or above 1000.</exception>
        public int StageDurationObservationWindow
        {
            get => _StageDurationObservationWindow;
            set
            {
                if (value < 5 || value > 1000) throw new ArgumentOutOfRangeException(nameof(StageDurationObservationWindow), "Must be in range [5, 1000].");
                _StageDurationObservationWindow = value;
            }
        }

        /// <summary>
        /// First-response timeouts on one captain for one stage that count as an overrun (R17-4.5). Default 2; minimum 1;
        /// maximum 10.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 or above 10.</exception>
        public int FirstResponseTimeoutsPerOverrun
        {
            get => _FirstResponseTimeoutsPerOverrun;
            set
            {
                if (value < 1 || value > 10) throw new ArgumentOutOfRangeException(nameof(FirstResponseTimeoutsPerOverrun), "Must be in range [1, 10].");
                _FirstResponseTimeoutsPerOverrun = value;
            }
        }

        /// <summary>
        /// Slice cap an Architect is held to when the size probe classes its request Small and the pipeline sets no
        /// MaxArchitectSlices (R17-5.2). Default 1; minimum 1; maximum 50.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 or above 50.</exception>
        public int ArchitectSliceCapSmall
        {
            get => _ArchitectSliceCapSmall;
            set
            {
                if (value < 1 || value > 50) throw new ArgumentOutOfRangeException(nameof(ArchitectSliceCapSmall), "Must be in range [1, 50].");
                _ArchitectSliceCapSmall = value;
            }
        }

        /// <summary>
        /// Slice cap an Architect is held to when the size probe classes its request Medium and the pipeline sets no
        /// MaxArchitectSlices (R17-5.2). Default 2; minimum 1; maximum 50.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 or above 50.</exception>
        public int ArchitectSliceCapMedium
        {
            get => _ArchitectSliceCapMedium;
            set
            {
                if (value < 1 || value > 50) throw new ArgumentOutOfRangeException(nameof(ArchitectSliceCapMedium), "Must be in range [1, 50].");
                _ArchitectSliceCapMedium = value;
            }
        }

        /// <summary>
        /// Slice cap an Architect is held to when the size probe classes its request Large and the pipeline sets no
        /// MaxArchitectSlices (R17-5.2). Default 4; minimum 1; maximum 50.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1 or above 50.</exception>
        public int ArchitectSliceCapLarge
        {
            get => _ArchitectSliceCapLarge;
            set
            {
                if (value < 1 || value > 50) throw new ArgumentOutOfRangeException(nameof(ArchitectSliceCapLarge), "Must be in range [1, 50].");
                _ArchitectSliceCapLarge = value;
            }
        }

        /// <summary>
        /// Whether Worker, Test Engineer and Judge stages whose captain can read files get the prior stage, the diff and
        /// the repository context as files under .armada/ in the dock, named in the instructions with the diff stat, the
        /// changed files and the relevant tests, instead of pasted into the prompt (R17-5.7). Default true; false restores
        /// the 1.6.0 packed prompt. Captains without file access always get the packed prompt.
        /// </summary>
        public bool StageInstructionsByReference { get; set; } = true;

        /// <summary>
        /// Most slices of one Architect's plan that run at once when the pipeline sets no MaxParallelSlices (R17-5.14).
        /// Slices run together only when they are disjoint (owned paths do not overlap, neither owns what the other reads,
        /// neither depends on the other). Default 2; 0 is no slice limit; 1 runs slices one at a time. Range 0 to 20.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 0 or above 20.</exception>
        public int MaxParallelSlices
        {
            get => _MaxParallelSlices;
            set
            {
                if (value < 0 || value > 20) throw new ArgumentOutOfRangeException(nameof(MaxParallelSlices), "Must be in range [0, 20].");
                _MaxParallelSlices = value;
            }
        }

        /// <summary>
        /// Recovery limit (the work is wrong): How often is a stage run again that finished without doing its work? A work
        /// stage that ends with no change, no commit or no completion line goes to a fresh captain. Used up, it tiers up,
        /// or fails and is shown in Needs You. Default 1. With 0 it is not run again. Values outside [0, 5] are
        /// clamped.
        /// </summary>
        public int MaxNoOpRedispatchAttempts
        {
            get => _MaxNoOpRedispatchAttempts;
            set
            {
                if (value < 0) value = 0;
                if (value > 5) value = 5;
                _MaxNoOpRedispatchAttempts = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often in a row may preparing the worktree fail for the same cause before
        /// the mission fails? The agent never started: the same step, host and error came back. A cause that repeats this
        /// often is not transient (a repository that does not exist on the chosen host, a bad credential), and retrying it
        /// forever leaves the mission and its voyage open with no terminal state. A failure with a different cause starts a
        /// new count, and a Harbor that is away does not count. Default 8. Set to 0 to retry forever. Values outside [0,
        /// 100] are clamped.
        /// </summary>
        public int MaxIdenticalProvisionFailures
        {
            get => _MaxIdenticalProvisionFailures;
            set
            {
                if (value < 0) value = 0;
                if (value > 100) value = 100;
                _MaxIdenticalProvisionFailures = value;
            }
        }

        /// <summary>
        /// Captain that runs the format-only repair turn (RS-6.4): a tool-less call that restates a stage's own output in
        /// its contract's format when the work is done but the report broke the contract. Null (the default) uses the
        /// captain that wrote the output. An unknown captain id falls back to that captain.
        /// </summary>
        public string? OutputRepairNormalizerCaptainId { get; set; } = null;

        /// <summary>
        /// Recovery limit (the work is wrong): How often is a stage run again because its report broke the required format?
        /// When a Judge, Architect or verifier finishes with output that breaks its contract (no verdict, conflicting
        /// verdicts, an unsubstantiated PASS, a block without an affected case, or an invalid or missing plan), a
        /// format-only turn first restates the existing output; when that is not possible or is rejected, the same stage
        /// runs again with the exact errors quoted, up to this many times for one mission, before the mission fails. A
        /// model profile can set its own number. Default 1. Set to 0 to fail on the first contract violation (no format
        /// turn either). Values outside [0, 3] are clamped.
        /// </summary>
        public int MaxOutputRepairAttempts
        {
            get => _MaxOutputRepairAttempts;
            set
            {
                if (value < 0) value = 0;
                if (value > 3) value = 3;
                _MaxOutputRepairAttempts = value;
            }
        }

        /// <summary>
        /// Recovery limit (the work is wrong): How many rescue missions does one incident get? A rescue is a new mission
        /// that Armada dispatches for a Build mission outside a pipeline that failed with a compile error, failing tests, a
        /// landing conflict, a timeout or a crash. This does not limit how often the failed mission itself is started
        /// again: see <see cref="MaxRecoveryAttempts"/>. Used up, the incident stays open for a person. Default 2. Set to 0
        /// to turn rescues and their incidents off. Values outside [0, 5] are clamped.
        /// </summary>
        public int MaxMissionRecoveryAttempts
        {
            get => _MaxMissionRecoveryAttempts;
            set
            {
                if (value < 0) value = 0;
                if (value > 5) value = 5;
                _MaxMissionRecoveryAttempts = value;
            }
        }

        /// <summary>
        /// Global (default) landing mode for completed missions. Default: MergeAndPush.
        /// Can be overridden per-vessel or per-voyage.
        /// Resolution order: voyage.LandingMode > vessel.LandingMode > settings.LandingMode > MergeAndPush.
        /// </summary>
        public LandingModeEnum? LandingMode { get; set; } = LandingModeEnum.MergeAndPush;

        /// <summary>
        /// Global branch cleanup policy after successful landing.
        /// Can be overridden per-vessel. Default: LocalOnly.
        /// </summary>
        public BranchCleanupPolicyEnum BranchCleanupPolicy { get; set; } = BranchCleanupPolicyEnum.LocalOnly;

        /// <summary>
        /// Whether to enable auto-merge on the pull requests the PullRequest landing mode opens.
        /// A voyage's AutoMergePullRequests overrides it.
        /// </summary>
        public bool AutoMergePullRequests { get; set; } = false;

        /// <summary>
        /// Minutes a mission may await human review before the watchdog escalates and releases the
        /// held captain (mission and dock are preserved for the reviewer). 0 disables. Must be >= 0.
        /// </summary>
        public int ReviewTimeoutMinutes
        {
            get => _ReviewTimeoutMinutes;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(ReviewTimeoutMinutes), "Must be >= 0");
                _ReviewTimeoutMinutes = value;
            }
        }

        /// <summary>
        /// Hard ceiling, in minutes, on how long a single mission may run before it is force-failed
        /// as a runaway (a backstop independent of stall detection). 0 disables the cap. Must be >= 0.
        /// </summary>
        public int MaxMissionRuntimeMinutes
        {
            get => _MaxMissionRuntimeMinutes;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(MaxMissionRuntimeMinutes), "Must be >= 0");
                _MaxMissionRuntimeMinutes = value;
            }
        }

        /// <summary>
        /// When true (the default), the vessel's build and unit-test commands run in the dock after every
        /// work-producing stage that committed something, for every runtime, before the work is handed to the next
        /// stage. A failure resumes the captain with the output. A check that also fails on the stage's base commit is a
        /// pre-existing failure and does not block. When false, only Mux and API-endpoint stages are checked.
        /// </summary>
        public bool VerifyAllStageRuntimes { get; set; } = true;

        /// <summary>
        /// When true, the stages waiting on a stage that failed (and a final integration slice whose sibling slice
        /// failed) are marked Blocked instead of Cancelled. Blocked stages keep the voyage open until the failed stage is
        /// restarted, which returns them to Pending, or the voyage is cancelled. When false (the default), they are
        /// cancelled, the voyage settles as Failed, and restarting the failed stage still restores them.
        /// </summary>
        public bool BlockDependentsOfFailedStages { get; set; } = false;

        /// <summary>
        /// When true, a Judge is never assigned to a captain that ran an earlier stage (Worker, Test Engineer and so on)
        /// of the chain it reviews, even when that captain is requested; the Judge waits for an independent captain.
        /// When false (the default), an idle non-author captain is still preferred, but an author captain reviews the
        /// work when no other eligible captain is idle, and a requested author captain is honored.
        /// </summary>
        public bool ExcludeReviewAuthorsFromJudge { get; set; } = false;

        /// <summary>
        /// Base delay, in seconds, before a captain is resumed in place after a transient model or endpoint failure. Each
        /// further attempt doubles it (with jitter), up to 60 seconds, so a struggling local model server is not hit with
        /// an immediate retry storm. 0 resumes immediately. Must be in range [0, 60].
        /// </summary>
        public int TransientResumeDelaySeconds
        {
            get => _TransientResumeDelaySeconds;
            set
            {
                if (value < 0) value = 0;
                if (value > 60) value = 60;
                _TransientResumeDelaySeconds = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How many minutes may resumes go on past MaxRecoveryAttempts while the model
        /// provider fails? Covers a run of transient model or endpoint failures (5xx, overload, connection loss). Within it
        /// a captain keeps resuming in place with the capped backoff, so a proxy or model-server restart does not fail work
        /// in progress. A model profile can set its own number. Default 10. 0 limits transient failures to
        /// <see cref="MaxRecoveryAttempts"/>. Values outside [0, 120] are clamped.
        /// </summary>
        public int TransientOutageGraceMinutes
        {
            get => _TransientOutageGraceMinutes;
            set
            {
                if (value < 0) value = 0;
                if (value > 120) value = 120;
                _TransientOutageGraceMinutes = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often is a captain resumed after an exit that Armada cannot explain? An
        /// Unclassified exit is non-zero, with no provider error Armada recognizes, and not an abnormal death. Used up, the
        /// mission goes to tier-up. Cap: <see cref="MaxRecoveryAttempts"/>, or the MaxResumes of the captain's model
        /// profile, so a higher value does nothing. A model profile can set its own number. Default 1. Values outside [0,
        /// 3] are clamped.
        /// </summary>
        public int UnclassifiedResumeLimit
        {
            get => _UnclassifiedResumeLimit;
            set
            {
                if (value < 0) value = 0;
                if (value > 3) value = 3;
                _UnclassifiedResumeLimit = value;
            }
        }

        /// <summary>
        /// Recovery limit (the work is wrong): How often does rejected work go back for correction before another captain
        /// takes it? Counts automatic Judge rework rounds for one implementation slice. Used up, Armada tries a different
        /// Build captain within <see cref="MaxTierUps"/> and then stops. A model profile can raise it for the Build
        /// captain's model but never lower it, and a guard limit of an employee or tenant replaces it. Default 2. Values
        /// outside [1, 5] are clamped.
        /// </summary>
        public int JudgeReworkRounds
        {
            get => _JudgeReworkRounds;
            set
            {
                if (value < 1) value = 1;
                if (value > 5) value = 5;
                _JudgeReworkRounds = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often may one mission move to a stronger captain? A hop goes up the
        /// employee's tier-up ladder or, with no ladder, to a captain with a strictly higher effective tier (RS-5.6).
        /// Tier-ups after a rejected review spend the same hops. Default 2. 0 turns automatic tier-up off. Values outside
        /// [0, 5] are clamped.
        /// </summary>
        public int MaxTierUps
        {
            get => _MaxTierUps;
            set
            {
                if (value < 0) value = 0;
                if (value > 5) value = 5;
                _MaxTierUps = value;
            }
        }

        /// <summary>
        /// When true, a transient failure on a captain whose managed endpoint's circuit breaker is open tiers up right
        /// away (when a tier-up captain exists) instead of riding out the outage on resumes (RS-5.6). Default false.
        /// </summary>
        public bool TierUpOnOpenEndpointBreaker { get; set; } = false;

        /// <summary>
        /// How long, in minutes, a captain whose process runs on a Harbor that lost its link to the Admiral is held as
        /// unreachable instead of stalled. While held, missing output is not judged a stall: no recovery starts, no recovery
        /// attempt is counted, and the mission stays InProgress, because the captain may still be working on the Harbor.
        /// When the Harbor reconnects the stall clock restarts at the reconnect. After this grace the unreachable captain is
        /// handed to normal stall recovery. 0 turns the grace off (an unreachable captain is judged by the stall threshold
        /// at once). Must be in range [0, 1440].
        /// </summary>
        public int HarborDisconnectGraceMinutes
        {
            get => _HarborDisconnectGraceMinutes;
            set
            {
                if (value < 0) value = 0;
                if (value > 1440) value = 1440;
                _HarborDisconnectGraceMinutes = value;
            }
        }

        /// <summary>
        /// Recovery limit (the landing did not happen): How many hours does a landing wait for the target checkout to
        /// become clean? The time limit of the retries that <see cref="MaxLandingRetries"/> counts, from the first refusal
        /// of a LocalMerge landing. After it the mission stays LandingFailed for a person to retry. Default 24. 0 disables
        /// the automatic retry. Must be in range [0, 720].
        /// </summary>
        public int LandingDeferralDeadlineHours
        {
            get => _LandingDeferralDeadlineHours;
            set
            {
                if (value < 0) value = 0;
                if (value > 720) value = 720;
                _LandingDeferralDeadlineHours = value;
            }
        }

        /// <summary>
        /// Recovery limit (the agent stopped): How often is a captain started again on one mission, Admiral restarts not
        /// counted? These are not all recoveries: a stage that goes back to the queue, a tier-up, a rescue mission and a
        /// landing have limits of their own. Counted are relaunches after a stall, resumes after a provider or task failure
        /// or a failed stage check, and waits for a Harbor that is away. Also the cap of
        /// <see cref="MaxModelTimeoutRecoveries"/>, <see cref="MaxHostLostRecoveries"/> and
        /// <see cref="UnclassifiedResumeLimit"/>: above it they do nothing, and armada doctor warns. A model profile's
        /// MaxResumes replaces it for resumes after a failed run. Default 3; minimum 0.
        /// </summary>
        public int MaxRecoveryAttempts
        {
            get => _MaxRecoveryAttempts;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(MaxRecoveryAttempts), "Must be >= 0");
                _MaxRecoveryAttempts = value;
            }
        }

        /// <summary>
        /// Maximum log file size in bytes before rotation. Must be >= 1024.
        /// </summary>
        public long MaxLogFileSizeBytes
        {
            get => _MaxLogFileSizeBytes;
            set
            {
                if (value < 1024) throw new ArgumentOutOfRangeException(nameof(MaxLogFileSizeBytes), "Must be >= 1024");
                _MaxLogFileSizeBytes = value;
            }
        }

        /// <summary>
        /// Maximum number of rotated log files to keep per captain. Must be >= 1.
        /// </summary>
        public int MaxLogFileCount
        {
            get => _MaxLogFileCount;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(MaxLogFileCount), "Must be >= 1");
                _MaxLogFileCount = value;
            }
        }

        /// <summary>
        /// Syslog targets for process-level logging.
        /// Defaults to a local syslog listener on 127.0.0.1:514.
        /// </summary>
        public List<SyslogServer> SyslogServers { get; set; } = new List<SyslogServer>
        {
            new SyslogServer("127.0.0.1", 514)
        };

        /// <summary>
        /// Data retention period in days for completed voyages, missions, and events.
        /// Records older than this are purged by the background expiry task.
        /// Set to 0 to disable automatic expiry. Must be >= 0.
        /// </summary>
        public int DataRetentionDays
        {
            get => _DataRetentionDays;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(DataRetentionDays), "Must be >= 0");
                _DataRetentionDays = value;
            }
        }

        /// <summary>
        /// Whether HTTP request-history capture is enabled.
        /// </summary>
        public bool RequestHistoryEnabled { get; set; } = true;

        /// <summary>
        /// Retention period in days for stored request history.
        /// Set to 0 to disable automatic request-history expiry.
        /// </summary>
        public int RequestHistoryRetentionDays
        {
            get => _RequestHistoryRetentionDays;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(RequestHistoryRetentionDays), "Must be >= 0");
                _RequestHistoryRetentionDays = value;
            }
        }

        /// <summary>
        /// Maximum number of request or response body bytes persisted per entry.
        /// Set to 0 to disable body capture.
        /// </summary>
        public int RequestHistoryMaxBodyBytes
        {
            get => _RequestHistoryMaxBodyBytes;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(RequestHistoryMaxBodyBytes), "Must be >= 0");
                _RequestHistoryMaxBodyBytes = value;
            }
        }

        /// <summary>
        /// Route prefixes or exact paths excluded from request-history capture.
        /// </summary>
        public List<string> RequestHistoryExcludeRoutes { get; set; } = new List<string>
        {
            "/api/v1/status/health",
            "/api/v1/request-history"
        };

        /// <summary>
        /// Whether sanitized request headers should be stored with request history.
        /// </summary>
        public bool RequestHistoryCaptureRequestHeaders { get; set; } = true;

        /// <summary>
        /// Whether sanitized response headers should be stored with request history.
        /// </summary>
        public bool RequestHistoryCaptureResponseHeaders { get; set; } = true;

        /// <summary>
        /// Minimum number of idle captains to maintain.
        /// When idle count drops below this, new captains are spawned automatically.
        /// Set to 0 to disable auto-scaling. Must be >= 0.
        /// </summary>
        public int MinIdleCaptains
        {
            get => _MinIdleCaptains;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(MinIdleCaptains), "Must be >= 0");
                _MinIdleCaptains = value;
            }
        }

        /// <summary>
        /// Global ceiling on missions (working captains) that may run simultaneously, enforced at
        /// dispatch admission as backpressure against unbounded concurrency. 0 = unlimited; negatives clamp to 1, values above 10000 to 10000.
        /// </summary>
        public int MaxConcurrentMissions
        {
            get => _MaxConcurrentMissions;
            set
            {
                int effective = ConcurrencyClamp.GlobalMissionLimit(value);
                if (effective != value) _ConcurrencyWarnings.Add("MaxConcurrentMissions clamped from " + value + " to " + effective + ".");
                _MaxConcurrentMissions = effective;
            }
        }

        /// <summary>
        /// Maximum total captains allowed. Set to 0 for unlimited. Must be >= 0.
        /// </summary>
        public int MaxCaptains
        {
            get => _MaxCaptains;
            set
            {
                if (value < 0) throw new ArgumentOutOfRangeException(nameof(MaxCaptains), "Must be >= 0");
                _MaxCaptains = value;
            }
        }

        /// <summary>
        /// Default test command for merge queue verification.
        /// Individual merge entries can override this.
        /// </summary>
        public string? MergeQueueTestCommand { get; set; } = null;

        /// <summary>
        /// Optional global GitHub token used for Armada-managed GitHub integrations.
        /// A vessel-specific override takes precedence when present.
        /// </summary>
        public string? GitHubToken { get; set; } = null;

        /// <summary>
        /// Releases: how registries are asked, how long a push is given to appear and how often it may be tried (AG-8.9 to AG-8.15).
        /// </summary>
        public PublishingSettings Publishing
        {
            get => _Publishing;
            set => _Publishing = value ?? new PublishingSettings();
        }

        /// <summary>
        /// The vault secret that holds <see cref="GitHubToken"/>, by name or id. The value itself is never written to the settings file.
        /// </summary>
        public string? GitHubTokenSecret { get; set; } = null;

        /// <summary>
        /// New repositories: the template directory and where repositories are created (AG-6.16).
        /// </summary>
        public ScaffoldSettings Scaffolding
        {
            get => _Scaffolding;
            set => _Scaffolding = value ?? new ScaffoldSettings();
        }

        /// <summary>
        /// Path to the external web dashboard directory (React build output).
        /// When set, the server serves static files from this directory at /dashboard.
        /// When null/empty, the server looks for a dashboard folder in the data directory, then next to its executable.
        /// Without a build, /dashboard answers a page that says how to build it.
        /// </summary>
        public string? DashboardPath { get; set; } = null;

        /// <summary>
        /// Whether self-registration via POST /api/v1/onboarding is enabled. Off by default: anyone who can reach the
        /// Admiral could otherwise create a user in any tenant whose id they know.
        /// </summary>
        public bool AllowSelfRegistration { get; set; } = false;

        /// <summary>
        /// Hosted mode (2.0.0): this Admiral is shared by unrelated tenants that sign up through Armada.Onboarding. When
        /// true, loading or saving the settings forces <see cref="UniqueEmailAcrossTenants"/>,
        /// <see cref="RequireHarborForLaunch"/> and <c>Harbor.RequireAuth</c> on, <see cref="AllowSelfRegistration"/>
        /// off; tenant work never runs on the Admiral host, and each
        /// tenant's REST and MCP requests are limited by <see cref="TenantRateLimit"/>. See docs/HOSTED_MODE.md.
        /// </summary>
        public bool HostedMode { get; set; } = false;

        /// <summary>
        /// When true (2.0.0), an email belongs to at most one user across all tenants: creating a user, or changing a
        /// user's email, to one already used in any tenant fails with 409. Sign-in finds the tenant by email, so a
        /// shared Admiral needs this. Forced on by <see cref="HostedMode"/>.
        /// </summary>
        public bool UniqueEmailAcrossTenants { get; set; } = false;

        /// <summary>
        /// Public URL of the hosted account portal (the onboarding service), for example
        /// <c>https://accounts.example.com</c> (2.0.0). Reported by <c>GET /api/v1/status/health</c> so apps can offer
        /// sign-up, account deletion and billing links, and in a suspended account's sign-in answer. Null when this
        /// Admiral has no portal. Must be an absolute http or https URL.
        /// </summary>
        public string? PortalUrl
        {
            get { return _PortalUrl; }
            set
            {
                if (String.IsNullOrWhiteSpace(value)) { _PortalUrl = null; return; }
                string trimmed = value.Trim().TrimEnd('/');
                if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                    throw new ArgumentException("PortalUrl must be an absolute http or https URL", nameof(PortalUrl));
                _PortalUrl = trimmed;
            }
        }

        /// <summary>
        /// Per-tenant request budget applied in <see cref="HostedMode"/> (2.0.0). Never null; setting null restores the
        /// defaults.
        /// </summary>
        public TenantRateLimitSettings TenantRateLimit
        {
            get => _TenantRateLimit;
            set => _TenantRateLimit = value ?? new TenantRateLimitSettings();
        }

        /// <summary>
        /// When true, a mission is only assigned when an eligible Harbor owned by the requesting user (the
        /// mission's user) is connected; the Admiral never falls back to running the captain in-process or on
        /// another user's Harbor. Missions wait (stay Pending and are retried) until that user's Harbor
        /// connects. A Harbor's owning user comes only from the Armada credential it presents (its AccessKey);
        /// a credential-less loopback Harbor has no owner, so it satisfies this only for missions with no user.
        /// When false (default), the Admiral delegates to a connected Harbor when one is available and otherwise
        /// runs the captain locally. Either way, a mission whose dock is already on a Harbor is never relaunched
        /// on another Harbor; with this off it falls back to the Admiral host when that Harbor is unavailable.
        /// </summary>
        public bool RequireHarborForLaunch { get; set; } = false;

        /// <summary>
        /// Default agent runtime to use when auto-creating captains.
        /// Null means auto-detect from PATH.
        /// </summary>
        public string? DefaultRuntime { get; set; } = null;

        /// <summary>
        /// Identifier (vsl_ prefix) of the vessel that holds Armada's own source, used by the dashboard
        /// "Rebuild Armada" feature to know which repository to build from. Null disables self-rebuild until
        /// an operator designates the vessel. Preferred over a per-vessel flag so exactly one vessel can be
        /// Armada itself. See docs/SERVER_REBUILD.md.
        /// </summary>
        public string? SelfVesselId { get; set; } = null;

        /// <summary>
        /// Number of published rebuild "slots" to retain on disk for rollback. Clamped to a minimum of 1;
        /// defaults to 3. See docs/SERVER_REBUILD.md.
        /// </summary>
        public int RebuildSlotRetentionCount
        {
            get => _RebuildSlotRetentionCount;
            set => _RebuildSlotRetentionCount = value < 1 ? 1 : value;
        }

        /// <summary>
        /// Identifier (hbr_ prefix) of an on-box Harbor that performs the health-gated cutover during a
        /// rebuild: it launches the new slot, polls health, and rolls back to the previous slot on failure.
        /// Null uses the built-in in-process baton (no automatic rollback). Only meaningful when the Harbor is
        /// co-located with the Admiral. See docs/SERVER_REBUILD.md.
        /// </summary>
        public string? RebuildSupervisorHarborId { get; set; } = null;

        /// <summary>
        /// Enable desktop notifications on mission completion/failure.
        /// </summary>
        public bool Notifications { get; set; } = true;

        /// <summary>
        /// Ring terminal bell on mission completion/failure during watch.
        /// </summary>
        public bool TerminalBell { get; set; } = true;

        /// <summary>
        /// Per-runtime agent configuration.
        /// </summary>
        public List<AgentSettings> Agents { get; set; } = new List<AgentSettings>();

        /// <summary>
        /// Delivery to notification endpoints, and the thresholds of mission.overdue and pool.exhausted (AG-5.11).
        /// </summary>
        public NotificationEndpointSettings NotificationEndpoints
        {
            get => _NotificationEndpoints;
            set => _NotificationEndpoints = value ?? new NotificationEndpointSettings();
        }

        /// <summary>
        /// Database connection settings.
        /// When set, takes precedence over DatabasePath for database initialization.
        /// </summary>
        public DatabaseSettings Database
        {
            get => _Database;
            set => _Database = value ?? new DatabaseSettings();
        }

        /// <summary>
        /// REST API listener settings.
        /// </summary>
        public RestSettings Rest { get; set; } = new RestSettings();

        /// <summary>
        /// Limits on the work that employees hand to each other. Each one can be turned off.
        /// </summary>
        public GuardSettings Guards { get; set; } = new GuardSettings();

        /// <summary>
        /// Missions that wait for an answer: how long a dock is kept and when the manager is told.
        /// </summary>
        public WaitingSettings Waiting
        {
            get => _Waiting;
            set => _Waiting = value ?? new WaitingSettings();
        }

        private WaitingSettings _Waiting = new WaitingSettings();

        /// <summary>
        /// Remote employees and peers (AG-4.12 to AG-4.15).
        /// </summary>
        public RemoteEmployeeSettings RemoteEmployees
        {
            get => _RemoteEmployees;
            set => _RemoteEmployees = value ?? new RemoteEmployeeSettings();
        }

        /// <summary>
        /// Insights: how often the rollups run and how long they are kept (AG-9.2).
        /// </summary>
        public InsightsSettings Insights
        {
            get => _Insights;
            set => _Insights = value ?? new InsightsSettings();
        }

        /// <summary>
        /// Bounds of standing orders and the wake scheduler: the default minimum and maximum interval, and how many wakes of a
        /// tenant run at once.
        /// </summary>
        public WakeSettings Wakes
        {
            get => _Wakes;
            set => _Wakes = value ?? new WakeSettings();
        }

        /// <summary>
        /// MCP server settings.
        /// </summary>
        public McpSettings Mcp
        {
            get => _Mcp;
            set => _Mcp = value ?? new McpSettings();
        }

        /// <summary>
        /// Login rate limiting and lockout: failed password logins per account and failed authentications per client
        /// address (429 with Retry-After while locked out).
        /// </summary>
        public LoginRateLimitSettings LoginRateLimit
        {
            get => _LoginRateLimit;
            set => _LoginRateLimit = value ?? new LoginRateLimitSettings();
        }

        /// <summary>
        /// How people prove who they are (2.0.0). Never null; setting null restores the defaults.
        /// </summary>
        public AccessSettings Access
        {
            get => _Access;
            set => _Access = value ?? new AccessSettings();
        }

        /// <summary>
        /// Posts where outsiders read (2.0.0, AG-8.18): the rate per channel and the footer. Never null; setting null restores the defaults.
        /// </summary>
        public OutwardSettings Outward
        {
            get => _Outward;
            set => _Outward = value ?? new OutwardSettings();
        }

        /// <summary>
        /// The A2A server (2.0.0, AG-4.4), written as "a2a" in settings.json. Never null; setting null restores the defaults.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyName("a2a")]
        public A2ASettings A2A
        {
            get => _A2A;
            set => _A2A = value ?? new A2ASettings();
        }

        /// <summary>
        /// Where the Admiral keeps its master key (2.0.0). Never null; setting null restores the defaults.
        /// </summary>
        public VaultSettings Vault
        {
            get => _Vault;
            set => _Vault = value ?? new VaultSettings();
        }

        /// <summary>
        /// Scratch workspaces (AG-6.8): retention after the lineage closes and the size cap. Never null; setting null
        /// restores the defaults.
        /// </summary>
        public ScratchSettings Scratch
        {
            get => _Scratch;
            set => _Scratch = value ?? new ScratchSettings();
        }

        /// <summary>
        /// Artifacts (AG-6.9): the largest artifact and the most bytes per lineage. Never null; setting null restores the
        /// defaults.
        /// </summary>
        public ArtifactSettings Artifacts
        {
            get => _Artifacts;
            set => _Artifacts = value ?? new ArtifactSettings();
        }

        /// <summary>
        /// Employee memory: the pinned set of each employee and the lessons written when a lineage closes (2.0.0). Never null;
        /// setting null restores the defaults.
        /// </summary>
        public MemorySettings Memory
        {
            get => _Memory;
            set => _Memory = value ?? new MemorySettings();
        }

        /// <summary>
        /// Runtime login settings: managed login root, verification and usage refresh intervals, idle sign-in renewal lead
        /// time and identity display. Never null; setting null restores the defaults.
        /// </summary>
        public RuntimeLoginSettings RuntimeLogins
        {
            get => _RuntimeLogins;
            set => _RuntimeLogins = value ?? new RuntimeLoginSettings();
        }

        /// <summary>
        /// Message template settings for commit messages and PR descriptions.
        /// </summary>
        public MessageTemplateSettings MessageTemplates { get; set; } = new MessageTemplateSettings();

        /// <summary>
        /// Remote-control tunnel settings.
        /// </summary>
        public RemoteControlSettings RemoteControl
        {
            get => _RemoteControl;
            set => _RemoteControl = value ?? new RemoteControlSettings();
        }

        /// <summary>
        /// Telemetry export settings (OpenTelemetry via Prometheus/Grafana/Loki). Disabled by default.
        /// </summary>
        public TelemetrySettings Telemetry
        {
            get => _Telemetry;
            set => _Telemetry = value ?? new TelemetrySettings();
        }

        /// <summary>
        /// Optional Weathertop rate cards for API-equivalent cost of token usage (enabled, base URL, refresh interval,
        /// request timeout). Disabled by default, which makes no outbound request. Never null; setting null restores the
        /// defaults.
        /// </summary>
        public WeathertopSettings Weathertop
        {
            get => _Weathertop;
            set => _Weathertop = value ?? new WeathertopSettings();
        }

        /// <summary>
        /// Reserved: the intended deployment shape, Local (standalone, captains in-process) or Split (captains on
        /// attached Harbor runners). Defaults to Local. Informational in 1.0: nothing reads it. Routing to Harbors
        /// happens whenever a Harbor is connected, whatever this value, and <see cref="RequireHarborForLaunch"/> is
        /// the setting that keeps captains off the Admiral host.
        /// </summary>
        public DeploymentModeEnum DeploymentMode { get; set; } = DeploymentModeEnum.Local;

        /// <summary>
        /// Server-side Harbor subsystem settings (link endpoint, auth, heartbeats, routing capacity).
        /// </summary>
        public HarborServerSettings Harbor
        {
            get => _Harbor;
            set => _Harbor = value ?? new HarborServerSettings();
        }

        /// <summary>
        /// Bulk vessel import settings (discovery roots, depth, excluded directory names, inline batch limit).
        /// Never null; setting null restores the defaults.
        /// </summary>
        public VesselImportSettings Import
        {
            get => _Import;
            set => _Import = value ?? new VesselImportSettings();
        }

        /// <summary>
        /// Conversation settings (history window, proposal expiry, work tracker interval, milestone narration, turn
        /// timeout). Never null; setting null restores the defaults.
        /// </summary>
        public ExecutiveSettings Executives
        {
            get => _Executives;
            set => _Executives = value ?? new ExecutiveSettings();
        }

        /// <summary>
        /// Conversation settings: how long a conversation on a vessel keeps its reading dock while idle. Never null;
        /// setting null restores the defaults.
        /// </summary>
        public ConversationSettings Conversations
        {
            get => _Conversations;
            set => _Conversations = value ?? new ConversationSettings();
        }

        /// <summary>
        /// CLI tool permission settings (server default policies for conversation turns and missions, owner approval, prompt
        /// timeout). Never null; setting null restores the defaults.
        /// </summary>
        public CliPermissionSettings Permissions
        {
            get => _Permissions;
            set => _Permissions = value ?? new CliPermissionSettings();
        }

        /// <summary>
        /// Fleet action settings (concurrency cap, default timeout, output cap, run retention).
        /// Never null; setting null restores the defaults.
        /// </summary>
        public FleetActionSettings FleetActions
        {
            get => _FleetActions;
            set => _FleetActions = value ?? new FleetActionSettings();
        }

        /// <summary>
        /// Evaluation (Evaluate) settings: the token budget and concurrency limits, overall and per inference host,
        /// separate from production. Never null; setting null restores the defaults.
        /// </summary>
        public EvaluationSettings Evaluation
        {
            get => _Evaluation;
            set => _Evaluation = value ?? new EvaluationSettings();
        }

        /// <summary>
        /// Model alert settings: the periodic scorecard evaluation pass, the optional push and the thresholds (defaults
        /// and per-employee overrides). Never null; setting null restores the defaults.
        /// </summary>
        public ModelAlertSettings ModelAlerts
        {
            get => _ModelAlerts;
            set => _ModelAlerts = value ?? new ModelAlertSettings();
        }

        /// <summary>
        /// Routing from outcome data (RS-8.5, RS-8.6): ranking within a tier and profile tier suggestions. Both off by
        /// default. Never null; setting null restores the defaults.
        /// </summary>
        public RoutingDataSettings RoutingData
        {
            get => _RoutingData;
            set => _RoutingData = value ?? new RoutingDataSettings();
        }

        /// <summary>
        /// What Armada asks of the employees that verify work (AG-7.15). Never null; setting null restores the defaults, which
        /// refuse nothing.
        /// </summary>
        public VerificationSettings Verification
        {
            get => _Verification;
            set => _Verification = value ?? new VerificationSettings();
        }

        /// <summary>
        /// Vessel health evaluation settings (schedule, concurrency, freshness, scored criteria, thresholds).
        /// Never null; setting null restores the defaults.
        /// </summary>
        public RepositoryHealthSettings RepositoryHealth
        {
            get => _RepositoryHealth;
            set => _RepositoryHealth = value ?? new RepositoryHealthSettings();
        }

        /// <summary>Background storage inventory configuration.</summary>
        public StorageSettings Storage
        {
            get => _Storage;
            set => _Storage = value ?? new StorageSettings();
        }

        private StorageSettings _Storage = new StorageSettings();

        /// <summary>
        /// Mission and voyage black box: capture, storage target, retention and sweeper (docs/BLACKBOX.md). Never null;
        /// setting null restores the defaults. Storage secrets are masked on every settings read.
        /// </summary>
        public BlackBoxSettings BlackBox
        {
            get => _BlackBox;
            set => _BlackBox = value ?? new BlackBoxSettings();
        }

        private BlackBoxSettings _BlackBox = new BlackBoxSettings();

        /// <summary>
        /// Retention for conversations, finished background jobs, and finished import batches, pruned on the
        /// health-check loop's slow cadence. Never null; setting null restores the defaults.
        /// </summary>
        public RetentionSettings Retention
        {
            get => _Retention;
            set => _Retention = value ?? new RetentionSettings();
        }

        /// <summary>
        /// Push notification settings for the mobile apps (enabled, optional Expo access token, default categories,
        /// per-user rate limit, dedupe window). Never null; setting null restores the defaults.
        /// </summary>
        public PushSettings Push
        {
            get => _Push;
            set => _Push = value ?? new PushSettings();
        }

        /// <summary>v1.3 concurrency defaults and bounds: vessel and captain slot defaults, hierarchy depth, starvation, admission lock timeout and wait retention.</summary>
        public ConcurrencySettings Concurrency
        {
            get => _Concurrency;
            set => _Concurrency = value ?? new ConcurrencySettings();
        }

        private ConcurrencySettings _Concurrency = new ConcurrencySettings();
        private long _ConcurrencyRevision;

        /// <summary>Persisted optimistic-update revision of <see cref="Concurrency"/>. Zero means no API update has been recorded.</summary>
        public long ConcurrencyRevision
        {
            get => System.Threading.Interlocked.Read(ref _ConcurrencyRevision);
            set => System.Threading.Interlocked.Exchange(ref _ConcurrencyRevision, Math.Max(0, value));
        }
        private readonly List<string> _ConcurrencyWarnings = new List<string>();

        /// <summary>Usage-aware selection policy. Defaults to Observe/FirstAvailable; null restores defaults. A complete group is validated before replacement.</summary>
        public UsageSelectionSettings UsageSelection
        {
            get => _UsageSelection;
            set
            {
                UsageSelectionSettings incoming = value ?? new UsageSelectionSettings();
                incoming.Validate();
                _UsageSelection = incoming;
            }
        }

        /// <summary>Whether startup restored a policy settings write that did not finish committing.</summary>
        [JsonIgnore]
        public bool UsageSelectionRecoveryPerformed { get; private set; }

        internal string SerializeForStorage()
        {
            UsageSelection.Validate();
            NormalizeConcurrency();
            NormalizePaths();
            return JsonSerializer.Serialize(this, _SerializerOptions);
        }

        private UsageSelectionSettings _UsageSelection = new UsageSelectionSettings();
        private UsageSelectionSettings? _UsageSelectionOverride;
        private long _UsageSelectionRevision;

        /// <summary>Effective environment policy when present, otherwise file-backed policy. Never serialized into the settings file.</summary>
        [JsonIgnore]
        public UsageSelectionSettings EffectiveUsageSelection => _UsageSelectionOverride ?? UsageSelection;

        /// <summary>Persisted optimistic-update revision. Zero means no API policy update has been recorded.</summary>
        public long UsageSelectionRevision
        {
            get => System.Threading.Interlocked.Read(ref _UsageSelectionRevision);
            set => System.Threading.Interlocked.Exchange(ref _UsageSelectionRevision, Math.Max(0, value));
        }

        /// <summary>Install a validated startup environment override without replacing its file-backed value.</summary>
        public void SetUsageSelectionOverride(UsageSelectionSettings? policy)
        {
            policy?.Validate();
            _UsageSelectionOverride = policy?.Copy();
        }


        /// <summary>
        /// Account usage capture settings (server switch, interval floor, probe concurrency and timeouts,
        /// excerpt cap, raw/rollup retention days). Never null; setting null restores the defaults.
        /// </summary>
        public UsageCaptureSettings UsageCapture
        {
            get => _UsageCapture;
            set => _UsageCapture = value ?? new UsageCaptureSettings();
        }

        /// <summary>
        /// The settings file these settings were loaded from or last saved to, used by <see cref="SaveAsync"/> when no
        /// path is given (and by backup and restore). Null means <see cref="DefaultSettingsPath"/>. Not persisted.
        /// </summary>
        [JsonIgnore]
        public string? SettingsFilePath { get; set; } = null;

        /// <summary>
        /// The effective settings file path: <see cref="SettingsFilePath"/> when set, otherwise
        /// <see cref="DefaultSettingsPath"/>.
        /// </summary>
        [JsonIgnore]
        public string EffectiveSettingsFilePath
        {
            get { return String.IsNullOrEmpty(SettingsFilePath) ? DefaultSettingsPath : SettingsFilePath!; }
        }

        #endregion

        #region Private-Members

        private WakeSettings _Wakes = new WakeSettings();
        private InsightsSettings _Insights = new InsightsSettings();

        private string _DataDirectory = Constants.DefaultDataDirectory;
        private ScaffoldSettings _Scaffolding = new ScaffoldSettings();
        private PublishingSettings _Publishing = new PublishingSettings();

        private string _DatabasePath = Path.Combine(
            Constants.DefaultDataDirectory,
            Constants.DefaultDatabaseFilename);

        private string _LogDirectory = Path.Combine(
            Constants.DefaultDataDirectory,
            "logs");

        private string _DocksDirectory = Path.Combine(
            Constants.DefaultDataDirectory,
            "docks");

        private string _ReposDirectory = Path.Combine(
            Constants.DefaultDataDirectory,
            "repos");

        private int _AdmiralPort = Constants.DefaultAdmiralPort;
        private int _McpPort = Constants.DefaultMcpPort;
        private int _RebuildSlotRetentionCount = 3;
        private long _MinAvailableMemoryBytesForLaunch = Constants.DefaultMinAvailableMemoryBytesForLaunch;
        private int _CaptainQuarantineMinutes = 15;
        private int _CaptainCrashLoopThreshold = 3;
        private int _CaptainCrashLoopWindowMinutes = 15;
        private int _HeartbeatIntervalSeconds = Constants.DefaultHeartbeatIntervalSeconds;
        private int _StallThresholdMinutes = Constants.DefaultStallThresholdMinutes;
        private int _ToolWaitHardLimitMinutes = 60;
        private int _TimeoutScaleReferenceTokensPerSecond = 30;
        private int _StageCheckTimeoutMinutes = Constants.DefaultStageCheckTimeoutMinutes;
        private int _HandoffBudgetTokens = Constants.DefaultHandoffBudgetTokens;
        private int _PromptVariantCompactMaxContextTokens = PromptVariantResolver.DefaultCompactMaxContextTokens;
        private int _PromptVariantLeanMaxContextTokens = PromptVariantResolver.DefaultLeanMaxContextTokens;
        private int _MaxRecoveryAttempts = Constants.DefaultMaxRecoveryAttempts;
        private int _MaxMissionRuntimeMinutes = Constants.DefaultMaxMissionRuntimeMinutes;
        private int _ReviewTimeoutMinutes = Constants.DefaultReviewTimeoutMinutes;
        private long _MaxLogFileSizeBytes = Constants.DefaultMaxLogFileSizeBytes;
        private int _MaxLogFileCount = Constants.DefaultMaxLogFileCount;
        private int _DataRetentionDays = Constants.DefaultDataRetentionDays;
        private int _RequestHistoryRetentionDays = Constants.DefaultRequestHistoryRetentionDays;
        private int _RequestHistoryMaxBodyBytes = Constants.DefaultRequestHistoryMaxBodyBytes;
        private int _MaxLandingRetries = 3;
        private int _MaxNoOpRedispatchAttempts = 1;
        private int? _FirstResponseTimeoutMs = null;
        private int? _StageBudgetMinutes = null;
        private int _FirstResponseTimeoutsPerOverrun = 2;
        private int _FirstResponseObservationWindow = 50;
        private int _StageDurationObservationWindow = 50;
        private int _ArchitectSliceCapSmall = 1;
        private int _ArchitectSliceCapMedium = 2;
        private int _ArchitectSliceCapLarge = 4;
        private int _MaxParallelSlices = 2;
        private int _MaxModelTimeoutRecoveries = 3;
        private int _MaxProcessExitRecoveries = 3;
        private int _MaxAdmiralRestartRecoveries = 5;
        private int _MaxHostLostRecoveries = 3;
        private RemoteEmployeeSettings _RemoteEmployees = new RemoteEmployeeSettings();
        private int _MaxIdenticalProvisionFailures = 8;
        private int _MaxOutputRepairAttempts = 1;
        private int _MaxMissionRecoveryAttempts = 2;
        private int _TransientResumeDelaySeconds = 5;
        private int _TransientOutageGraceMinutes = 10;
        private int _UnclassifiedResumeLimit = 1;
        private int _JudgeReworkRounds = 2;
        private int _MaxTierUps = 2;
        private int _HarborDisconnectGraceMinutes = 60;
        private int _LandingDeferralDeadlineHours = 24;
        private int _MinIdleCaptains = 0;
        private int _MaxCaptains = 0;
        private int _MaxConcurrentMissions = Constants.DefaultMaxConcurrentMissions;
        private RemoteControlSettings _RemoteControl = new RemoteControlSettings();
        private McpSettings _Mcp = new McpSettings();
        private LoginRateLimitSettings _LoginRateLimit = new LoginRateLimitSettings();
        private AccessSettings _Access = new AccessSettings();
        private OutwardSettings _Outward = new OutwardSettings();
        private A2ASettings _A2A = new A2ASettings();
        private VaultSettings _Vault = new VaultSettings();
        private ScratchSettings _Scratch = new ScratchSettings();
        private ArtifactSettings _Artifacts = new ArtifactSettings();
        private MemorySettings _Memory = new MemorySettings();
        private string? _PortalUrl = null;
        private TenantRateLimitSettings _TenantRateLimit = new TenantRateLimitSettings();
        private RuntimeLoginSettings _RuntimeLogins = new RuntimeLoginSettings();
        private TelemetrySettings _Telemetry = new TelemetrySettings();
        private WeathertopSettings _Weathertop = new WeathertopSettings();
        private HarborServerSettings _Harbor = new HarborServerSettings();
        private VesselImportSettings _Import = new VesselImportSettings();
        private FleetActionSettings _FleetActions = new FleetActionSettings();
        private EvaluationSettings _Evaluation = new EvaluationSettings();
        private ModelAlertSettings _ModelAlerts = new ModelAlertSettings();
        private RoutingDataSettings _RoutingData = new RoutingDataSettings();
        private VerificationSettings _Verification = new VerificationSettings();
        private ExecutiveSettings _Executives = new ExecutiveSettings();
        private ConversationSettings _Conversations = new ConversationSettings();
        private CliPermissionSettings _Permissions = new CliPermissionSettings();
        private RepositoryHealthSettings _RepositoryHealth = new RepositoryHealthSettings();
        private RetentionSettings _Retention = new RetentionSettings();
        private PushSettings _Push = new PushSettings();
        private UsageCaptureSettings _UsageCapture = new UsageCaptureSettings();
        private NotificationEndpointSettings _NotificationEndpoints = new NotificationEndpointSettings();
        private DatabaseSettings _Database = new DatabaseSettings();
        private bool _DatabasePathConfigured = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public ArmadaSettings()
        {
            if (Agents.Count == 0)
            {
                Agents.Add(new AgentSettings(
                    Enums.AgentRuntimeEnum.ClaudeCode,
                    "claude",
                    "--dangerously-skip-permissions --print")
                {
                    SupportsResume = true,
                    Environment = new Dictionary<string, string>
                    {
                        ["CLAUDE_CODE_DISABLE_NONINTERACTIVE_HINT"] = "1"
                    }
                });

                Agents.Add(new AgentSettings(
                    Enums.AgentRuntimeEnum.Codex,
                    "codex",
                    "--approval-mode full-auto"));

                Agents.Add(new AgentSettings(
                    Enums.AgentRuntimeEnum.Gemini,
                    "gemini",
                    "--sandbox none -p"));

                Agents.Add(new AgentSettings(
                    Enums.AgentRuntimeEnum.Cursor,
                    "cursor",
                    "--agent --prompt"));

                Agents.Add(new AgentSettings(
                    Enums.AgentRuntimeEnum.Mux,
                    "mux",
                    "print --yolo"));
            }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ensure all required directories exist.
        /// </summary>
        public void InitializeDirectories()
        {
            NormalizeConcurrency();
            NormalizePaths();
            // A new data directory is closed to other accounts. An existing one keeps its permissions: `armada doctor` says
            // when another account can read it.
            if (OperatingSystem.IsWindows() || Directory.Exists(DataDirectory)) Directory.CreateDirectory(DataDirectory);
            else Directory.CreateDirectory(DataDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            string? dbDirectory = Path.GetDirectoryName(DatabasePath);
            if (!String.IsNullOrEmpty(dbDirectory))
                Directory.CreateDirectory(dbDirectory);
            Directory.CreateDirectory(LogDirectory);
            Directory.CreateDirectory(DocksDirectory);
            Directory.CreateDirectory(ReposDirectory);
        }

        /// <summary>
        /// Save settings to a JSON file.
        /// </summary>
        /// <param name="path">File path. Defaults to <see cref="EffectiveSettingsFilePath"/> (the file the settings were
        /// loaded from, else ~/.armada/settings.json).</param>
        public async Task SaveAsync(string? path = null)
        {
            UsageSelection.Validate();
            NormalizeConcurrency();
            NormalizePaths();
            path ??= EffectiveSettingsFilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string json = JsonSerializer.Serialize(this, _SerializerOptions);
            await Task.Run(() => SettingsFileStore.Replace(path, json)).ConfigureAwait(false);
        }

        /// <summary>
        /// Load settings from a JSON file, or return defaults if file does not exist.
        /// The file stays as it is, also when an older version wrote it: a client of 2.0, such as <c>armada doctor
        /// --upgrade-check</c>, reads the file of an Admiral that still runs 1.x, which could not read the names of 2.0.
        /// The Admiral uses <see cref="LoadAndUpgradeAsync"/>.
        /// </summary>
        /// <param name="path">File path. Defaults to ~/.armada/settings.json.</param>
        /// <returns>Loaded or default settings.</returns>
        public static Task<ArmadaSettings> LoadAsync(string? path = null)
        {
            return LoadCoreAsync(path, false);
        }

        /// <summary>
        /// Load the settings of the Admiral that is starting. A file of an older version is rewritten with the names of
        /// this one, and a copy of the old file is kept beside it.
        /// </summary>
        /// <param name="path">File path. Defaults to ~/.armada/settings.json.</param>
        /// <returns>Loaded or default settings.</returns>
        public static Task<ArmadaSettings> LoadAndUpgradeAsync(string? path = null)
        {
            return LoadCoreAsync(path, true);
        }

        private static async Task<ArmadaSettings> LoadCoreAsync(string? path, bool upgradeFile)
        {
            path ??= DefaultSettingsPath;
            bool selectionRecovered = await UsageSelectionSettingsFileStore.RecoverPendingAsync(path).ConfigureAwait(false);
            if (!File.Exists(path))
            {
                ArmadaSettings defaults = new ArmadaSettings();
                defaults.SettingsFilePath = path;
                defaults.UsageSelectionRecoveryPerformed = selectionRecovered;
                defaults.NormalizeConcurrency();
                defaults.NormalizePaths();
                defaults.ApplyDerivedDefaults();
                return defaults;
            }
            string json;
            try { json = await File.ReadAllTextAsync(path).ConfigureAwait(false); }
            catch (IOException) when (UsageSelectionSettingsFileStore.HasPendingRecovery(path))
            {
                selectionRecovered |= await UsageSelectionSettingsFileStore.RecoverPendingAsync(path).ConfigureAwait(false);
                json = await File.ReadAllTextAsync(path).ConfigureAwait(false);
            }
            if (UsageSelectionSettingsFileStore.HasPendingRecovery(path))
            {
                selectionRecovered |= await UsageSelectionSettingsFileStore.RecoverPendingAsync(path).ConfigureAwait(false);
                json = await File.ReadAllTextAsync(path).ConfigureAwait(false);
            }
            if (upgradeFile) json = await SettingsNameMove.MoveFileAsync(path, json).ConfigureAwait(false);
            ArmadaSettings settings = ParseFile(path, ref json);
            settings.UsageSelectionRecoveryPerformed = selectionRecovered;
            settings.SettingsFilePath = path;
            settings.NormalizeConcurrency();
            settings.NormalizePaths();
            settings.ApplyDerivedDefaults();
            UsageDefaultsFile? previous = JsonSerializer.Deserialize<UsageDefaultsFile>(json, _SerializerOptions);
            if ((previous?.UsageCapture?.DefaultsRevision ?? 0) < 2)
            {
                // An Enabled or AllowPtyFallback value the file states is the operator's choice and is kept; only the
                // revision is stamped (UT-05).
                settings.UsageCapture.DefaultsRevision = 2;
                if (upgradeFile)
                {
                    // The file may belong to another account, as the settings file of a Docker install on a Linux host does.
                    // The settings are loaded either way, so the Admiral starts and says what it could not write.
                    try { settings.WriteBack(path); }
                    catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                    {
                        Console.Error.WriteLine("[Settings] " + path + " could not be rewritten with the current settings: " + ex.Message);
                    }
                }
            }
            return settings;
        }

        /// <summary>
        /// Rewrite the settings file with every current property, so settings added by an upgrade appear in the file
        /// with their default values (null ones as null). Nothing is written when the file already holds exactly this
        /// content; otherwise the previous file is kept as a backup (settings.json.bak-...). The file is written in
        /// place, so a single-file Docker bind mount works.
        /// </summary>
        /// <param name="path">File path. Defaults to <see cref="EffectiveSettingsFilePath"/>.</param>
        /// <returns>True when the file was written.</returns>
        /// <exception cref="IOException">The file could not be written.</exception>
        public bool WriteBack(string? path = null)
        {
            UsageSelection.Validate();
            ApplyHostedMode();
            NormalizeConcurrency();
            NormalizePaths();
            path ??= EffectiveSettingsFilePath;
            string json = JsonSerializer.Serialize(this, _SerializerOptions);
            return SettingsFileStore.SaveInPlace(path, json);
        }

        /// <summary>Normalize concurrency values after binding and log adjustments before persisting or using them.</summary>
        /// <param name="warning">Warning sink; defaults to stderr during settings-file loading before the server logger exists.</param>
        public void NormalizeConcurrency(Action<string>? warning = null)
        {
            warning ??= message => Console.Error.WriteLine("[Concurrency] Warning: " + message);
            foreach (string message in _ConcurrencyWarnings) warning(message);
            _ConcurrencyWarnings.Clear();
            foreach (string message in Concurrency.Normalize()) warning(message);
        }

        /// <summary>
        /// Fill settings whose default depends on other settings when the file leaves them empty:
        /// <see cref="HarborServerSettings.AdvertisedMcpBaseUrl"/> becomes this Admiral's MCP URL from
        /// <see cref="McpPort"/> and the REST hostname (http://localhost:7891/mcp when listening on all interfaces).
        /// </summary>
        public void ApplyDerivedDefaults()
        {
            if (_Harbor != null && String.IsNullOrWhiteSpace(_Harbor.AdvertisedMcpBaseUrl))
            {
                _Harbor.AdvertisedMcpBaseUrl = ArmadaMcpConfigBuilder.GetMcpUrl(McpPort, ArmadaMcpConfigBuilder.ClientHostFor(Rest?.Hostname));
            }
            ApplyHostedMode();
        }

        /// <summary>
        /// Apply what <see cref="HostedMode"/> forces (2.0.0): unique emails across tenants, a Harbor for every launch,
        /// authenticated Harbors and no self-registration. Does nothing when hosted mode is off.
        /// Called when settings are loaded and before they are written.
        /// </summary>
        /// <param name="warning">Receives one line per setting that was changed; defaults to stderr.</param>
        public void ApplyHostedMode(Action<string>? warning = null)
        {
            if (!HostedMode) return;
            warning ??= message => Console.Error.WriteLine("[HostedMode] " + message);
            if (!UniqueEmailAcrossTenants) { UniqueEmailAcrossTenants = true; warning("UniqueEmailAcrossTenants forced on"); }
            if (!RequireHarborForLaunch) { RequireHarborForLaunch = true; warning("RequireHarborForLaunch forced on"); }
            if (AllowSelfRegistration) { AllowSelfRegistration = false; warning("AllowSelfRegistration forced off"); }
            if (_Harbor != null && !_Harbor.RequireAuth) { _Harbor.RequireAuth = true; warning("Harbor.RequireAuth forced on"); }
        }

        /// <summary>
        /// Parse settings JSON exactly as <see cref="LoadAsync"/> does, so an
        /// editor can validate text before writing it. Existing validation guards remain; concurrency values clamp to their documented bounds.
        /// </summary>
        /// <param name="json">Settings JSON.</param>
        /// <returns>Parsed settings. <see cref="SettingsFilePath"/> is not set.</returns>
        /// <exception cref="JsonException">The text is not valid settings JSON.</exception>
        /// <exception cref="ArgumentException">A value is out of range or missing.</exception>
        public static ArmadaSettings Parse(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            ArmadaSettings? settings = JsonSerializer.Deserialize<ArmadaSettings>(SettingsNameMove.TryMove(json, out string moved) ? moved : json, _SerializerOptions);
            settings ??= new ArmadaSettings();
            settings.LandingMode ??= LandingModeEnum.MergeAndPush;
            settings.NormalizeConcurrency();
            settings.UsageSelection.Validate();
            settings.NormalizePaths();
            return settings;
        }

        /// <summary>
        /// The Admiral's own GitHub token. A vessel's token is a secret of the vault, which comes before this one.
        /// </summary>
        /// <returns>The token, or null when none is configured.</returns>
        public string? ResolveGitHubToken()
        {
            return String.IsNullOrWhiteSpace(GitHubToken) ? null : GitHubToken.Trim();
        }

        #endregion

        #region Private-Methods

        // A file whose captains for conversations hold an unknown value is read without that value.
        private static ArmadaSettings ParseFile(string path, ref string json)
        {
            try
            {
                return Parse(json);
            }
            catch (JsonException)
            {
                if (!ExecutiveCaptainSettingsRepair.TryRepair(json, _SerializerOptions, out string repaired, out List<string> problems)) throw;
                ArmadaSettings settings = Parse(repaired);
                foreach (string problem in problems) Console.Error.WriteLine("[Settings] " + path + ": " + problem);
                json = repaired;
                return settings;
            }
        }

        private void NormalizePaths()
        {
            _Database ??= new DatabaseSettings();

            if (_Database.Type == DatabaseTypeEnum.Sqlite)
            {
                string sqlitePath = ResolveEffectiveSqlitePath();
                _Database.Filename = sqlitePath;
                _DatabasePath = sqlitePath;
                _DatabasePathConfigured = true;
            }
        }

        private string ResolveEffectiveSqlitePath()
        {
            if (_Database.FilenameConfigured)
            {
                return ResolvePathRelativeToDataDirectory(_Database.Filename);
            }

            if (_DatabasePathConfigured)
            {
                return ResolvePathRelativeToDataDirectory(_DatabasePath);
            }

            return ResolvePathRelativeToDataDirectory(_Database.Filename);
        }

        private string ResolvePathRelativeToDataDirectory(string path)
        {
            if (Path.IsPathRooted(path))
                return Path.GetFullPath(path);

            return Path.GetFullPath(Path.Combine(DataDirectory, path));
        }

        #endregion

        #region Private-Static

        /// <summary>
        /// Default settings file path.
        /// </summary>
        public static readonly string DefaultSettingsPath = Path.Combine(
            Constants.DefaultDataDirectory,
            "settings.json");

        private static readonly JsonSerializerOptions _SerializerOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { SettingsSecretSlot.LeaveValuesOut } }
        };

        #endregion
    }
}
