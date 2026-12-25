namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The built-in <c>Release</c> pipeline (AG-8.10): the stages of a release that a captain runs. Armada itself builds, tests,
    /// confirms and tags between them, so a release is started as a release and never as a voyage. What a person sets on a stage
    /// (employee, captain target, time limits) applies to every release.
    /// </summary>
    public static class ReleasePipeline
    {
        /// <summary>
        /// Name of the pipeline.
        /// </summary>
        public const string Name = "Release";

        /// <summary>
        /// Its description.
        /// </summary>
        public const string Description = "Prepare, a person approves the version, build and test, an independent Verify, Publish, then Armada confirms, tags and updates dependents. Start it with a release, not with a dispatch.";

        /// <summary>
        /// What a dispatch with this pipeline is told.
        /// </summary>
        public const string DispatchRefusal = "The Release pipeline runs as a release, because a person approves the version and Armada itself builds, confirms and tags. Start one with 'armada release start <vessel>', start_release or POST /api/v1/releases/start.";

        /// <summary>
        /// What a person reads on the review of a release Verify that a Judge blocked.
        /// </summary>
        public const string VerifyReviewAdvice = "Approve if the finding is wrong: Verify ends as passed and the release goes on to Publish. Deny if it is right: the release stops, nothing is published, and you fix the version or the changelog and start a new release, which writes its release notes again.";

        /// <summary>
        /// What a person reads when the Judge of a release Verify failed it. A release is no voyage, so no rework round runs.
        /// </summary>
        public const string VerifyFailedAdvice = "This Judge verified a release, so no rework round runs and nothing was published. If the finding is wrong, retry the release: it builds and verifies again. If it is right, cancel the release, fix what the finding names (a version location, the changelog or what the release notes rest on), land the fix and start a new release.";

        /// <summary>
        /// The stages as they are seeded.
        /// </summary>
        /// <returns>New stages.</returns>
        public static List<PipelineStage> Stages()
        {
            return new List<PipelineStage>
            {
                new PipelineStage(1, Name) { Duty = DutyEnum.Release, RequiresReview = true, Description = "Prepare: what changed since the last tag, the proposed version with the reason, and the notes. A person approves the version, then Armada builds and tests." },
                new PipelineStage(2, LegacyPersonaDuties.Judge) { Duty = DutyEnum.Judge, ReviewDenyAction = ReviewDenyActionEnum.FailPipeline, Description = "Verify: the files, the version locations, the changelog, and nothing secret in the package. By an employee that does not publish." },
                new PipelineStage(3, Name) { Duty = DutyEnum.Release, Description = "Publish: once for each registry, with its key only. Armada then confirms, tags and updates dependents." }
            };
        }

        /// <summary>
        /// Whether a pipeline is this one.
        /// </summary>
        /// <param name="pipeline">Pipeline.</param>
        /// <returns>True for the built-in Release pipeline, not for one of the same name that a person made.</returns>
        public static bool Is(Pipeline? pipeline)
        {
            return pipeline != null && pipeline.IsBuiltIn && String.Equals(pipeline.Name, Name, StringComparison.Ordinal);
        }

        /// <summary>
        /// The pipeline's stage for a step of a release.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="step">Prepare, Verify or Publish.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stage, or null when the step has none or the pipeline is not there.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<PipelineStage?> StageAsync(DatabaseDriver database, ReleaseStageEnum step, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            Pipeline? pipeline = await database.Pipelines.ReadByNameAsync(Name, token).ConfigureAwait(false);
            if (!Is(pipeline)) return null;
            List<PipelineStage> stages = pipeline!.Stages.OrderBy(s => s.Order).ToList();
            switch (step)
            {
                case ReleaseStageEnum.Prepare: return stages.FirstOrDefault(s => DutyResolver.Of(s) == DutyEnum.Release);
                case ReleaseStageEnum.Verify: return stages.FirstOrDefault(s => DutyResolver.Of(s) == DutyEnum.Judge);
                case ReleaseStageEnum.Publish: return stages.LastOrDefault(s => DutyResolver.Of(s) == DutyEnum.Release);
                default: return null;
            }
        }

        /// <summary>
        /// Give a mission what its stage says: who runs it and its time limits.
        /// </summary>
        /// <param name="mission">Mission of the release.</param>
        /// <param name="stage">Its stage, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static void Apply(Mission mission, PipelineStage? stage)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (stage == null) return;
            mission.CaptainTarget = stage.CaptainTarget?.Copy();
            mission.StageFirstResponseTimeoutMs = stage.FirstResponseTimeoutMs;
            mission.StageBudgetMinutes = stage.StageBudgetMinutes;
            mission.StageOverrunAction = stage.OverrunAction;
            mission.ReviewDenyAction = stage.ReviewDenyAction;
        }

        /// <summary>
        /// Whether a mission is the Verify of a release. A release runs in no voyage, so a mission of a voyage never is.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a release names the mission as its Verify.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or mission is null.</exception>
        public static async Task<bool> VerifiesAsync(DatabaseDriver database, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(mission);
            if (!String.IsNullOrEmpty(mission.VoyageId) || DutyResolver.Of(mission) != DutyEnum.Judge) return false;
            ReleaseRun? run = await database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            return run != null && String.Equals(run.VerifyMissionId, mission.Id, StringComparison.Ordinal);
        }

        /// <summary>
        /// The employee that publishes a release nobody was named for: the one the stage names, or the only one of the tenant's
        /// own that holds the Release duty, or the built-in one when the tenant has none of its own.
        /// </summary>
        /// <param name="stage">The Publish stage, or null.</param>
        /// <param name="employees">The tenant's active employees.</param>
        /// <returns>The employee, or null when several could and a person must say which.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees is null.</exception>
        public static Employee? Publisher(PipelineStage? stage, IEnumerable<Employee> employees)
        {
            ArgumentNullException.ThrowIfNull(employees);
            List<Employee> publishers = employees.Where(e => e.Duties.Contains(DutyEnum.Release)).ToList();
            Employee? named = Named(stage, publishers);
            if (named != null) return named;
            List<Employee> own = publishers.Where(e => !e.IsBuiltIn).ToList();
            if (own.Count == 0) own = publishers;
            return own.Count == 1 ? own[0] : null;
        }

        /// <summary>
        /// The employee a stage names, when it is one of those given.
        /// </summary>
        /// <param name="stage">Stage, or null.</param>
        /// <param name="employees">Employees that may do it.</param>
        /// <returns>The employee, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees is null.</exception>
        public static Employee? Named(PipelineStage? stage, IEnumerable<Employee> employees)
        {
            ArgumentNullException.ThrowIfNull(employees);
            if (stage == null) return null;
            return stage.EmployeeId != null ? employees.FirstOrDefault(e => e.Id == stage.EmployeeId) : LegacyPersonaDuties.Find(stage.EmployeeName, employees);
        }
    }
}
