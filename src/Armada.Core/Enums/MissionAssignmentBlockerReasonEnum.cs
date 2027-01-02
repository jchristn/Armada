namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a Pending mission has not been assigned to a captain yet.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum MissionAssignmentBlockerReasonEnum
    {
        /// <summary>
        /// Nothing blocks the mission; it is assigned on the next dispatch cycle (or when a launch policy, such as a
        /// required Harbor connection, allows it).
        /// </summary>
        AwaitingDispatch,

        /// <summary>
        /// The mission has no vessel, or its vessel no longer exists.
        /// </summary>
        VesselMissing,

        /// <summary>
        /// The vessel's configuration prevents docks from being provisioned (LocalPath and WorkingDirectory are the
        /// same directory).
        /// </summary>
        VesselMisconfigured,

        /// <summary>
        /// The mission depends on another mission that has not finished.
        /// </summary>
        DependencyNotFinished,

        /// <summary>
        /// The mission's dependency finished, and the handoff to this pipeline stage is still being prepared.
        /// </summary>
        DependencyHandoffPending,

        /// <summary>
        /// The architect sequenced this mission after the voyage's other implementation missions, which are still running.
        /// </summary>
        WaitingForVoyageWorkers,

        /// <summary>
        /// A broad-scope mission is running on the vessel and holds it exclusively.
        /// </summary>
        VesselBroadScopeMissionActive,

        /// <summary>
        /// This mission is broad scope and waits until the vessel has no active missions.
        /// </summary>
        BroadScopeWaitingForVessel,

        /// <summary>
        /// No captains exist.
        /// </summary>
        NoCaptains,

        /// <summary>
        /// Every captain is busy (working, planning, refining, quarantined, stalled, or stopping).
        /// </summary>
        NoIdleCaptain,

        /// <summary>
        /// Idle captains exist, but none may take this mission's employee or required tier.
        /// </summary>
        NoEligibleCaptain,

        /// <summary>
        /// The captain could not be started (for example its CLI is missing on the host the mission was placed on);
        /// assignment is retried after a backoff.
        /// </summary>
        LaunchFailing,

        /// <summary>
        /// A captain is free, but no host can take the mission's dock yet (for example Require Harbor is on and no
        /// connected Harbor has the capabilities it needs, or every capable Harbor is at capacity).
        /// </summary>
        PlacementWaiting,

        /// <summary>
        /// Another active mission is working on the branch this mission continues (for example, two slices that both
        /// build on one earlier slice). It waits so both do not check out one branch at once; the slices then stack on
        /// the branch in order.
        /// </summary>
        BranchInUse,

        /// <summary>The vessel has no free voyage admission slot.</summary>
        VesselVoyageLimit,

        /// <summary>The voyage has no free running mission slot.</summary>
        VoyageMissionLimit,

        /// <summary>The deployment has no free running mission slot.</summary>
        GlobalMissionLimit,

        /// <summary>Eligible captains have no free mission slots.</summary>
        CaptainConcurrencyLimit,
        /// <summary>All eligible runtime capacity is occupied.</summary>
        RuntimeMissionLimit,
        /// <summary>All eligible inference endpoint capacity is occupied.</summary>
        EndpointMissionLimit,
        /// <summary>An eligible endpoint is disabled, unhealthy or temporarily circuit-broken.</summary>
        EndpointUnavailable,
        /// <summary>The mission's hierarchy parent (its terminal pipeline stage) has not finished.</summary>
        ParentNotFinished,

        /// <summary>
        /// Every captain that may take the mission is bound to a runtime login already running its MaxConcurrentMissions
        /// (ML-2.9). The mission waits for a mission on that login to finish; the login's other captains are held too.
        /// </summary>
        LoginConcurrencyLimit,

        /// <summary>
        /// Every captain that may take the mission is bound to a runtime login whose Harbor is connected but does not
        /// advertise the <c>runtime-logins</c> capability (a Harbor older than 1.6.0). The mission is held at admission
        /// instead of failing at launch; update the Harbor, or bind the captain to a login it can run.
        /// </summary>
        HarborLacksRuntimeLogins,

        /// <summary>
        /// Every captain that may take the mission is bound to a runtime login that is inactive (drained with
        /// <c>POST /api/v1/runtime-logins/{id}/drain</c>, or set inactive). The mission waits until the login is
        /// reactivated, or another login's captain can take it.
        /// </summary>
        LoginInactive,

        /// <summary>
        /// The mission starts a slice of an Architect's plan, and the plan already runs its <c>MaxParallelSlices</c>
        /// slices at once (1.7.0). It starts when one of them finishes.
        /// </summary>
        SliceParallelLimit,

        /// <summary>
        /// The mission starts a slice of an Architect's plan that may not run beside another unfinished slice: they own
        /// overlapping paths, one owns a path the other reads, one names no owned paths, or one depends on the other
        /// (1.7.0). The earlier slice in the plan goes first; this one starts when it finishes.
        /// </summary>
        SliceOverlap,

        /// <summary>
        /// The mission's tenant is Suspended or PendingDeletion, or inactive (2.0.0). It waits until the tenant is
        /// Active again.
        /// </summary>
        TenantSuspended,

        /// <summary>
        /// The mission's tenant already runs its entitlements' MaxConcurrentMissions (2.0.0). It starts when one of the
        /// tenant's missions finishes.
        /// </summary>
        TenantConcurrencyLimit,

        /// <summary>
        /// A freeze holds the mission's employee, lineage, tenant or the server (2.0.0). It starts when the freeze is released.
        /// </summary>
        Frozen,

        /// <summary>
        /// None of the captains that the dispatching employee may use can take the mission (2.0.0). It starts when one of them
        /// can, or when a person restarts it with a captain of their choice.
        /// </summary>
        NoCaptainInAllowedSet,

        /// <summary>
        /// The login of every captain that could run it is signed out, expired, unreachable or gone.
        /// </summary>
        LoginSignedOut,

        /// <summary>
        /// The vendor allowance of every captain that could run it is used up until it resets.
        /// </summary>
        AllowanceExhausted,

        /// <summary>
        /// A blocking finding says that the plan the mission builds from is wrong (2.0.0). It starts when the finding is
        /// answered: the planner changed the plan, or rejected the finding.
        /// </summary>
        AwaitingAmendment,

        /// <summary>
        /// The mission's employee is remote, and its agent cannot be reached, its announcement lapsed, it waits to be accepted,
        /// or its changed Agent Card waits for a person (AG-4.13). It starts when the agent takes work again.
        /// </summary>
        RemoteUnavailable,

        /// <summary>
        /// The employee that dispatched the mission already runs as many voyages and missions as its Dispatch authority allows at
        /// once (AG-6.12). It starts when one of them finishes.
        /// </summary>
        DispatchParallelLimit,

        /// <summary>
        /// Another worktree on the host still has the branch this mission continues: a dock that is in use or not released yet,
        /// or a checkout of a person (2.2.0). Git checks a branch out in one worktree only. It starts when the branch is free.
        /// </summary>
        BranchHeld
    }
}
