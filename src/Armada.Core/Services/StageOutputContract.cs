namespace Armada.Core.Services
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.Json.Serialization.Metadata;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The one source of every stage's output contract: the Worker result, the Test Engineer, Linter, Usability
    /// Engineer and Product Manager reports, the Judge verdict, and the Architect plan. Prompt text, the plan's JSON
    /// example and field table, and the accepted verdict lines are generated here from the C# models and
    /// <see cref="JudgeVerdictEnum"/>, so the prompts and the parsers cannot drift apart. Employee templates carry no
    /// contract; the instructions append <see cref="For"/> once.
    /// </summary>
    public static class StageOutputContract
    {
        #region Public-Members

        /// <summary>
        /// Heading that opens every generated contract. A rendered employee prompt holds exactly one.
        /// </summary>
        public const string Heading = "## Output Contract";

        /// <summary>
        /// Prefix of a result line.
        /// </summary>
        public const string ResultMarker = "[ARMADA:RESULT]";

        /// <summary>
        /// Prefix of a Judge verdict line.
        /// </summary>
        public const string VerdictMarker = "[ARMADA:VERDICT]";

        /// <summary>
        /// The standalone line that ends successful non-Judge work.
        /// </summary>
        public const string ResultCompleteLine = ResultMarker + " COMPLETE";

        /// <summary>
        /// The Architect plan contract version the prompts ask for.
        /// </summary>
        public const int PlanContractVersion = 5;

        /// <summary>
        /// The sentence that ends a Worker-style contract. The rework brief uses it as its closing line.
        /// </summary>
        public const string CompletionSentence = _CompletionLead + " " + ResultCompleteLine;

        /// <summary>
        /// Verdicts a Judge may end with, in the order the prompt lists them (every value except None).
        /// </summary>
        public static IReadOnlyList<JudgeVerdictEnum> AcceptedVerdicts { get; } = Enum.GetValues(typeof(JudgeVerdictEnum))
            .Cast<JudgeVerdictEnum>()
            .Where(v => v != JudgeVerdictEnum.None)
            .ToList();

        /// <summary>
        /// Plan fields the Architect does not write, left out of the example and the field table: <c>workerEnvelope</c>
        /// (set by operators).
        /// </summary>
        public static IReadOnlyList<string> PlanFieldsNotPrompted { get; } = new List<string> { "missions[].workerEnvelope" };

        #endregion

        #region Private-Members

        private const string _OutsideFence = "outside any code block";

        private const string FindingsInstruction = "List each defect under a ## Findings section, one numbered item each: Severity: blocking or non_blocking. File: <path>[:line]. Scenario: <inputs, violated requirement, expected and actual behavior>. Required fix: <correction>.";

        private const string _CompletionLead = "End successful work with this standalone line, " + _OutsideFence + ", followed by a brief plain-text summary:";

        private static readonly Dictionary<string, string> _PlanFieldMeanings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["contractVersion"] = "Always 5.",
            ["requirements"] = "Objective requirement IDs only (for example REQ-1), never \"REQ-1: text\". Keep every ID the objective or Product Manager assigned; otherwise assign one per independent requirement.",
            ["decisions"] = "Atomic resolved rules (compatibility, defaults versus overrides, failure handling). Split compound decisions.",
            ["missions"] = "The slices, in order. A change that fits one slice is one implementation slice and nothing else. With two or more slices, the last one is the integration slice with waitForOtherMissions true.",
            ["missions[].kind"] = "implementation, investigation or integration.",
            ["missions[].acceptanceCriteria"] = "Named checks. Every requirement ID and decision needs one in the slice that implements it.",
            ["missions[].acceptanceCriteria[].id"] = "Unique across the plan, for example AC-1.",
            ["missions[].acceptanceCriteria[].requirementIds"] = "IDs from requirements, matched exactly including case.",
            ["missions[].acceptanceCriteria[].decisionIndexes"] = "1-based plan decisions this check verifies, within the slice's decisionIndexes; [] for a general check.",
            ["missions[].acceptanceCriteria[].scenario"] = "The inputs or situation.",
            ["missions[].acceptanceCriteria[].expected"] = "The observable result.",
            ["missions[].acceptanceCriteria[].verification"] = "The named test or check that proves it.",
            ["missions[].acceptanceCriteria[].negativeCases"] = "Failure inputs and their expected results.",
            ["missions[].acceptanceCriteria[].negativeCasesNotApplicableReason"] = "Only when no negative case applies: why.",
            ["missions[].decisionIndexes"] = "1-based indexes of only the decisions this slice implements; [] if none.",
            ["missions[].validationCommands"] = "Exact commands that validate the slice.",
            ["missions[].title"] = "Short title, under 80 characters.",
            ["missions[].description"] = "Stands alone: Outcome; Components (verified paths, mark new); Approach; Scope exclusions; Invariants; Uncertainties.",
            ["missions[].parent"] = "1-based index of an earlier slice whose code this one needs, or null. A child starts after its parent finishes and branches from its result; siblings run in parallel.",
            ["missions[].ownedPaths"] = "Files or dir/ prefixes this slice may change, relative to the repository root. Required on every implementation slice when the plan has more than one. Slices that can run at the same time never own the same file.",
            ["missions[].readsPaths"] = "Files or dir/ prefixes the slice reads but must not change. A slice never runs beside one that owns a path it reads.",
            ["missions[].branchStrategy"] = "Optional, needs parent: continue or fork.",
            ["missions[].waitForOtherMissions"] = "True only for a slice that waits for every other slice, such as the final integration.",
            ["missions[].duty"] = "Optional. What the slice is: Build (when left out), Test, Lint, ReviewUsability, Judge, Specify, Record, General, Manage, Research, Triage, Operate (build and push images, deploy, run scripts), SecurityReview (find security defects and report them, no fixes) or Document (write and update documentation).",
            ["missions[].employee"] = "Optional. The employee that does the slice, by ID or name, from the employees listed for this plan. It must hold the slice's duty. Left out, the pipeline's employee does it.",
            ["missions[].captainTarget"] = "Optional. The captain the slice runs on: {\"kind\":\"Captain\",\"captainId\":...}, {\"kind\":\"Login\",\"loginId\":...} or {\"kind\":\"Runtime\",\"runtime\":...,\"model\":...}. Leave it out unless the work needs that captain.",
            ["missions[].tier"] = "Optional. Economy, Standard or Premium: the cheapest tier whose envelope fits the estimate.",
            ["missions[].estimate"] = "Optional. {\"files\": files changed, \"steps\": edits, commands and checks, \"contextTokens\": context the slice must read}. The Admiral refuses a slice larger than its employee's envelope before any captain starts.",
            ["missions[].estimate.files"] = "Files the slice changes or adds, 1 to 1000.",
            ["missions[].estimate.steps"] = "Steps the slice takes, 1 to 1000.",
            ["missions[].estimate.contextTokens"] = "Context in tokens the slice must read, 1 to 100000000.",
            ["missions[].verifier"] = "Optional. The employee that verifies the slice, by ID or name. Never the employee that builds it."
        };

        // Example property order: what a reader needs first (title, description) before the checks.
        private static readonly List<string> _ExampleOrder = new List<string>
        {
            "contractVersion", "requirements", "decisions", "missions",
            "title", "description", "kind", "parent", "ownedPaths", "readsPaths", "branchStrategy", "waitForOtherMissions",
            "duty", "employee", "captainTarget", "tier", "estimate", "verifier", "files", "steps", "contextTokens",
            "decisionIndexes", "validationCommands", "acceptanceCriteria",
            "id", "requirementIds", "scenario", "expected", "verification", "negativeCases", "negativeCasesNotApplicableReason"
        };

        private static readonly HashSet<string> _OmitWhenNull = new HashSet<string>(StringComparer.Ordinal)
        {
            "branchStrategy",
            "negativeCasesNotApplicableReason",
            "duty",
            "employee",
            "captainTarget",
            "tier",
            "estimate",
            "verifier",
            "files",
            "steps",
            "contextTokens"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The verdict token a Judge line carries for a verdict, generated from the enum name (NeedsRevision becomes
        /// NEEDS_REVISION).
        /// </summary>
        /// <param name="verdict">Verdict.</param>
        /// <returns>The token.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for <see cref="JudgeVerdictEnum.None"/> or an undefined value.</exception>
        public static string VerdictToken(JudgeVerdictEnum verdict)
        {
            if (verdict == JudgeVerdictEnum.None || !Enum.IsDefined(typeof(JudgeVerdictEnum), verdict))
                throw new ArgumentOutOfRangeException(nameof(verdict));
            string name = verdict.ToString();
            StringBuilder token = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && Char.IsUpper(name[i])) token.Append('_');
                token.Append(Char.ToUpperInvariant(name[i]));
            }
            return token.ToString();
        }

        /// <summary>
        /// The canonical standalone line for a verdict, for example <c>[ARMADA:VERDICT] NEEDS_REVISION</c>.
        /// </summary>
        /// <param name="verdict">Verdict.</param>
        /// <returns>The line.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for <see cref="JudgeVerdictEnum.None"/> or an undefined value.</exception>
        public static string VerdictLine(JudgeVerdictEnum verdict)
        {
            return VerdictMarker + " " + VerdictToken(verdict);
        }

        /// <summary>
        /// The report sections a duty's output must contain before its final line, in order
        /// (<see cref="DutyDefinition.RequiredSections"/>).
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>Section names without the leading hashes.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static IReadOnlyList<string> RequiredSections(DutyEnum duty)
        {
            return DutyCatalog.For(duty).RequiredSections;
        }

        /// <summary>
        /// The required sections that a stage's output does not hold with text below them. A valid submission in the output holds
        /// them all, because the submit tool refuses one that does not. In plain text a section is opened by a line that is its
        /// name, with or without Markdown marks, or its name and a colon, outside any code block, and it ends at the next
        /// required section, at a heading of the same or a higher level, or at the completion line.
        /// </summary>
        /// <param name="output">Stage output.</param>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>Names of the missing or empty sections, in contract order; empty when none is.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static List<string> MissingSections(string? output, DutyEnum duty)
        {
            List<string> missing = RequiredSections(duty).ToList();
            if (missing.Count == 0) return missing;
            if (StageSubmissionText.Read(output, duty) != null) return new List<string>();
            return StageSectionReader.Missing(StageSubmissionText.WithoutBlocks(output), missing);
        }

        /// <summary>
        /// The full output contract for a duty, opening with <see cref="Heading"/>, or an empty string for a duty without
        /// one (Record and General).
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>Contract text.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static string For(DutyEnum duty)
        {
            DutyDefinition definition = DutyCatalog.For(duty);
            switch (definition.OutputContract)
            {
                case StageSubmissionKindEnum.Plan:
                    return ArchitectContract();
                case StageSubmissionKindEnum.Verdict:
                    return JudgeVerdictContract(definition);
                case StageSubmissionKindEnum.Result:
                    return ResultContract(definition);
                case StageSubmissionKindEnum.Report:
                case StageSubmissionKindEnum.Triage:
                case StageSubmissionKindEnum.Release:
                    return Heading + "\n" + SubmitHint(definition.OutputContract.Value) + "\n" + NoCodeContracts.For(definition.OutputContract.Value);
                default:
                    return String.Empty;
            }
        }

        /// <summary>
        /// Append a duty's contract to a rendered employee prompt.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <param name="employeePrompt">Rendered employee prompt.</param>
        /// <returns>The prompt followed by the contract, or the prompt unchanged when the duty has no contract.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static string AppendTo(DutyEnum duty, string? employeePrompt)
        {
            string prompt = employeePrompt ?? String.Empty;
            string contract = For(duty);
            if (String.IsNullOrEmpty(contract)) return prompt;
            if (prompt.Trim().Length == 0) return contract;
            return prompt.TrimEnd('\n', '\r', ' ') + "\n\n" + contract;
        }

        /// <summary>
        /// The one-line role summary for the launch prompt: who the captain is and how its output must end.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>Summary text.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static string RoleSummary(DutyEnum duty)
        {
            DutyDefinition definition = DutyCatalog.For(duty);
            // The role word stays the one prompts were written and measured with, whatever the built-in employee is called now.
            string opening = "You are an Armada " + (definition.PreviousBuiltInEmployeeName ?? NoCodeContracts.RoleName(duty)).ToLowerInvariant() + " agent. ";
            IReadOnlyList<string> sections = definition.RequiredSections;
            switch (definition.OutputContract)
            {
                case StageSubmissionKindEnum.Plan:
                    return opening + "Respond with exactly one fenced " + ArchitectPlanParser.FenceInfo + " JSON block (contractVersion " + PlanContractVersion + "). Do not emit " + ResultMarker + " or " + VerdictMarker + " lines.";
                case StageSubmissionKindEnum.Verdict:
                    return opening + "Use " + SectionList(sections) + " sections, add a ## " + JudgeContract.AffectedCaseSection
                        + " section with a File: or Scenario: line if you block, and end with exactly one standalone verdict line: "
                        + String.Join(", ", AcceptedVerdicts.Select(VerdictLine)) + ".";
                case StageSubmissionKindEnum.Result:
                    return opening + (sections.Count == 0 ? "End" : "Include " + SectionList(sections) + " sections, then end")
                        + " with a standalone " + ResultCompleteLine + " line followed by a brief plain-text summary.";
                case StageSubmissionKindEnum.Report:
                case StageSubmissionKindEnum.Triage:
                case StageSubmissionKindEnum.Release:
                    return opening + NoCodeContracts.Summary(definition.OutputContract.Value);
                default:
                    return "You are an Armada captain executing a mission.";
            }
        }

        /// <summary>
        /// A complete, valid contract v5 plan, serialized from <see cref="ArchitectPlan"/>.
        /// </summary>
        /// <returns>Indented JSON.</returns>
        public static string ArchitectPlanExample()
        {
            ArchitectPlan plan = new ArchitectPlan
            {
                ContractVersion = PlanContractVersion,
                Requirements = new List<string> { "REQ-1" },
                Decisions = new List<string> { "An empty or whitespace name is rejected with status 400 and the message 'name is required'." },
                Missions = new List<ArchitectPlanMission>
                {
                    new ArchitectPlanMission
                    {
                        Title = "Reject empty widget names",
                        Description = "Outcome: creating a widget with an empty name fails with 400. Components: src/widgets/validator (new), src/widgets/routes. Approach: validate before saving. Scope exclusions: renaming. Invariants: valid names still save. Uncertainties: none.",
                        Kind = "implementation",
                        Parent = null,
                        OwnedPaths = new List<string> { "src/widgets/validator", "src/widgets/routes", "tests/widgets/" },
                        ReadsPaths = new List<string> { "src/widgets/model" },
                        WaitForOtherMissions = false,
                        Duty = "Build",
                        Estimate = new SliceEstimate { Files = 3, Steps = 8, ContextTokens = 12000 },
                        DecisionIndexes = new List<int> { 1 },
                        ValidationCommands = new List<string> { "make test-widgets" },
                        AcceptanceCriteria = new List<ArchitectAcceptanceCriterion>
                        {
                            new ArchitectAcceptanceCriterion
                            {
                                Id = "AC-1",
                                RequirementIds = new List<string> { "REQ-1" },
                                DecisionIndexes = new List<int> { 1 },
                                Scenario = "POST a widget whose name is empty",
                                Expected = "400 with 'name is required'; nothing is saved",
                                Verification = "tests/widgets: rejects empty name",
                                NegativeCases = new List<string> { "a whitespace-only name returns 400", "a valid name still returns 201" }
                            }
                        }
                    },
                    new ArchitectPlanMission
                    {
                        Title = "Integrate and document name validation",
                        Description = "Outcome: the change is integrated and documented. Components: CHANGELOG.md. Approach: record the new 400 response. Scope exclusions: code changes. Invariants: none. Uncertainties: none.",
                        Kind = "integration",
                        Parent = null,
                        OwnedPaths = new List<string> { "CHANGELOG.md" },
                        ReadsPaths = new List<string>(),
                        WaitForOtherMissions = true,
                        DecisionIndexes = new List<int>(),
                        ValidationCommands = new List<string> { "make test" },
                        AcceptanceCriteria = new List<ArchitectAcceptanceCriterion>
                        {
                            new ArchitectAcceptanceCriterion
                            {
                                Id = "AC-2",
                                RequirementIds = new List<string> { "REQ-1" },
                                DecisionIndexes = new List<int>(),
                                Scenario = "Run the full test suite after integration",
                                Expected = "All tests pass and the changelog lists the 400 response",
                                Verification = "make test",
                                NegativeCasesNotApplicableReason = "Integration only; the failure paths are covered by AC-1."
                            }
                        }
                    }
                }
            };

            JsonSerializerOptions options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { PromptedFieldsOnly } }
            };
            return JsonSerializer.Serialize(plan, options).Replace("\r\n", "\n");
        }

        /// <summary>
        /// Every plan field the prompt documents, as a JSON path (for example <c>missions[].ownedPaths</c>), read from the
        /// models' <see cref="JsonPropertyNameAttribute"/>s.
        /// </summary>
        /// <returns>Field paths in declaration order.</returns>
        public static IReadOnlyList<string> PlanFieldPaths()
        {
            List<string> paths = new List<string>();
            AddFieldPaths(typeof(ArchitectPlan), String.Empty, paths);
            return paths;
        }

        /// <summary>
        /// What a documented plan field means, for the field table and the <c>armada_submit_plan</c> schema.
        /// </summary>
        /// <param name="path">Field path as <see cref="PlanFieldPaths"/> lists it.</param>
        /// <returns>The meaning, or null for a field the prompt does not document.</returns>
        public static string? PlanFieldMeaning(string path)
        {
            if (String.IsNullOrEmpty(path)) return null;
            return _PlanFieldMeanings.TryGetValue(path, out string? meaning) ? meaning : null;
        }

        /// <summary>
        /// The number of generated contracts in a text (occurrences of <see cref="Heading"/> at the start of a line).
        /// </summary>
        /// <param name="text">Text to scan.</param>
        /// <returns>The count.</returns>
        public static int CountContracts(string? text)
        {
            if (String.IsNullOrEmpty(text)) return 0;
            return text.Replace("\r", String.Empty).Split('\n').Count(line => String.Equals(line.TrimEnd(), Heading, StringComparison.Ordinal));
        }

        #endregion

        #region Private-Methods

        private static string ResultContract(DutyDefinition definition)
        {
            StringBuilder text = new StringBuilder();
            text.Append(Heading).Append('\n');
            text.Append(SubmitHint(StageSubmissionKindEnum.Result)).Append('\n');
            IReadOnlyList<string> sections = definition.RequiredSections;
            if (sections.Count > 0)
            {
                text.Append("Before the final line, include these short sections:\n");
                foreach (string section in sections) text.Append("- ## ").Append(section).Append('\n');
            }
            if (definition.CanReportBlocked)
            {
                text.Append("If you find a defect in product code your role must not change, do not report COMPLETE and do not work around it: add a ## ")
                    .Append(JudgeContract.AffectedCaseSection)
                    .Append(" section with a File: <path>[:line] or Scenario: <inputs and wrong result> line, the violated requirement, expected and actual behavior, and the required correction, then end with this standalone line instead:\n")
                    .Append(VerifierContract.BlockedMarker).Append('\n');
                text.Append(FindingsInstruction).Append('\n');
            }
            text.Append(_CompletionLead).Append('\n');
            text.Append(ResultCompleteLine).Append('\n');
            return text.ToString();
        }

        private static string JudgeVerdictContract(DutyDefinition definition)
        {
            StringBuilder text = new StringBuilder();
            text.Append(Heading).Append('\n');
            text.Append(SubmitHint(StageSubmissionKindEnum.Verdict)).Append('\n');
            text.Append("Use these sections, even when you have no findings:\n");
            foreach (string section in definition.RequiredSections) text.Append("- ## ").Append(section).Append('\n');
            text.Append("A ").Append(VerdictToken(JudgeVerdictEnum.Pass))
                .Append(" must name the checks you ran (for example the build or test command) or at least one file you inspected.\n");
            text.Append("To block (").Append(VerdictToken(JudgeVerdictEnum.Fail)).Append(" or ").Append(VerdictToken(JudgeVerdictEnum.NeedsRevision))
                .Append("), add a ## ").Append(JudgeContract.AffectedCaseSection).Append(" section with a ")
                .Append(JudgeContract.AffectedCaseFileField).Append(": <path>[:line] or ")
                .Append(JudgeContract.AffectedCaseScenarioField).Append(": <inputs and wrong result> line, the violated requirement, expected and actual behavior, and the required correction. Without one you have no grounds to block.\n");
            text.Append(FindingsInstruction).Append('\n');
            text.Append("If an acceptance criterion cannot be satisfied as written (it contradicts another requirement or a dependency's verified behavior), do not request rework: add a ## ")
                .Append(JudgeContract.SpecConflictSection).Append(" section quoting the criterion and the evidence, and use ")
                .Append(VerdictToken(JudgeVerdictEnum.SpecConflict)).Append("; a person decides.\n");
            text.Append("End with exactly one of these standalone lines, ").Append(_OutsideFence).Append(":\n");
            foreach (JudgeVerdictEnum verdict in AcceptedVerdicts) text.Append(VerdictLine(verdict)).Append('\n');
            return text.ToString();
        }

        private static string ArchitectContract()
        {
            StringBuilder text = new StringBuilder();
            text.Append(Heading).Append('\n');
            text.Append(SubmitHint(StageSubmissionKindEnum.Plan)).Append('\n');
            text.Append("Respond with exactly one fenced ").Append(ArchitectPlanParser.FenceInfo).Append(" JSON block, contract version ")
                .Append(PlanContractVersion).Append(". A complete example:\n");
            text.Append("```").Append(ArchitectPlanParser.FenceInfo).Append('\n');
            text.Append(ArchitectPlanExample()).Append('\n');
            text.Append("```\n");
            text.Append("Fields:\n");
            text.Append("| Field | Type | Meaning |\n");
            text.Append("|---|---|---|\n");
            foreach (string path in PlanFieldPaths())
            {
                text.Append("| ").Append(path).Append(" | ").Append(FieldType(path)).Append(" | ").Append(_PlanFieldMeanings[path]).Append(" |\n");
            }
            text.Append("Plans that fail validation are returned to you with the errors before any Worker starts. Do not emit ")
                .Append(ResultMarker).Append(" or ").Append(VerdictMarker).Append(" lines.\n");
            return text.ToString();
        }

        private static string SubmitHint(StageSubmissionKindEnum kind)
        {
            return "If your tools include " + StageSubmissionTools.ToolFor(kind) + ", submit through it: it checks the submission at once and returns any errors to fix, and the accepted submission is your result. Otherwise write the output below.";
        }

        private static string SectionList(IReadOnlyList<string> sections)
        {
            List<string> headed = sections.Select(s => "## " + s).ToList();
            if (headed.Count <= 1) return String.Join(String.Empty, headed);
            return String.Join(", ", headed.Take(headed.Count - 1)) + " and " + headed[headed.Count - 1];
        }

        private static void AddFieldPaths(Type type, string prefix, List<string> paths)
        {
            IEnumerable<PropertyInfo> properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetCustomAttribute<JsonIgnoreAttribute>() == null && p.GetCustomAttribute<JsonPropertyNameAttribute>() != null)
                .OrderBy(p => OrderOf(type, p.GetCustomAttribute<JsonPropertyNameAttribute>()!.Name));
            foreach (PropertyInfo property in properties)
            {
                JsonPropertyNameAttribute jsonName = property.GetCustomAttribute<JsonPropertyNameAttribute>()!;
                string path = prefix + jsonName.Name;
                if (PlanFieldsNotPrompted.Contains(path)) continue;
                paths.Add(path);
                Type? element = ElementType(property.PropertyType);
                if (element != null && element.Namespace == typeof(ArchitectPlan).Namespace)
                    AddFieldPaths(element, path + "[].", paths);
            }
        }

        private static string FieldType(string path)
        {
            Type current = typeof(ArchitectPlan);
            PropertyInfo? found = null;
            foreach (string segment in path.Split('.'))
            {
                string name = segment.EndsWith("[]", StringComparison.Ordinal) ? segment.Substring(0, segment.Length - 2) : segment;
                found = current.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .First(p => String.Equals(p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name, name, StringComparison.Ordinal));
                current = ElementType(found.PropertyType) ?? found.PropertyType;
            }

            Type type = found!.PropertyType;
            Type? item = ElementType(type);
            if (item != null) return item == typeof(string) ? "string list" : item == typeof(int) ? "integer list" : "object list";
            Type core = Nullable.GetUnderlyingType(type) ?? type;
            if (core == typeof(int)) return Nullable.GetUnderlyingType(type) != null && path != "contractVersion" ? "integer or null" : "integer";
            if (core == typeof(bool)) return "boolean";
            if (core.IsClass && core != typeof(string)) return "object or null";
            return "string";
        }

        private static Type? ElementType(Type type)
        {
            if (type == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(type)) return null;
            return type.IsGenericType ? type.GetGenericArguments()[0] : null;
        }

        private static int OrderOf(Type type, string jsonName)
        {
            // A criterion lists its decision indexes right after its requirement IDs.
            if (type == typeof(ArchitectAcceptanceCriterion) && jsonName == "decisionIndexes") jsonName = "requirementIds";
            int order = _ExampleOrder.IndexOf(jsonName);
            return order < 0 ? _ExampleOrder.Count : order;
        }

        private static void PromptedFieldsOnly(JsonTypeInfo info)
        {
            if (info.Kind != JsonTypeInfoKind.Object) return;
            for (int i = info.Properties.Count - 1; i >= 0; i--)
            {
                JsonPropertyInfo property = info.Properties[i];
                bool notPrompted = PlanFieldsNotPrompted.Any(p => p.EndsWith("]." + property.Name, StringComparison.Ordinal) || p == property.Name);
                if (notPrompted && info.Type == typeof(ArchitectPlanMission))
                {
                    info.Properties.RemoveAt(i);
                    continue;
                }
                if (_OmitWhenNull.Contains(property.Name))
                    property.ShouldSerialize = (owner, value) => value != null;
                property.Order = OrderOf(info.Type, property.Name);
            }
        }

        #endregion
    }
}
