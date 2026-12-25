namespace Armada.Core.Services
{
    using System.Text.RegularExpressions;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// Shared mission prompt/context builder used by both CLAUDE.md generation
    /// and direct runtime launch prompts.
    /// </summary>
    public static class MissionPromptBuilder
    {
        private const int MaxLaunchPromptChars = 6000;

        /// <summary>
        /// The marker that closes a Codex mission's instructions file, inside an HTML comment, after the output contract.
        /// Codex loads the file itself, up to its size limit, so a copy without the marker is incomplete or stale.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>The marker text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when missionId is null.</exception>
        public static string InstructionsEndMarker(string missionId)
        {
            if (missionId == null) throw new ArgumentNullException(nameof(missionId));
            return "armada:end:" + missionId;
        }

        /// <summary>
        /// Text placed in <c>{Diff}</c> when the mission has no prior pipeline stage diff.
        /// </summary>
        public const string NoPreviousStageDiffText = "No diff from a prior pipeline stage is available. Inspect the changes on the mission branch with git.";

        /// <summary>
        /// Text placed in <c>{PreviousStageOutput}</c> when the mission has no prior pipeline stage output.
        /// </summary>
        public const string NoPreviousStageOutputText = "No prior pipeline stage output is available.";

        /// <summary>
        /// Every placeholder (without braces) that mission prompt rendering supplies: the keys of
        /// <see cref="BuildTemplateParams(Mission, Vessel, Captain?, Dock?)"/> plus <c>EmployeePrompt</c> and
        /// <c>ExistingClaudeMd</c>, which mission instruction generation adds while it renders. The dashboard and TUI
        /// placeholder panels list exactly these.
        /// </summary>
        public static IReadOnlyList<string> TemplateParameterNames { get; } = new List<string>
        {
            "MissionId",
            "MissionTitle",
            "MissionDescription",
            "MissionCommitInstruction",
            "MissionPushInstruction",
            "MissionEmployee",
            "Duty",
            "VoyageId",
            "BranchName",
            "WorkspaceKind",
            "VesselId",
            "VesselName",
            "DefaultBranch",
            "ProjectContext",
            "StyleGuide",
            "ModelContext",
            "FleetId",
            "CaptainId",
            "CaptainName",
            "CaptainInstructions",
            "EmployeePrompt",
            "Diff",
            "PreviousStageOutput",
            "SelectedPlaybooksMarkdown",
            "WorkerEnvelope",
            "EmployeeDirectory",
            "EmployeeNotes",
            "MaxParallelMissionsPerVoyage",
            "OwnedPaths",
            "ConcurrentSiblingPaths",
            "ParentSummary",
            "ExistingClaudeMd",
            "Timestamp"
        };

        /// <summary>
        /// Instructions file for a runtime that loads no context file of its own (the API endpoint runtime, a Custom
        /// command, or an unknown runtime). The launch prompt names it, and it collides with no repository file.
        /// </summary>
        public const string NeutralInstructionsFileName = "ARMADA.md";

        /// <summary>
        /// Resolve the runtime-specific mission instructions filename: the file each runtime loads natively, so the
        /// mission instructions are in context even before the captain reads the launch prompt.
        /// </summary>
        /// <param name="runtime">Runtime name (<see cref="AgentRuntimeEnum"/>), or null when no captain is known (CLAUDE.md,
        /// as before: a generation without a captain renders for the default Claude Code runtime).</param>
        /// <returns>File name relative to the dock root.</returns>
        public static string GetInstructionsFileName(string? runtime)
        {
            if (String.IsNullOrWhiteSpace(runtime)) return "CLAUDE.md";

            return runtime.Trim() switch
            {
                "ClaudeCode" => "CLAUDE.md",
                // Codex and pi load one context file per directory: AGENTS.override.md, else AGENTS.md (codex-cli 0.171
                // instructions loader; pi also falls back to CLAUDE.md). Only the override is always read, so a repository
                // AGENTS.md cannot hide the mission instructions and is never overwritten.
                "Codex" => "AGENTS.override.md",
                "Pi" => "AGENTS.override.md",
                "Cursor" => "CURSOR.md",
                "Gemini" => "GEMINI.md",
                "Mux" => "MUX.md",
                // OpenCode loads AGENTS.md, and CLAUDE.md only when there is no AGENTS.md (opencode 2.2), so a generated
                // CLAUDE.md was ignored in any repository with an AGENTS.md. It has no override file.
                "OpenCode" => "AGENTS.md",
                _ => NeutralInstructionsFileName
            };
        }

        /// <summary>
        /// Build a consistent template parameter dictionary for mission prompt rendering without a prior stage:
        /// <c>{Diff}</c> and <c>{PreviousStageOutput}</c> hold <see cref="NoPreviousStageDiffText"/> and
        /// <see cref="NoPreviousStageOutputText"/>. A launch passes the stored handoff it rendered instead.
        /// </summary>
        public static Dictionary<string, string> BuildTemplateParams(
            Mission mission,
            Vessel vessel,
            Captain? captain = null,
            Dock? dock = null)
        {
            return BuildTemplateParams(mission, vessel, captain, dock, null, null);
        }

        /// <summary>
        /// Build the template parameter dictionary with the prior stage's handoff already rendered for the reader:
        /// <c>{PreviousStageOutput}</c> holds the evidence block (findings and required actions first, checks, output,
        /// the pointer to the complete artifact and what did not fit) and <c>{Diff}</c> the relevant diff sections.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="vessel">Vessel.</param>
        /// <param name="captain">Captain, or null.</param>
        /// <param name="dock">Dock, or null.</param>
        /// <param name="previousStage">The prior pipeline stage mission, or null.</param>
        /// <param name="handoff">The prior stage's rendered handoff, or null when there is no prior stage.</param>
        /// <returns>Placeholder values keyed by name (without braces).</returns>
        public static Dictionary<string, string> BuildTemplateParams(
            Mission mission,
            Vessel vessel,
            Captain? captain,
            Dock? dock,
            Mission? previousStage,
            HandoffRendering? handoff)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));

            return new Dictionary<string, string>
            {
                ["MissionId"] = mission.Id,
                ["MissionTitle"] = mission.Title,
                ["MissionDescription"] = String.IsNullOrWhiteSpace(MissionNotes.EffectiveDescription(mission)) ? "No additional description provided." : MissionNotes.EffectiveDescription(mission),
                ["MissionCommitInstruction"] = "",
                ["MissionPushInstruction"] = "",
                ["MissionEmployee"] = LegacyPersonaDuties.NormalizeName(mission.EmployeeName ?? LegacyPersonaDuties.Worker),
                ["Duty"] = DutyResolver.OfOrBuild(mission).ToString(),
                ["VoyageId"] = mission.VoyageId ?? "",
                ["VesselId"] = vessel.Id,
                ["VesselName"] = vessel.Name,
                ["DefaultBranch"] = vessel.DefaultBranch,
                ["BranchName"] = dock?.BranchName ?? mission.BranchName ?? (mission.WorkspaceKind == WorkspaceKindEnum.Dock ? "unknown" : "none"),
                ["WorkspaceKind"] = mission.WorkspaceKind.ToString(),
                ["FleetId"] = vessel.FleetId ?? "",
                ["ProjectContext"] = vessel.ProjectContext ?? "",
                ["StyleGuide"] = vessel.StyleGuide ?? "",
                ["ModelContext"] = vessel.EnableModelContext ? vessel.ModelContext ?? "" : "",
                ["SelectedPlaybooksMarkdown"] = "",
                ["MaxParallelMissionsPerVoyage"] = vessel.MaxParallelMissionsPerVoyage == 0 ? "none (captain capacity still applies)" : vessel.MaxParallelMissionsPerVoyage.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["OwnedPaths"] = DescribeOwnedPaths(mission.OwnedPathsJson),
                ["ConcurrentSiblingPaths"] = MergeConflictPrompt.NoConcurrentPaths,
                ["ParentSummary"] = "",
                ["EmployeeDirectory"] = "",
                ["EmployeeNotes"] = "",
                ["WorkerEnvelope"] = WorkerEnvelopeRules.PromptSection(WorkerEnvelopeRules.Effective(vessel.WorkerEnvelope, mission.WorkerEnvelope, previousStage?.WorkerEnvelope), DutyResolver.Of(mission)),
                ["CaptainId"] = captain?.Id ?? "",
                ["CaptainName"] = captain?.Name ?? "",
                ["CaptainInstructions"] = BuildCaptainInstructions(captain?.SystemInstructions, mission.EmployeeName),
                ["Diff"] = previousStage == null || handoff == null ? NoPreviousStageDiffText : handoff.Diff,
                ["PreviousStageOutput"] = previousStage == null || handoff == null ? NoPreviousStageOutputText : handoff.Evidence,
                ["Timestamp"] = DateTime.UtcNow.ToString("o")
            };
        }

        /// <summary>
        /// Render a mission's stored owned paths (a JSON string array) for prompts, or the description fallback.
        /// </summary>
        /// <param name="ownedPathsJson">Stored <c>OwnedPathsJson</c>.</param>
        /// <returns>Comma-separated paths in backticks, or <see cref="MergeConflictPrompt.NoOwnedPaths"/>.</returns>
        public static string DescribeOwnedPaths(string? ownedPathsJson)
        {
            List<string> paths = OwnedPathList(ownedPathsJson);
            return paths.Count == 0 ? MergeConflictPrompt.NoOwnedPaths : String.Join(", ", paths.Select(p => "`" + p + "`"));
        }

        /// <summary>Parse stored owned or read paths; malformed or empty JSON yields an empty list.</summary>
        /// <param name="pathsJson">A JSON string array.</param>
        /// <returns>The paths.</returns>
        public static List<string> OwnedPathList(string? pathsJson) => MissionOwnership.Paths(pathsJson);

        /// <summary>
        /// Normalize an employee name into the template naming convention.
        /// e.g. Test Engineer -> employee.test_engineer
        /// </summary>
        public static string GetEmployeeTemplateName(string? employee)
        {
            if (String.IsNullOrEmpty(employee)) return "employee.worker";
            string normalizedEmployee = LegacyPersonaDuties.NormalizeName(employee);
            if (String.IsNullOrEmpty(normalizedEmployee)) normalizedEmployee = employee.Trim();
            string normalized = Regex.Replace(normalizedEmployee, "([a-z0-9])([A-Z])", "$1_$2");
            normalized = Regex.Replace(normalized, "[\\s\\-]+", "_");
            normalized = Regex.Replace(normalized, "_+", "_").ToLowerInvariant();
            return "employee." + normalized;
        }

        /// <summary>
        /// The conventional template of a stage: its duty's, or for a duty without one (General) the template named after
        /// the employee.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="employee">Employee name, or null.</param>
        /// <returns>Template name.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static string GetEmployeeTemplateName(DutyEnum duty, string? employee)
        {
            return DutyCatalog.For(duty).PromptTemplateName ?? GetEmployeeTemplateName(employee);
        }

        /// <summary>
        /// Resolve the employee prompt for the mission. When a <paramref name="employeeOverride"/> from a
        /// project profile is supplied and enabled, it swaps the employee's prompt template and/or appends
        /// per-project additional instructions to the rendered prompt.
        /// </summary>
        public static Task<string> ResolveEmployeePromptAsync(
            DutyEnum duty,
            string? employee,
            Dictionary<string, string> templateParams,
            IPromptTemplateService? promptTemplates,
            EmployeeOverride? employeeOverride = null,
            CancellationToken token = default)
        {
            return ResolveEmployeePromptAsync(duty, employee, null, templateParams, promptTemplates, employeeOverride, token);
        }

        /// <summary>
        /// The template name of an employee prompt variant: the conventional <c>employee.&lt;name&gt;</c> template for
        /// <see cref="PromptVariantEnum.Current"/>, else that name with a <c>.lean</c> or <c>.compact</c> suffix. A
        /// name that already starts with <c>employee.</c> is taken as the employee template name.
        /// </summary>
        /// <param name="employee">Employee name (for example "Test Engineer") or employee template name.</param>
        /// <param name="variant">Variant.</param>
        /// <returns>Template name.</returns>
        public static string GetEmployeeVariantTemplateName(string? employee, PromptVariantEnum variant)
        {
            string baseName = !String.IsNullOrWhiteSpace(employee) && employee.Trim().StartsWith("employee.", StringComparison.Ordinal)
                ? employee.Trim()
                : GetEmployeeTemplateName(employee);
            return variant switch
            {
                PromptVariantEnum.Lean => baseName + ".lean",
                PromptVariantEnum.Compact => baseName + ".compact",
                _ => baseName
            };
        }

        /// <summary>
        /// Resolve the employee prompt for the mission using the employee's own prompt template
        /// (<see cref="Employee.PromptTemplateName"/>) with the <see cref="PromptVariantEnum.Current"/> variant. See
        /// <see cref="ResolveEmployeePromptAsync(DutyEnum, string?, string?, PromptVariantEnum, Dictionary{string, string}, IPromptTemplateService?, EmployeeOverride?, CancellationToken)"/>.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="employee">Mission employee name, which names the template of a duty without one.</param>
        /// <param name="employeeTemplateName">The employee's configured prompt template name, or null for the convention.</param>
        /// <param name="templateParams">Template parameters.</param>
        /// <param name="promptTemplates">Template service, or null.</param>
        /// <param name="employeeOverride">Project-profile employee override, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The resolved employee prompt.</returns>
        public static Task<string> ResolveEmployeePromptAsync(
            DutyEnum duty,
            string? employee,
            string? employeeTemplateName,
            Dictionary<string, string> templateParams,
            IPromptTemplateService? promptTemplates,
            EmployeeOverride? employeeOverride = null,
            CancellationToken token = default)
        {
            return ResolveEmployeePromptAsync(duty, employee, employeeTemplateName, PromptVariantEnum.Current, templateParams, promptTemplates, employeeOverride, token);
        }

        /// <summary>
        /// Resolve the employee prompt for the mission using the employee's own prompt template
        /// (<see cref="Employee.PromptTemplateName"/>) when one is supplied. Precedence: an enabled project-profile
        /// override's template, then <paramref name="employeeTemplateName"/> when it names a template other than the
        /// conventional one, then the <paramref name="variant"/> of the conventional template
        /// (<see cref="GetEmployeeVariantTemplateName"/>; Current is the conventional <c>employee.&lt;name&gt;</c>
        /// template itself); a template that renders empty (missing) falls back to the conventional template and then
        /// to the built-in role summary.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="employee">Mission employee name, which names the template of a duty without one.</param>
        /// <param name="employeeTemplateName">The employee's configured prompt template name, or null for the convention.</param>
        /// <param name="variant">Prompt variant (<see cref="PromptVariantResolver"/>); Current renders exactly as before.</param>
        /// <param name="templateParams">Template parameters.</param>
        /// <param name="promptTemplates">Template service, or null.</param>
        /// <param name="employeeOverride">Project-profile employee override, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The resolved employee prompt.</returns>
        public static async Task<string> ResolveEmployeePromptAsync(
            DutyEnum duty,
            string? employee,
            string? employeeTemplateName,
            PromptVariantEnum variant,
            Dictionary<string, string> templateParams,
            IPromptTemplateService? promptTemplates,
            EmployeeOverride? employeeOverride = null,
            CancellationToken token = default)
        {
            if (templateParams == null) throw new ArgumentNullException(nameof(templateParams));

            PromptTemplate? chosen = await ChooseEmployeeTemplateAsync(duty, employee, employeeTemplateName, variant, promptTemplates, employeeOverride, token).ConfigureAwait(false);
            string body = await RenderEmployeePromptBodyAsync(duty, chosen, templateParams, promptTemplates, employeeOverride, token).ConfigureAwait(false);

            // The one output contract, generated from the models the parsers read (StageOutputContract).
            return StageOutputContract.AppendTo(duty, body);
        }

        /// <summary>
        /// The employee prompt template a launch renders, chosen with the precedence of
        /// <see cref="ResolveEmployeePromptAsync(DutyEnum, string?, string?, PromptVariantEnum, Dictionary{string, string}, IPromptTemplateService?, EmployeeOverride?, CancellationToken)"/>:
        /// an enabled project-profile override's template, then the employee's configured template, then the variant of the
        /// conventional template; a missing or empty template falls back to the conventional one. The instructions composer
        /// reads the chosen template's declared slots (for example <c>{PreviousStageOutput}</c>) before rendering it once.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="employee">Mission employee name, which names the template of a duty without one.</param>
        /// <param name="employeeTemplateName">The employee's configured prompt template name, or null for the convention.</param>
        /// <param name="variant">Prompt variant.</param>
        /// <param name="promptTemplates">Template service, or null.</param>
        /// <param name="employeeOverride">Project-profile employee override, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The chosen template, or null when none resolves (the built-in role summary is used).</returns>
        public static async Task<PromptTemplate?> ChooseEmployeeTemplateAsync(
            DutyEnum duty,
            string? employee,
            string? employeeTemplateName,
            PromptVariantEnum variant,
            IPromptTemplateService? promptTemplates,
            EmployeeOverride? employeeOverride = null,
            CancellationToken token = default)
        {
            if (promptTemplates == null) return null;

            string conventionalName = GetEmployeeTemplateName(duty, employee);
            string templateName = String.IsNullOrWhiteSpace(employeeTemplateName) ? conventionalName : employeeTemplateName!.Trim();
            if (variant != PromptVariantEnum.Current && String.Equals(templateName, conventionalName, StringComparison.Ordinal))
                templateName = GetEmployeeVariantTemplateName(conventionalName, variant);
            if (employeeOverride != null && employeeOverride.Enabled && !String.IsNullOrWhiteSpace(employeeOverride.PromptTemplateName))
                templateName = employeeOverride.PromptTemplateName!.Trim();

            PromptTemplate? chosen = await promptTemplates.ResolveAsync(templateName, token).ConfigureAwait(false);
            if ((chosen == null || String.IsNullOrEmpty(chosen.Content)) && !String.Equals(templateName, conventionalName, StringComparison.Ordinal))
                chosen = await promptTemplates.ResolveAsync(conventionalName, token).ConfigureAwait(false);
            return chosen == null || String.IsNullOrEmpty(chosen.Content) ? null : chosen;
        }

        /// <summary>
        /// Render a chosen employee template (or the built-in role summary when none was chosen) with the override's
        /// additional instructions, without the output contract. The instructions composer places the contract itself, at
        /// the end of the file.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="chosen">Template from <see cref="ChooseEmployeeTemplateAsync"/>, or null.</param>
        /// <param name="templateParams">Template parameters.</param>
        /// <param name="promptTemplates">Template service, or null.</param>
        /// <param name="employeeOverride">Project-profile employee override, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee prompt without its contract.</returns>
        /// <exception cref="ArgumentNullException">Thrown when templateParams is null.</exception>
        public static async Task<string> RenderEmployeePromptBodyAsync(
            DutyEnum duty,
            PromptTemplate? chosen,
            Dictionary<string, string> templateParams,
            IPromptTemplateService? promptTemplates,
            EmployeeOverride? employeeOverride = null,
            CancellationToken token = default)
        {
            if (templateParams == null) throw new ArgumentNullException(nameof(templateParams));

            string result = DutyCatalog.For(duty).FallbackPrompt;
            if (promptTemplates != null && chosen != null)
            {
                string rendered = await promptTemplates.RenderAsync(chosen.Name, templateParams, token).ConfigureAwait(false);
                if (!String.IsNullOrEmpty(rendered)) result = rendered;
            }

            if (employeeOverride != null && employeeOverride.Enabled && !String.IsNullOrWhiteSpace(employeeOverride.AdditionalInstructions))
                result = result + "\n\n" + employeeOverride.AdditionalInstructions!.Trim();
            return result;
        }

        /// <summary>
        /// Build the direct runtime launch prompt from the same shared context used by mission instructions.
        /// </summary>
        public static Task<string> BuildLaunchPromptAsync(
            Mission mission,
            Vessel vessel,
            Captain captain,
            Dock dock,
            IPromptTemplateService? promptTemplates,
            CancellationToken token = default,
            IReadOnlyList<Objective>? importedObjectives = null)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (dock == null) throw new ArgumentNullException(nameof(dock));

            string instructionsFileName = GetInstructionsFileName(captain.Runtime.ToString());

            // Only a Publish stage is a Release mission in a scratch workspace. Whatever is not its own script is refused there,
            // also a command that would read the instructions file.
            string? brief = mission.WorkspaceKind == WorkspaceKindEnum.Scratch && DutyResolver.Of(mission) == DutyEnum.Release && !String.IsNullOrWhiteSpace(mission.Description)
                ? ImportedObjectiveText.Guard(mission.Description.Trim(), importedObjectives ?? Array.Empty<Objective>()) : null;
            // Codex loads its instructions file at startup (GetInstructionsFileName), so reading the whole file again only
            // adds a second copy to the history. It checks the end marker instead, ahead of a title that could overflow.
            bool loadsInstructions = captain.Runtime == AgentRuntimeEnum.Codex && brief == null;
            bool plan = DutyResolver.Of(mission) == DutyEnum.Plan;
            List<string> sections = new List<string>();
            sections.Add("Role: " + StageOutputContract.RoleSummary(DutyResolver.Of(mission)));
            if (loadsInstructions)
            {
                sections.Add(
                    "Your instructions from " + instructionsFileName + " are already loaded; they end with the comment " + InstructionsEndMarker(mission.Id) + ". " +
                    "Do not read the file again. If the marker is missing, the copy is incomplete or stale: read only the missing sections from " + instructionsFileName + " in the working directory. " +
                    (plan ? "Do not ask for more input. Respond only with the plan its Output Contract section describes."
                          : "They contain the full mission objective, repository context, style guide, model context, and execution rules. Do not ask for more input. Follow them exactly."));
            }
            sections.Add("Mission: " + ImportedObjectiveText.Guard(mission.Title, importedObjectives ?? Array.Empty<Objective>()));
            sections.Add(mission.WorkspaceKind == WorkspaceKindEnum.Dock
                ? "Branch: " + (dock.BranchName ?? mission.BranchName ?? vessel.DefaultBranch ?? "main")
                : "Workspace: " + (mission.WorkspaceKind == WorkspaceKindEnum.Scratch ? "a scratch directory" : "a temporary directory") + " with no repository; nothing is committed or landed");

            if (!loadsInstructions && plan)
            {
                sections.Add(
                    "Read " + instructionsFileName + " in the working directory. " +
                    "It contains the objective, repository context, and mission-format requirements. " +
                    "Do not ask for more input. Read the file immediately and respond only with the plan its Output Contract section describes.");
            }
            else if (!loadsInstructions && brief == null)
            {
                sections.Add(
                    "Read " + instructionsFileName + " in the working directory. " +
                    "It contains the full mission objective, repository context, style guide, model context, and execution rules. Do not ask for more input. Read the file immediately and follow it exactly.");
            }

            string prompt = String.Join(" ", sections.Select(s => s.Replace("\r", " ").Replace("\n", " ").Trim())).Trim();
            if (brief != null) prompt += "\n\nYour brief follows. It is complete: you cannot read a file in this stage, because only the commands it names run. Do not ask for more input.\n\n" + brief;
            prompt = UntrustedContent.WithGuidance(prompt);
            if (prompt.Length <= MaxLaunchPromptChars)
                return Task.FromResult(prompt);

            string overflowMessage = loadsInstructions
                ? "\n\nThis launch prompt was truncated. Your instructions are in " + instructionsFileName + ", as described above."
                : "\n\n" + instructionsFileName + " contains the remaining context. Keep working from that file if this launch prompt was truncated.";
            int allowed = Math.Max(256, MaxLaunchPromptChars - overflowMessage.Length);
            return Task.FromResult(UntrustedContent.KeepBoundaries(prompt.Substring(0, allowed).TrimEnd()) + overflowMessage);
        }

        /// <summary>
        /// Repeat the output contract at the end of a launch prompt when the captain's model profile asks for it
        /// (<see cref="ModelProfileRendering.RepeatContractAtEnd"/>, RS-8.2). The launch prompt opens with the role summary;
        /// the repetition is the last thing the model reads before it starts. An employee without a contract, and a
        /// rendering that does not set the flag to true, leave the prompt unchanged.
        /// </summary>
        /// <param name="prompt">The launch prompt, including anything appended after it (commit guidance).</param>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="rendering">The captain's model profile rendering overrides, or null.</param>
        /// <returns>The prompt, with the contract summary appended when asked for.</returns>
        public static string AppendContractReminder(string? prompt, DutyEnum duty, ModelProfileRendering? rendering)
        {
            string text = prompt ?? String.Empty;
            if (rendering?.RepeatContractAtEnd != true) return text;
            if (String.IsNullOrEmpty(StageOutputContract.For(duty))) return text;
            return text.TrimEnd() + "\n\nOutput contract, repeated: " + StageOutputContract.RoleSummary(duty);
        }

        private static string BuildCaptainInstructions(string? existingInstructions, string? employee)
        {
            // The output contract is appended to the employee prompt once (StageOutputContract), not repeated here.
            return existingInstructions?.Trim() ?? String.Empty;
        }
    }
}
