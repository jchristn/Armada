namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// The routing a mission resolves to under the 1.6.0 precedence (mission target, voyage assignment for the
    /// mission's employee, stage target, employee priorities, employee default captain, general buckets): the winning
    /// target and its source, and the selection strategy and its source. Produced by
    /// <see cref="Armada.Core.Services.CaptainTargetResolver.Resolve"/>. Not thread safe.
    /// </summary>
    public class CaptainRoutingResolution
    {
        /// <summary>The winning target, or null when employee priorities or the general buckets route the mission.</summary>
        public CaptainTarget? Target { get; set; } = null;

        /// <summary>Where <see cref="Target"/> came from; <see cref="CaptainTargetSourceEnum.Employee"/> for employee priorities or default captain, <see cref="CaptainTargetSourceEnum.Server"/> for general routing.</summary>
        public CaptainTargetSourceEnum TargetSource { get; set; } = CaptainTargetSourceEnum.Server;

        /// <summary>The strategy the usage evaluation ranks by.</summary>
        public CaptainSelectionStrategyEnum Strategy { get; set; } = CaptainSelectionStrategyEnum.FirstAvailable;

        /// <summary>Where <see cref="Strategy"/> came from; <see cref="CaptainTargetSourceEnum.Server"/> when nothing overrides the server setting.</summary>
        public CaptainTargetSourceEnum StrategySource { get; set; } = CaptainTargetSourceEnum.Server;

        /// <summary>Whether a mission, voyage, stage or employee set the strategy (ML-0.9: an explicit strategy ranks by usage in any mode except Disabled).</summary>
        public bool ExplicitStrategy => StrategySource != CaptainTargetSourceEnum.Server;

        /// <summary>
        /// The target that builds the RequestedTarget routing bucket: a Login or Runtime target, or a stage's Captain
        /// target. Null otherwise (a dispatch, voyage or tier-up captain routes through the requested captain, and a
        /// employee default captain through its legacy preference).
        /// </summary>
        public CaptainTarget? BucketTarget => Target != null && (Target.Kind != CaptainTargetKindEnum.Captain || TargetSource == CaptainTargetSourceEnum.Stage) ? Target : null;
    }
}
