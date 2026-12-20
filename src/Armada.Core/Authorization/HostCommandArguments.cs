namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The arguments of a proposed tool call that say whether it stores or runs a command on a host, read by
    /// <see cref="HostCommandRule.CheckApprovalAsync"/> before a person's approval is used up.
    /// </summary>
    public sealed class HostCommandArguments
    {
        #region Public-Members

        /// <summary>Workflow profile lint command.</summary>
        public string? LintCommand { get; set; } = null;

        /// <summary>Workflow profile build command.</summary>
        public string? BuildCommand { get; set; } = null;

        /// <summary>Workflow profile unit test command.</summary>
        public string? UnitTestCommand { get; set; } = null;

        /// <summary>Workflow profile abbreviated unit test command.</summary>
        public string? AbbreviatedUnitTestCommand { get; set; } = null;

        /// <summary>Workflow profile integration test command.</summary>
        public string? IntegrationTestCommand { get; set; } = null;

        /// <summary>Workflow profile end-to-end test command.</summary>
        public string? E2ETestCommand { get; set; } = null;

        /// <summary>Workflow profile migration command.</summary>
        public string? MigrationCommand { get; set; } = null;

        /// <summary>Workflow profile security scan command.</summary>
        public string? SecurityScanCommand { get; set; } = null;

        /// <summary>Workflow profile performance command.</summary>
        public string? PerformanceCommand { get; set; } = null;

        /// <summary>Workflow profile package command.</summary>
        public string? PackageCommand { get; set; } = null;

        /// <summary>Workflow profile deployment verification command.</summary>
        public string? DeploymentVerificationCommand { get; set; } = null;

        /// <summary>Workflow profile rollback verification command.</summary>
        public string? RollbackVerificationCommand { get; set; } = null;

        /// <summary>Workflow profile publish artifact command.</summary>
        public string? PublishArtifactCommand { get; set; } = null;

        /// <summary>Workflow profile release versioning command.</summary>
        public string? ReleaseVersioningCommand { get; set; } = null;

        /// <summary>Workflow profile changelog generation command.</summary>
        public string? ChangelogGenerationCommand { get; set; } = null;

        /// <summary>Workflow profile environments, each with its commands.</summary>
        public List<WorkflowEnvironmentProfile>? Environments { get; set; } = null;

        /// <summary>Vessel Definition of Done build command.</summary>
        public string? DefinitionOfDoneBuildCommand { get; set; } = null;

        /// <summary>Vessel Definition of Done test command.</summary>
        public string? DefinitionOfDoneTestCommand { get; set; } = null;

        /// <summary>Test command of a vessel or a merge entry.</summary>
        public string? TestCommand { get; set; } = null;

        /// <summary>Vessel audit command.</summary>
        public string? AuditCommand { get; set; } = null;

        /// <summary>Tool server command.</summary>
        public string? Command { get; set; } = null;

        /// <summary>Fleet action command.</summary>
        public string? CommandText { get; set; } = null;

        /// <summary>Fleet action Windows command.</summary>
        public string? CommandWindows { get; set; } = null;

        /// <summary>Fleet action applicability check.</summary>
        public string? ApplicabilityCommand { get; set; } = null;

        /// <summary>Fleet action Windows applicability check.</summary>
        public string? ApplicabilityCommandWindows { get; set; } = null;

        /// <summary>Registry packages, each with its commands.</summary>
        public List<RegistryPackage>? Packages { get; set; } = null;

        /// <summary>Fleet action kind, Command or Mission.</summary>
        public string? Kind { get; set; } = null;

        /// <summary>Saved fleet action to run.</summary>
        public string? ActionId { get; set; } = null;

        /// <summary>Check run to run again.</summary>
        public string? CheckRunId { get; set; } = null;

        /// <summary>Record to change (a workflow profile's id).</summary>
        public string? Id { get; set; } = null;

        /// <summary>Scope of a workflow profile: Global, Fleet or Vessel.</summary>
        public string? Scope { get; set; } = null;

        /// <summary>The one vessel the call is about.</summary>
        public string? VesselId { get; set; } = null;

        /// <summary>The vessels a fleet action runs on.</summary>
        public List<string>? VesselIds { get; set; } = null;

        /// <summary>Tool server to change.</summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>Where a tool server may start: "admiral" and Harbor ids.</summary>
        public List<string>? Hosts { get; set; } = null;

        /// <summary>
        /// Manifest JSON of a battery pack (create_battery_pack, update_battery_pack_manifest), whose commands are stored commands.
        /// </summary>
        public string? ManifestJson { get; set; } = null;

        /// <summary>
        /// Whether the arguments name a command to store: a fleet action's command counts only for an action that runs one.
        /// </summary>
        public bool NamesCommand
        {
            get
            {
                List<string?> named = new List<string?>
                {
                    LintCommand, BuildCommand, UnitTestCommand, AbbreviatedUnitTestCommand, IntegrationTestCommand, E2ETestCommand, MigrationCommand,
                    SecurityScanCommand, PerformanceCommand, PackageCommand, DeploymentVerificationCommand, RollbackVerificationCommand,
                    PublishArtifactCommand, ReleaseVersioningCommand, ChangelogGenerationCommand, DefinitionOfDoneBuildCommand,
                    DefinitionOfDoneTestCommand, TestCommand, AuditCommand, Command, ApplicabilityCommand, ApplicabilityCommandWindows
                };
                if (!IsMission) named.AddRange(new[] { CommandText, CommandWindows });
                foreach (WorkflowEnvironmentProfile e in Environments ?? new List<WorkflowEnvironmentProfile>())
                    named.AddRange(new[] { e.DeployCommand, e.RollbackCommand, e.SmokeTestCommand, e.HealthCheckCommand, e.DeploymentVerificationCommand, e.RollbackVerificationCommand });
                foreach (RegistryPackage p in Packages ?? new List<RegistryPackage>())
                    named.AddRange(new[] { p.PublishCommand, p.InstallCommand, p.WithdrawCommand });
                return named.Any(c => !String.IsNullOrWhiteSpace(c)) || StoredCommands.OfBatteryManifest(ManifestJson).Commands.Count > 0;
            }
        }

        /// <summary>
        /// Whether a fleet action of these arguments is a Mission action, which runs no command of its own.
        /// </summary>
        public bool IsMission
        {
            get { return String.Equals(Kind?.Trim(), nameof(Enums.FleetActionKindEnum.Mission), StringComparison.OrdinalIgnoreCase); }
        }

        #endregion
    }
}
