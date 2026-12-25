namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Seeds built-in employees and pipelines into the database on startup.
    /// </summary>
    public class PipelineSeedService
    {
        #region Private-Members

        private string _Header = "[PipelineSeedService] ";
        private DatabaseDriver _Database;
        private LoggingModule _Logging;

        // The exact descriptions 1.x seeded, by pipeline name. A stored description still equal to one of these was never
        // edited, so seeding replaces it with today's text; any other description is a user's and stays.
        private static readonly Dictionary<string, string> _RetiredSeedDescriptions = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "WorkerOnly", "Single worker stage -- backward compatible default." },
            { "Reviewed", "Worker then Judge review." },
            { "Tested", "Worker then Test Engineer then Judge." },
            { "FullPipeline", "Product Manager then Architect then Worker then Usability Engineer then Test Engineer then Linter then Judge then Recorder." },
            { "Recorded", "Worker then Recorder -- do the work, then distill durable memories from it." }
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        public PipelineSeedService(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Seed the built-in pipelines if they don't already exist.
        /// </summary>
        public async Task SeedAsync(CancellationToken token = default)
        {
            await SeedPipelinesAsync(token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task SeedPipelinesAsync(CancellationToken token)
        {
            await SeedPipelineAsync(
                "WorkerOnly",
                "One Build stage, the default.",
                new List<PipelineStage> { new PipelineStage(1, LegacyPersonaDuties.Worker) },
                token).ConfigureAwait(false);

            await SeedPipelineAsync(
                "Reviewed",
                "Build, then Judge.",
                new List<PipelineStage>
                {
                    new PipelineStage(1, LegacyPersonaDuties.Worker),
                    new PipelineStage(2, LegacyPersonaDuties.Judge) { ReviewDenyAction = ReviewDenyActionEnum.FailPipeline }
                },
                token).ConfigureAwait(false);

            await SeedPipelineAsync(
                "Tested",
                "Build, then Test, then Judge.",
                new List<PipelineStage>
                {
                    new PipelineStage(1, LegacyPersonaDuties.Worker),
                    new PipelineStage(2, LegacyPersonaDuties.TestEngineer),
                    new PipelineStage(3, LegacyPersonaDuties.Judge) { ReviewDenyAction = ReviewDenyActionEnum.FailPipeline }
                },
                token).ConfigureAwait(false);

            await SeedPipelineAsync(
                "FullPipeline",
                "Specify, then Plan, then Build, then Review Usability, then Test, then Lint, then Judge, then Record.",
                new List<PipelineStage>
                {
                    new PipelineStage(1, LegacyPersonaDuties.ProductManager),
                    new PipelineStage(2, LegacyPersonaDuties.Architect),
                    new PipelineStage(3, LegacyPersonaDuties.Worker),
                    new PipelineStage(4, LegacyPersonaDuties.UsabilityEngineer),
                    new PipelineStage(5, LegacyPersonaDuties.TestEngineer),
                    new PipelineStage(6, LegacyPersonaDuties.Linter),
                    new PipelineStage(7, LegacyPersonaDuties.Judge) { ReviewDenyAction = ReviewDenyActionEnum.FailPipeline },
                    new PipelineStage(8, LegacyPersonaDuties.Recorder)
                },
                token).ConfigureAwait(false);

            await SeedPipelineAsync(
                BatteryFixtureService.PipelineName,
                "Fixture battery and Evaluate: one stage whose employee each battery task sets; never counted in production stage outcomes or scorecards.",
                new List<PipelineStage> { new PipelineStage(1, LegacyPersonaDuties.Worker) },
                token).ConfigureAwait(false);

            await SeedPipelineAsync(Armada.Core.Services.Releases.ReleasePipeline.Name, Armada.Core.Services.Releases.ReleasePipeline.Description, Armada.Core.Services.Releases.ReleasePipeline.Stages(), token).ConfigureAwait(false);

            await SeedPipelineAsync(
                "Recorded",
                "Build, then Record: do the work, then distill durable memories from it.",
                new List<PipelineStage>
                {
                    new PipelineStage(1, LegacyPersonaDuties.Worker),
                    new PipelineStage(2, LegacyPersonaDuties.Recorder)
                },
                token).ConfigureAwait(false);
        }

        private async Task SeedPipelineAsync(string name, string description, List<PipelineStage> stages, CancellationToken token)
        {
            Pipeline? existing = await _Database.Pipelines.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (existing != null)
            {
                // 1.x described this one in terms of personas. It is never run by hand, so only the text changes.
                bool oldWords = existing.IsBuiltIn && String.Equals(name, BatteryFixtureService.PipelineName, StringComparison.Ordinal)
                    && !String.Equals(existing.Description, description, StringComparison.Ordinal);
                if (oldWords || ShouldUpgradeBuiltInPipeline(existing, stages))
                {
                    existing.Description = description;
                    existing.Stages = CloneStages(existing.Id, stages);
                    existing.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.Pipelines.UpdateAsync(existing, token).ConfigureAwait(false);
                    _Logging.Debug(_Header + "upgraded built-in pipeline: " + name);
                }
                else if (existing.IsBuiltIn
                    && _RetiredSeedDescriptions.TryGetValue(name, out string? retired)
                    && String.Equals(existing.Description, retired, StringComparison.Ordinal))
                {
                    existing.Description = description;
                    existing.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.Pipelines.UpdateAsync(existing, token).ConfigureAwait(false);
                    _Logging.Debug(_Header + "refreshed the description of built-in pipeline: " + name);
                }
                return;
            }

            Pipeline pipeline = new Pipeline();
            pipeline.TenantId = Constants.DefaultTenantId;
            pipeline.Name = name;
            pipeline.Description = description;
            pipeline.IsBuiltIn = true;
            pipeline.Stages = CloneStages(pipeline.Id, stages);

            await _Database.Pipelines.CreateAsync(pipeline, token).ConfigureAwait(false);
            _Logging.Debug(_Header + "seeded built-in pipeline: " + name);
        }

        private static List<PipelineStage> CloneStages(string pipelineId, IEnumerable<PipelineStage> stages)
        {
            List<PipelineStage> clones = new List<PipelineStage>();
            foreach (PipelineStage stage in stages)
            {
                clones.Add(new PipelineStage(stage.Order, stage.EmployeeName)
                {
                    PipelineId = pipelineId,
                    Duty = stage.Duty,
                    IsOptional = stage.IsOptional,
                    Description = stage.Description,
                    RequiresReview = stage.RequiresReview,
                    ReviewDenyAction = stage.ReviewDenyAction
                });
            }

            return clones;
        }

        private static bool ShouldUpgradeBuiltInPipeline(Pipeline existing, IEnumerable<PipelineStage> desiredStages)
        {
            if (existing == null) throw new ArgumentNullException(nameof(existing));
            if (!existing.IsBuiltIn) return false;
            if (existing.Stages == null || existing.Stages.Count == 0) return false;

            List<string> existingEmployeeOrder = existing.Stages
                .OrderBy(stage => stage.Order)
                .Select(stage => LegacyPersonaDuties.NormalizeName(stage.EmployeeName))
                .ToList();

            List<string> desiredEmployeeOrder = desiredStages
                .OrderBy(stage => stage.Order)
                .Select(stage => LegacyPersonaDuties.NormalizeName(stage.EmployeeName))
                .ToList();

            bool containsLegacyAlias = existing.Stages.Any(stage =>
                DutyResolver.Of(stage) == DutyEnum.Test &&
                !String.Equals(stage.EmployeeName, LegacyPersonaDuties.TestEngineer, StringComparison.Ordinal));

            if (containsLegacyAlias && existingEmployeeOrder.SequenceEqual(desiredEmployeeOrder, StringComparer.Ordinal))
                return true;

            if (String.Equals(existing.Name, "FullPipeline", StringComparison.Ordinal))
            {
                // Upgrade the built-in FullPipeline whenever its stages differ from the seeded definition,
                // so existing installs pick up new stages (e.g. the Recorder appended after Judge).
                return !existingEmployeeOrder.SequenceEqual(desiredEmployeeOrder, StringComparer.Ordinal);
            }

            return false;
        }

        #endregion
    }
}
