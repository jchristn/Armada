namespace Armada.Core.Services
{
    using System.Text;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// What the mission services share: the dependencies and state objects the <see cref="MissionService"/> facade
    /// creates once, and each service, so one service can call another. Built by the facade's constructor.
    /// </summary>
    internal sealed class MissionServiceContext
    {
        /// <summary>Shared AdmissionResults.</summary>
        internal MissionAdmissionResultStore AdmissionResults { get; set; } = default!;

        /// <summary>Shared BackgroundLaunches.</summary>
        internal BackgroundLaunchSet BackgroundLaunches { get; set; } = default!;

        /// <summary>Finds the worktree that has the branch of a mission.</summary>
        internal MissionBranchHolds BranchHolds { get; set; } = default!;

        /// <summary>Shared CapacityLock.</summary>
        internal SemaphoreSlim CapacityLock { get; set; } = default!;

        /// <summary>Shared Captains.</summary>
        internal ICaptainService Captains { get; set; } = default!;

        /// <summary>Shared CompletionRuns.</summary>
        internal CompletionRunTracker CompletionRuns { get; set; } = default!;

        /// <summary>Shared Database.</summary>
        internal DatabaseDriver Database { get; set; } = default!;

        /// <summary>Shared DefinitionOfDone.</summary>
        internal IDefinitionOfDoneGate? DefinitionOfDone { get; set; } = default!;

        /// <summary>Shared Docks.</summary>
        internal IDockService Docks { get; set; } = default!;

        /// <summary>Shared EndpointBreakers.</summary>
        internal EndpointCircuitBreakers EndpointBreakers { get; set; } = default!;

        /// <summary>Shared Git.</summary>
        internal IGitService? Git { get; set; } = default!;

        /// <summary>Shared Header.</summary>
        internal string Header { get; set; } = default!;

        /// <summary>Shared LaunchBackoff.</summary>
        internal MissionLaunchBackoff LaunchBackoff { get; set; } = default!;

        /// <summary>Shared LeftoverCommitted.</summary>
        internal MissionFlagSet LeftoverCommitted { get; set; } = default!;

        /// <summary>Shared LocalCommands.</summary>
        internal IHostCommandExecutor LocalCommands { get; set; } = default!;

        /// <summary>Shared LocalFiles.</summary>
        internal IDockFileSystem LocalFiles { get; set; } = default!;

        /// <summary>Shared Logging.</summary>
        internal LoggingModule Logging { get; set; } = default!;

        /// <summary>Shared Pass.</summary>
        internal AsyncLocal<DispatchPassCache?> Pass { get; set; } = default!;

        /// <summary>Shared PromptTemplates.</summary>
        internal IPromptTemplateService? PromptTemplates { get; set; } = default!;

        /// <summary>Shared Settings.</summary>
        internal ArmadaSettings Settings { get; set; } = default!;

        /// <summary>Shared UsageSelection.</summary>
        internal UsageSelectionBlockerStore UsageSelection { get; set; } = default!;

        /// <summary>Runtime login facts for routing; the default reports no constraint.</summary>
        internal IRuntimeLoginRoutingFacts RuntimeLoginFacts { get; set; } = NoRuntimeLoginRoutingFacts.Instance;

        /// <summary>Estimates and fit results of slices (AG-6.5), read from the stored plan slices.</summary>
        internal Armada.Core.Services.Routing.ISliceFitSource SliceFit { get; set; } = null!;

        internal IRetuneTrialRouter? TrialRouter { get; set; } = null;

        /// <summary>The plan validator's organization checks and the fit check (AG-6.3).</summary>
        internal PlanFitService PlanFit { get; set; } = null!;

        /// <summary>Observed stage speed per captain and employee, shared by routing and the server's speed routes (R17-5.17).</summary>
        internal StageSpeedService StageSpeeds { get; set; } = default!;

        /// <summary>Shared VesselAdmissionLocks.</summary>
        internal VesselAdmissionLockRegistry VesselAdmissionLocks { get; set; } = default!;

        /// <summary>Shared WaitTracker.</summary>
        internal MissionWaitTracker WaitTracker { get; set; } = default!;

        /// <summary>The ArchitectFanOutService.</summary>
        /// <summary>
        /// Scratch workspaces (AG-6.8).
        /// </summary>
        internal ScratchWorkspaceService ScratchWorkspaces { get; set; } = null!;

        /// <summary>Opens lineages and passes them on; its gate says what a freeze holds.</summary>
        internal LineageContext Lineages { get; set; } = default!;

        /// <summary>
        /// Findings, and what each stage owes to them.
        /// </summary>
        internal FindingService Findings { get; set; } = default!;

        /// <summary>
        /// Finishes completions that were cut off.
        /// </summary>
        internal InterruptedCompletions InterruptedCompletions { get; set; } = default!;

        /// <summary>
        /// Goes on with work after the findings of its review were decided.
        /// </summary>
        internal DecidedReviewResumption ReviewResumption { get; set; } = default!;

        /// <summary>
        /// Changes plans that are in progress.
        /// </summary>
        internal PlanAmendmentService PlanAmendments { get; set; } = default!;

        internal ArchitectFanOutService ArchitectFanOutService { get; set; } = null!;

        /// <summary>The BranchDurabilityService.</summary>
        internal BranchDurabilityService BranchDurabilityService { get; set; } = null!;

        /// <summary>The IntegrationBarrierService.</summary>
        internal IntegrationBarrierService IntegrationBarrierService { get; set; } = null!;

        /// <summary>The MissionAdmissionPipeline.</summary>
        internal MissionAdmissionPipeline MissionAdmissionPipeline { get; set; } = null!;

        /// <summary>The MissionCaptainRouter.</summary>
        internal MissionCaptainRouter MissionCaptainRouter { get; set; } = null!;

        /// <summary>The MissionDispatchPass.</summary>
        internal MissionDispatchPass MissionDispatchPass { get; set; } = null!;

        /// <summary>Shared TurnAdmissionPass.</summary>
        internal TurnAdmissionPass TurnAdmissionPass { get; set; } = null!;

        /// <summary>The MissionTierUpService.</summary>
        internal MissionTierUpService MissionTierUpService { get; set; } = null!;

        /// <summary>The MissionFailureCapture.</summary>
        internal MissionFailureCapture MissionFailureCapture { get; set; } = null!;

        /// <summary>The MissionHandoffService.</summary>
        internal MissionHandoffService MissionHandoffService { get; set; } = null!;

        /// <summary>The MissionHierarchyService.</summary>
        internal MissionHierarchyService MissionHierarchyService { get; set; } = null!;

        /// <summary>The MissionInstructionWriter.</summary>
        internal MissionInstructionWriter MissionInstructionWriter { get; set; } = null!;

        /// <summary>The MissionLauncher.</summary>
        internal MissionLauncher MissionLauncher { get; set; } = null!;

        /// <summary>The MissionOutcomeTelemetry.</summary>
        internal MissionOutcomeTelemetry MissionOutcomeTelemetry { get; set; } = null!;

        /// <summary>The MissionOwnershipService.</summary>
        internal MissionOwnershipService MissionOwnershipService { get; set; } = null!;

        /// <summary>The MissionReviewService.</summary>
        internal MissionReviewService MissionReviewService { get; set; } = null!;

        /// <summary>The MissionReworkService.</summary>
        internal MissionReworkService MissionReworkService { get; set; } = null!;

        /// <summary>The MissionScopeGuard.</summary>
        internal MissionScopeGuard MissionScopeGuard { get; set; } = null!;

        /// <summary>The MissionUsageSelector.</summary>
        internal MissionUsageSelector MissionUsageSelector { get; set; } = null!;

        /// <summary>The MissionWaitCoordinator.</summary>
        internal MissionWaitCoordinator MissionWaitCoordinator { get; set; } = null!;

        /// <summary>Runs the stages of remote employees (AG-4.13), or null when none run.</summary>
        internal IRemoteStageRunner? RemoteStages { get; set; } = null;

        /// <summary>The ArchitectSizingService (R17-5.1 to R17-5.4).</summary>
        internal ArchitectSizingService ArchitectSizingService { get; set; } = null!;

        /// <summary>The PromptSizeRecorder (R17-5.6).</summary>
        internal PromptSizeRecorder PromptSizeRecorder { get; set; } = null!;

        /// <summary>The OutputRepairService.</summary>
        internal OutputRepairService OutputRepairService { get; set; } = null!;

        /// <summary>The EmployeePriorityPreviewService.</summary>
        internal EmployeePriorityPreviewService EmployeePriorityPreviewService { get; set; } = null!;

        /// <summary>Checks of results that need no repository (AG-6.13).</summary>
        internal StageOutputCheckRunner StageOutputCheckRunner { get; set; } = null!;

        /// <summary>The StageCheckRunner.</summary>
        internal StageCheckRunner StageCheckRunner { get; set; } = null!;

        /// <summary>The StageCompletionHandler.</summary>
        internal StageCompletionHandler StageCompletionHandler { get; set; } = null!;

        /// <summary>The WorkerEnvelopeService.</summary>
        internal WorkerEnvelopeService WorkerEnvelopeService { get; set; } = null!;
    }
}
