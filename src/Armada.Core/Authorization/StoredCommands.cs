namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The commands a record stores that Armada later runs as shell commands on a host, each under a name that stays the same
    /// from one version of the record to the next. Read by <see cref="HostCommandRule"/>, which compares a record before and
    /// after a change (O-26).
    /// </summary>
    public sealed class StoredCommands
    {
        #region Public-Members

        /// <summary>
        /// The commands that are set, by name.
        /// </summary>
        public IReadOnlyDictionary<string, string> Commands
        {
            get { return _Commands; }
        }

        #endregion

        #region Private-Members

        private readonly Dictionary<string, string> _Commands = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        private StoredCommands()
        {
        }

        /// <summary>
        /// The commands of a workflow profile: its build, test, release and verification commands and those of each environment.
        /// </summary>
        /// <param name="profile">Profile.</param>
        /// <returns>The commands.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the profile is null.</exception>
        public static StoredCommands Of(WorkflowProfile profile)
        {
            ArgumentNullException.ThrowIfNull(profile);
            StoredCommands commands = new StoredCommands();
            commands.Add(nameof(profile.LintCommand), profile.LintCommand);
            commands.Add(nameof(profile.BuildCommand), profile.BuildCommand);
            commands.Add(nameof(profile.UnitTestCommand), profile.UnitTestCommand);
            commands.Add(nameof(profile.AbbreviatedUnitTestCommand), profile.AbbreviatedUnitTestCommand);
            commands.Add(nameof(profile.IntegrationTestCommand), profile.IntegrationTestCommand);
            commands.Add(nameof(profile.E2ETestCommand), profile.E2ETestCommand);
            commands.Add(nameof(profile.MigrationCommand), profile.MigrationCommand);
            commands.Add(nameof(profile.SecurityScanCommand), profile.SecurityScanCommand);
            commands.Add(nameof(profile.PerformanceCommand), profile.PerformanceCommand);
            commands.Add(nameof(profile.PackageCommand), profile.PackageCommand);
            commands.Add(nameof(profile.DeploymentVerificationCommand), profile.DeploymentVerificationCommand);
            commands.Add(nameof(profile.RollbackVerificationCommand), profile.RollbackVerificationCommand);
            commands.Add(nameof(profile.PublishArtifactCommand), profile.PublishArtifactCommand);
            commands.Add(nameof(profile.ReleaseVersioningCommand), profile.ReleaseVersioningCommand);
            commands.Add(nameof(profile.ChangelogGenerationCommand), profile.ChangelogGenerationCommand);
            foreach (WorkflowEnvironmentProfile environment in profile.Environments ?? new List<WorkflowEnvironmentProfile>())
            {
                string prefix = "Environments[" + environment.EnvironmentName + "].";
                commands.Add(prefix + nameof(environment.DeployCommand), environment.DeployCommand);
                commands.Add(prefix + nameof(environment.RollbackCommand), environment.RollbackCommand);
                commands.Add(prefix + nameof(environment.SmokeTestCommand), environment.SmokeTestCommand);
                commands.Add(prefix + nameof(environment.HealthCheckCommand), environment.HealthCheckCommand);
                commands.Add(prefix + nameof(environment.DeploymentVerificationCommand), environment.DeploymentVerificationCommand);
                commands.Add(prefix + nameof(environment.RollbackVerificationCommand), environment.RollbackVerificationCommand);
            }

            return commands;
        }

        /// <summary>
        /// The commands of a vessel: its Definition of Done build and test commands and its Test, Lint and Audit overrides.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <returns>The commands.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the vessel is null.</exception>
        public static StoredCommands Of(Vessel vessel)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            StoredCommands commands = new StoredCommands();
            commands.Add(nameof(vessel.DefinitionOfDoneBuildCommand), vessel.DefinitionOfDoneBuildCommand);
            commands.Add(nameof(vessel.DefinitionOfDoneTestCommand), vessel.DefinitionOfDoneTestCommand);
            commands.Add(nameof(vessel.TestCommand), vessel.TestCommand);
            commands.Add(nameof(vessel.LintCommand), vessel.LintCommand);
            commands.Add(nameof(vessel.AuditCommand), vessel.AuditCommand);
            return commands;
        }

        /// <summary>
        /// The commands of a fleet action: the command of a Command action and its applicability check, on each platform. The
        /// command text of a Mission action is no command.
        /// </summary>
        /// <param name="action">Action.</param>
        /// <returns>The commands.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the action is null.</exception>
        public static StoredCommands Of(FleetAction action)
        {
            ArgumentNullException.ThrowIfNull(action);
            StoredCommands commands = new StoredCommands();
            if (action.Kind == FleetActionKindEnum.Command)
            {
                commands.Add(nameof(action.CommandText), action.CommandText);
                commands.Add(nameof(action.CommandWindows), action.CommandWindows);
            }

            commands.Add(nameof(action.ApplicabilityCommand), action.ApplicabilityCommand);
            commands.Add(nameof(action.ApplicabilityCommandWindows), action.ApplicabilityCommandWindows);
            return commands;
        }

        /// <summary>
        /// The command of a tool server that a captain's host starts, with its arguments and the hosts it may start on. A server
        /// reached at an address starts nothing.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <returns>The commands.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the server is null.</exception>
        public static StoredCommands Of(ToolServer server)
        {
            ArgumentNullException.ThrowIfNull(server);
            StoredCommands commands = new StoredCommands();
            if (server.Transport == ToolServerTransportEnum.Stdio && !String.IsNullOrWhiteSpace(server.Command))
                commands.Add(nameof(server.Command), server.Command!.Trim() + "\u001f" + String.Join('\u001f', server.Arguments ?? new List<string>())
                    + "\u001e" + String.Join('\u001f', (server.Hosts ?? new List<string>()).OrderBy(h => h, StringComparer.Ordinal)));
            return commands;
        }

        /// <summary>
        /// The publish, install and withdraw commands of each package of a registry.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <returns>The commands.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the registry is null.</exception>
        public static StoredCommands Of(PackageRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            StoredCommands commands = new StoredCommands();
            foreach (RegistryPackage package in registry.Packages ?? new List<RegistryPackage>())
            {
                string prefix = "Packages[" + package.VesselId + "/" + package.Package + "].";
                commands.Add(prefix + nameof(package.PublishCommand), package.PublishCommand);
                commands.Add(prefix + nameof(package.InstallCommand), package.InstallCommand);
                commands.Add(prefix + nameof(package.WithdrawCommand), package.WithdrawCommand);
            }

            return commands;
        }

        /// <summary>
        /// The commands of a battery pack: each toolchain probe, the stage checks, and the commands of each task's grader. A
        /// command is its program and its arguments.
        /// </summary>
        /// <param name="manifest">Manifest, or null for one that is empty.</param>
        /// <returns>The commands.</returns>
        public static StoredCommands Of(BatteryPackManifest? manifest)
        {
            StoredCommands commands = new StoredCommands();
            if (manifest == null) return commands;
            foreach (BatteryToolchainRequirement tool in manifest.Toolchain.Where(t => t != null))
                commands.Add("Toolchain[" + tool.Name + "]", Line(tool.Executable, tool.Arguments));
            commands.Add("StageChecks.BuildCommand", manifest.StageChecks?.BuildCommand);
            commands.Add("StageChecks.TestCommand", manifest.StageChecks?.TestCommand);
            foreach (BatteryTaskDefinition task in manifest.Tasks.Where(t => t?.Grader != null))
            {
                int index = 0;
                foreach (BatteryCommand command in task.Grader!.Commands)
                {
                    if (command != null) commands.Add("Tasks[" + task.Id + "].Grader.Commands[" + index + "]", Line(command.Executable, command.Arguments));
                    index++;
                }
            }

            return commands;
        }

        /// <summary>
        /// The commands of a battery pack manifest as it is written. A manifest that cannot be read as one is taken as a command
        /// itself, since what it runs cannot be told.
        /// </summary>
        /// <param name="json">Manifest JSON, or null.</param>
        /// <returns>The commands.</returns>
        public static StoredCommands OfBatteryManifest(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return new StoredCommands();
            try
            {
                return Of(BatteryPackLoader.Parse(Encoding.UTF8.GetBytes(json)));
            }
            catch (Exception ex) when (ex is JsonException || ex is NotSupportedException || ex is ArgumentException || ex is InvalidOperationException)
            {
                return Named("Manifest", json);
            }
        }

        /// <summary>
        /// The programs of a leased secret that its host runs: the one that mints the credential (provider LeaseCommand) and the
        /// one that gives it back, each with its arguments.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <returns>The commands.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the secret is null.</exception>
        public static StoredCommands Of(Secret secret)
        {
            ArgumentNullException.ThrowIfNull(secret);
            StoredCommands commands = new StoredCommands();
            if (secret.Provider == SecretProviderEnum.LeaseCommand) commands.Add("Lease.Command", Line(secret.ReferenceKey, secret.Lease?.Arguments));
            if (secret.Lease != null) commands.Add("Lease.RevokeCommand", Line(secret.Lease.RevokeCommand, secret.Lease.RevokeArguments));
            return commands;
        }

        /// <summary>
        /// One command under a name, such as the test command of a merge entry or of the merge queue.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="command">Command, or null.</param>
        /// <returns>The commands.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the name is null or empty.</exception>
        public static StoredCommands Named(string name, string? command)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            StoredCommands commands = new StoredCommands();
            commands.Add(name, command);
            return commands;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The names of the commands that this version sets and that the earlier one did not set to the same text. A command
        /// taken away is not among them: nothing new runs.
        /// </summary>
        /// <param name="before">The earlier version, or null for a new record.</param>
        /// <returns>The names, empty when no command is new.</returns>
        public IReadOnlyList<string> NewSince(StoredCommands? before)
        {
            return _Commands.Where(c => before == null || !before._Commands.TryGetValue(c.Key, out string? was) || !String.Equals(was, c.Value, StringComparison.Ordinal))
                .Select(c => c.Key).OrderBy(k => k, StringComparer.Ordinal).ToList();
        }

        #endregion

        #region Private-Methods

        private static string? Line(string? program, IEnumerable<string>? arguments)
        {
            if (String.IsNullOrWhiteSpace(program)) return null;
            return program.Trim() + "\u001f" + String.Join('\u001f', arguments ?? new List<string>());
        }

        private void Add(string name, string? command)
        {
            if (String.IsNullOrWhiteSpace(command)) return;
            _Commands[name] = command.Trim();
        }

        #endregion
    }
}
