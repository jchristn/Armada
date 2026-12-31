namespace Armada.Core.Services.Scaffolding
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Runs the scaffolding mission as a Build mission in a scratch workspace (AG-6.8). <see cref="ScratchWorkspaceService"/>
    /// copies the scaffold's directory into that workspace and keeps it on the Admiral, which pushes the result.
    /// </summary>
    public sealed class ScaffoldMissions : IScaffoldMissions
    {
        private readonly DatabaseDriver _Database;
        private readonly IAdmiralService _Admiral;
        private readonly ScratchWorkspaceService _Workspaces;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="admiral">Dispatches the mission.</param>
        /// <param name="workspaces">Scratch workspaces.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ScaffoldMissions(DatabaseDriver database, IAdmiralService admiral, ScratchWorkspaceService workspaces)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Workspaces = workspaces ?? throw new ArgumentNullException(nameof(workspaces));
        }

        /// <inheritdoc />
        public async Task<string> DispatchAsync(AuthContext caller, VesselScaffold scaffold, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(scaffold);
            Mission mission = new Mission("Write the first version of " + scaffold.Account + "/" + scaffold.Name, Describe(scaffold))
            {
                TenantId = scaffold.TenantId,
                UserId = scaffold.UserId,
                RequestedByEmployeeId = scaffold.EmployeeId,
                LineageId = scaffold.LineageId,
                WorkspaceKind = WorkspaceKindEnum.Scratch,
                SkipRoutingCheck = true
            };
            await new StageEmployeeResolver(_Database).AssignDutyAsync(mission, DutyEnum.Build, token).ConfigureAwait(false);

            // The workspace finds its first files through the scaffold's mission, so the mission is named before it can start.
            scaffold.MissionId = mission.Id;
            await _Database.VesselScaffolds.UpdateAsync(scaffold, token).ConfigureAwait(false);
            return (await _Admiral.DispatchMissionAsync(caller, mission, token).ConfigureAwait(false)).Id;
        }

        /// <inheritdoc />
        public async Task<string?> ResultDirectoryAsync(VesselScaffold scaffold, Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(scaffold);
            ArgumentNullException.ThrowIfNull(mission);
            ScratchWorkspace? workspace = await _Workspaces.ReadForMissionAsync(mission.Id, token).ConfigureAwait(false);
            if (workspace == null || workspace.Status != ScratchWorkspaceStatusEnum.Ready || !String.IsNullOrEmpty(workspace.HarborId) || !Directory.Exists(workspace.Path))
                throw new InvalidOperationException("The files that mission " + mission.Id + " wrote are gone, so nothing was created.");
            RemoveInstructions(workspace.Path, scaffold.Directory);
            return workspace.Path;
        }

        // Armada's own files for the mission are not part of the repository. A file of the template that the mission instructions
        // replaced comes back; a file the mission wrote itself stays.
        private static void RemoveInstructions(string path, string? source)
        {
            string contextFiles = Path.Combine(path, ".armada");
            if (Directory.Exists(contextFiles)) Directory.Delete(contextFiles, true);
            foreach (string name in Enum.GetNames<AgentRuntimeEnum>().Select(MissionPromptBuilder.GetInstructionsFileName).Distinct(StringComparer.Ordinal))
            {
                if (!AdmiralRecoveryPhases.RemoveGeneratedInstructionsFile(path, name) || String.IsNullOrEmpty(source)) continue;
                string original = Path.Combine(source, name);
                if (File.Exists(original)) File.Copy(original, Path.Combine(path, name));
            }
        }

        private static string Describe(VesselScaffold scaffold)
        {
            return "Write the first version of the new repository " + scaffold.Account + "/" + scaffold.Name + " in your working directory. "
                + "The directory holds the files it starts from. Do not run git and do not create the repository: Armada commits what you leave in the directory, creates the repository and pushes it when this mission completes."
                + (scaffold.Description == null ? "" : "\n\nWhat it is: " + scaffold.Description) + "\n\n" + scaffold.Instructions;
        }
    }
}
