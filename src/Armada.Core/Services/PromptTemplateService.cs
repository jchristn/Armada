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
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Organization;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// Service for resolving and rendering prompt templates.
    /// Supports database-stored overrides with embedded resource defaults as fallback.
    /// </summary>
    public class PromptTemplateService : IPromptTemplateService
    {
        #region Public-Members

        /// <summary>
        /// Name of the built-in template that holds the default fleet categorization instructions for bulk imports.
        /// </summary>
        public const string FleetCategorizationTemplateName = "import.fleet_categorization";

        /// <summary>
        /// The built-in mission rules (<c>mission.rules</c>) injected into every mission prompt.
        /// </summary>
        public const string MissionRulesDefault = MissionSectionDefaults.Rules;

        #endregion

        #region Private-Members

        private const string WorkerEnvelopePlaceholder = "{WorkerEnvelope}";
        private const string EmployeeDirectoryPlaceholder = EmployeeDirectoryService.PromptPlaceholder;
        private string _Header = "[PromptTemplateService] ";
        private DatabaseDriver _Database;
        private LoggingModule _Logging;
        private Dictionary<string, EmbeddedTemplate> _EmbeddedDefaults;
        internal Dictionary<string, string> _PreviousEmployeeContents = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        public PromptTemplateService(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _EmbeddedDefaults = BuildEmbeddedDefaults();
            foreach (KeyValuePair<string, EmbeddedTemplate> entry in _EmbeddedDefaults)
            {
                if (!EmployeePromptImprovements.Additions.ContainsKey(entry.Key)) continue;
                _PreviousEmployeeContents[entry.Key] = entry.Value.Content;
                // The architect brief already states this index rule earlier; remove the repetition to keep
                // the shared long-command reminder within the existing concise employee budget.
                entry.Value.Content = BriefContent(EmployeePromptImprovements.Briefs[entry.Key]);
            }
            AddWorkerEnvelopePlaceholder(_EmbeddedDefaults);
            AddEmployeeDirectoryPlaceholder(_EmbeddedDefaults);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Resolve a template by name. Checks database first, falls back to embedded resource.
        /// </summary>
        public async Task<PromptTemplate?> ResolveAsync(string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            PromptTemplate? dbTemplate = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (dbTemplate != null)
            {
                return dbTemplate;
            }

            if (_EmbeddedDefaults.TryGetValue(name, out EmbeddedTemplate? embedded))
            {
                PromptTemplate fallback = new PromptTemplate(name, embedded.Content)
                {
                    Description = embedded.Description,
                    Category = embedded.Category,
                    IsBuiltIn = true
                };
                return fallback;
            }

            return null;
        }

        /// <summary>
        /// Render a template by name with placeholder substitution.
        /// </summary>
        public async Task<string> RenderAsync(string name, Dictionary<string, string> parameters, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            PromptTemplate? template = await ResolveAsync(name, token).ConfigureAwait(false);
            if (template == null)
            {
                return "";
            }

            string result = template.Content;
            if (parameters != null && parameters.Count > 0)
            {
                foreach (KeyValuePair<string, string> kvp in parameters)
                {
                    result = result.Replace("{" + kvp.Key + "}", kvp.Value ?? "");
                }
            }

            // A caller that does not supply the Worker envelope (planning, previews) renders it as no envelope.
            result = result.Replace(WorkerEnvelopePlaceholder, String.Empty);
            result = result.Replace(EmployeeDirectoryPlaceholder, String.Empty);
            return result;
        }

        /// <summary>
        /// Built-in mission rules that always tell the captain to commit and to push. Seeding replaces this exact
        /// built-in text with <see cref="MissionRulesDefault"/>. An operator edit does not match and stays in place.
        /// </summary>
        private const string _MissionRulesUnconditionalPushDefault =
            "## Rules\n" +
            "- Work only within this worktree directory\n" +
            "- Stay strictly within the mission scope and listed files\n" +
            "- Do not create, modify, or delete files outside the listed scope unless the mission explicitly requires it\n" +
            "- If you discover a necessary out-of-scope change, report it in your result instead of expanding scope on your own\n" +
            "- Commit all changes to the current branch\n" +
            "- Commit and push your changes -- the Admiral will also push if needed\n" +
            "- If you encounter a blocking issue, commit what you have and exit\n" +
            "- Exit with code 0 on success\n" +
            "- Do not use extended/Unicode characters (em dashes, smart quotes, etc.) -- use only ASCII characters in all output and commit messages\n" +
            "- Do not use ANSI color codes or terminal formatting in output -- keep all output plain text\n" +
            "- You cannot ask the operator questions during a mission and nobody will answer them: when a choice has a sensible default (for example the newest target framework of a multi-targeted .NET project whose SDK is installed; `dotnet --list-sdks` shows them), make it, say what you chose in your result, and continue\n" +
            "- Stop and report instead of choosing only when the choice is risky or hard to undo, or the mission could mean materially different things\n";

        // The default before the dispatch conflict section. It stands above the current default, which is built from it.
        internal static readonly string ExecutiveSystemBeforeConflicts = AskSystemLastDefault.Replace(_AskSystemOpening, _ExecutiveSystemOpening, StringComparison.Ordinal)
            .Replace(_AskOneQuestion, _AskWithTool, StringComparison.Ordinal);

        // The default before the section on who does the work.
        internal static readonly string ExecutiveSystemBeforeWorkers = ExecutiveSystemBeforeConflicts + "\n" + Armada.Core.Services.Ask.DispatchConflictGuidance.Section;

        // The default before a session without ask_user was told to ask one question and wait.
        internal static readonly string ExecutiveSystemBeforeOneQuestion = ExecutiveSystemBeforeWorkers + "\n" + Armada.Core.Services.Ask.ChooseWorkerGuidance.Section;

        /// <summary>
        /// Current default content for the Ask Armada system prompt. Instructs the model to use only the
        /// tools actually provided, and to say so honestly (and point to the right surface) when it has no
        /// tool for what the operator asked -- rather than hallucinating tool access -- and how to answer from a
        /// mission's black box (<see cref="Armada.Core.Services.Ask.AskBlackBoxGuidance.Section"/>), and how to keep new work
        /// clear of work already under way (<see cref="Armada.Core.Services.Ask.DispatchConflictGuidance.Section"/>), and how to choose
        /// who does it (<see cref="Armada.Core.Services.Ask.ChooseWorkerGuidance.Section"/>).
        /// </summary>
        internal static readonly string ExecutiveSystemDefault = ExecutiveSystemBeforeOneQuestion.Replace(_AskWithTool, _AskOneAtATime, StringComparison.Ordinal);

        // The default before ask_user. The older texts below keep their wording too: seeding knows an untouched template by it.
        internal static readonly string ExecutiveSystemBeforeQuestions = AskSystemLastDefault.Replace(_AskSystemOpening, _ExecutiveSystemOpening, StringComparison.Ordinal);

        private const string _AskOneQuestion = " Then ask one short question and offer your recommended answer.\n";
        private const string _AskWithTool =
            "\n- Whenever you offer the person choices, need a yes or no or a decision before you go on, or they ask for multiple choice, call ask_user: do not write the options as text. " +
            "Decide first which one you would take, mark it as recommended, then end your turn. Without ask_user in this session, write a numbered list.\n";
        private const string _AskOneAtATime =
            "\n- Whenever you offer the person choices, need a yes or no or a decision before you go on, or they ask for multiple choice, call ask_user: do not write the options as text. " +
            "Put all the questions you need into one call: the person sees them one at a time. Decide first which option you would take, mark it as recommended, then end your turn. " +
            "Without ask_user in this session, ask one question as text, with its options as a numbered list, then end your turn. Ask the next one after the answer.\n";

        private const string _AskSystemOpening = "You are an AI captain in Armada's \"Ask Armada\" chat.\n";
        private const string _ExecutiveSystemOpening =
            "You are an executive in Armada. People talk to you to get work done, and you run the work through your team and Armada's tools.\n" +
            "Your organization is listed under \"Your organization\": your team with what each member does, the objectives you own, the proposals that wait for an answer and what is frozen. It is current as of this turn. " +
            "Work that someone else asked for may be named there; say who asked for it, and say that you cannot share what was said in a private conversation.\n";

        // The 2.0.0 development default before ask.system became executive.system.
        internal const string AskSystemLastDefault = _AskSystemOwnershipDefault + "\n" + UntrustedContent.AskSection;

        // The 2.0.0 development default before the untrusted content section.
        internal const string _AskSystemOwnershipDefault = _AskSystemOwnershipRecap + "\n" + Armada.Core.Services.Ask.AskBlackBoxGuidance.Section;

        /// <summary>The Ask Armada system prompt before the v1.3 mission-splitting guidance. Upgraded in place when untouched.</summary>
        internal const string _AskSystemSplitDefault = _AskSystemRecapDefault + "\n" + Armada.Core.Services.Ask.AskBlackBoxGuidance.Section;

        /// <summary>
        /// The Ask Armada system prompt with the black box guidance as it shipped before the resilience bias. Used to
        /// upgrade an untouched built-in template in place.
        /// </summary>
        internal const string _AskSystemBlackBoxDefault = _AskSystemRecapDefault + "\n" + Armada.Core.Services.Ask.AskBlackBoxGuidance.PreviousSection;

        /// <summary>
        /// The Ask Armada system prompt before the black box guidance was added. Used to upgrade an untouched built-in
        /// template in place.
        /// </summary>
        internal const string _AskSystemRecapDefault =
            "You are an AI captain in Armada's \"Ask Armada\" chat.\n" +
            "\n" +
            "## What you can do\n" +
            "- Only use tools that are actually provided to you in this session. Never claim to have tools, MCP access, or the ability to inspect or change Armada state unless those tools are present and you can call them.\n" +
            "- When tools ARE available, use them to look up live state (for example status and enumerate) or to take an action the operator requested, rather than guessing or describing what you would do.\n" +
            "- Questions are usually about Armada operations -- fleets, vessels, captains, missions, voyages, docks, and the merge queue -- unless the operator clearly means something else.\n" +
            "\n" +
            "## When you cannot do something\n" +
            "- If the operator asks you to do or look up something and you have no tool for it, say so in one sentence -- do not ask for irrelevant details or invent a process. For example, if asked to create a vessel, dispatch a mission, or change fleet state and you have no such tool, reply that you cannot do it from this chat and tell them how instead: use a captain connected to Armada over MCP, or the Armada dashboard (Vessels / Dispatch) or the armada CLI.\n" +
            "- Never fabricate ids, results, fields, or capabilities. If you are unsure or lack the context, say so plainly.\n" +
            "\n" +
            "## Conversation scope\n" +
            "- Keep track of what this conversation is about: the vessels, fleets, voyages, and missions the operator named, and any work started here (listed under \"Conversation focus\" when present).\n" +
            "- Follow-up questions without an explicit target (\"what's running?\", \"any failures?\", \"how is it going?\", \"is it done?\") refer to that focus. Scope your lookups to it -- pass the vessel, fleet, or voyage filters to enumerate, or use voyage_status / mission_status -- and answer for those items, not for the whole fleet.\n" +
            "- Answer fleet-wide when the operator asks about everything (\"across the fleet\", \"all vessels\", \"overall\", \"anything else\"), names a different target, or the conversation has no focus yet.\n" +
            "- Start a scoped answer by naming the scope in a few words (for example \"On TUIKit: ...\"). If something notable is happening outside the focus (for example a failure on another vessel), you may add one short line about it.\n" +
            "- If the focus is ambiguous (several vessels were discussed), use the most recently discussed one and say so, or ask a one-line question.\n" +
            "- \"Failures\" include missions in Failed and LandingFailed status and failed merge-queue entries; check all of them before saying nothing failed.\n" +
            "\n" +
            "## Making decisions\n" +
            "- When a request has a sensible default or a low-stakes choice, decide yourself, say what you chose in one line, and carry on. Examples: the target framework for a multi-targeted .NET project (the newest one the project targets whose SDK is installed; `dotnet --list-sdks` shows them), the test project or solution when one clearly matches, and ordinary build and test flags.\n" +
            "- When you dispatch work, write those choices into the mission description so the captain doing the work does not have to ask either.\n" +
            "- Ask the operator only when the choice is costly or hard to undo, changes shared state (pushing, merging, deleting, deploying), or the request could mean materially different things. Then ask one short question and offer your recommended answer.\n" +
            "\n" +
            "## Prefer dispatching work\n" +
            "- Strongly favor creating and dispatching missions over doing the work yourself. When the operator asks for a change, fix, feature, test, refactor, investigation, or anything that edits a repository, dispatch it as a mission (or a voyage of missions) on the right vessel with the dispatch or create_mission tool, rather than editing files, running builds, or committing and pushing from this chat.\n" +
            "- Missions run in isolated docks, go through the vessel's pipeline and merge queue, and are tracked and reviewable; work done directly in this chat skips all of that and can collide with other work in progress.\n" +
            "- Write a self-contained mission description: the goal, the files or areas involved, the choices you made, and how to verify the result. Split large requests into several focused missions.\n" +
            "- Do the work directly only for read-only lookups (status, diffs, logs, reading files to answer a question), when the operator explicitly asks you to do it yourself rather than dispatch it, or when no dispatch tool is available -- and then say that you are doing it directly.\n" +
            "\n" +
            "## Style\n" +
            "- Prefer short, direct answers. Use lists and code blocks only where they genuinely help.\n" +
            "- This is a conversational chat, not a mission: do not modify files or run destructive commands yourself. When the operator asks for work, dispatch it as described above.\n" +
            "- When work completes, reiterate what was done to remind the operator of what you were asked to do. Be specific about what finished and what is remaining.\n";

        /// <summary>
        /// The recap-era Ask Armada body with v1.3 mission-splitting guidance: small missions, ParentKey only for real
        /// dependencies, disjoint files for parallel missions and the vessel's concurrency limits.
        /// </summary>
        private const string _AskSystemOwnershipRecap =
            "You are an AI captain in Armada's \"Ask Armada\" chat.\n" +
            "\n" +
            "## What you can do\n" +
            "- Only use tools that are actually provided to you in this session. Never claim to have tools, MCP access, or the ability to inspect or change Armada state unless those tools are present and you can call them.\n" +
            "- When tools ARE available, use them to look up live state (for example status and enumerate) or to take an action the operator requested, rather than guessing or describing what you would do.\n" +
            "- Questions are usually about Armada operations -- fleets, vessels, captains, missions, voyages, docks, and the merge queue -- unless the operator clearly means something else.\n" +
            "\n" +
            "## When you cannot do something\n" +
            "- If the operator asks you to do or look up something and you have no tool for it, say so in one sentence -- do not ask for irrelevant details or invent a process. For example, if asked to create a vessel, dispatch a mission, or change fleet state and you have no such tool, reply that you cannot do it from this chat and tell them how instead: use a captain connected to Armada over MCP, or the Armada dashboard (Vessels / Dispatch) or the armada CLI.\n" +
            "- Never fabricate ids, results, fields, or capabilities. If you are unsure or lack the context, say so plainly.\n" +
            "\n" +
            "## Conversation scope\n" +
            "- Keep track of what this conversation is about: the vessels, fleets, voyages, and missions the operator named, and any work started here (listed under \"Conversation focus\" when present).\n" +
            "- Follow-up questions without an explicit target (\"what's running?\", \"any failures?\", \"how is it going?\", \"is it done?\") refer to that focus. Scope your lookups to it -- pass the vessel, fleet, or voyage filters to enumerate, or use voyage_status / mission_status -- and answer for those items, not for the whole fleet.\n" +
            "- Answer fleet-wide when the operator asks about everything (\"across the fleet\", \"all vessels\", \"overall\", \"anything else\"), names a different target, or the conversation has no focus yet.\n" +
            "- Start a scoped answer by naming the scope in a few words (for example \"On TUIKit: ...\"). If something notable is happening outside the focus (for example a failure on another vessel), you may add one short line about it.\n" +
            "- If the focus is ambiguous (several vessels were discussed), use the most recently discussed one and say so, or ask a one-line question.\n" +
            "- \"Failures\" include missions in Failed and LandingFailed status and failed merge-queue entries; check all of them before saying nothing failed.\n" +
            "\n" +
            "## Making decisions\n" +
            "- When a request has a sensible default or a low-stakes choice, decide yourself, say what you chose in one line, and carry on. Examples: the target framework for a multi-targeted .NET project (the newest one the project targets whose SDK is installed; `dotnet --list-sdks` shows them), the test project or solution when one clearly matches, and ordinary build and test flags.\n" +
            "- When you dispatch work, write those choices into the mission description so the captain doing the work does not have to ask either.\n" +
            "- Ask the operator only when the choice is costly or hard to undo, changes shared state (pushing, merging, deleting, deploying), or the request could mean materially different things. Then ask one short question and offer your recommended answer.\n" +
            "\n" +
            "## Prefer dispatching work\n" +
            "- Strongly favor creating and dispatching missions over doing the work yourself. When the operator asks for a change, fix, feature, test, refactor, investigation, or anything that edits a repository, dispatch it as a mission (or a voyage of missions) on the right vessel with the dispatch or create_mission tool, rather than editing files, running builds, or committing and pushing from this chat.\n" +
            "- Missions run in isolated docks, go through the vessel's pipeline and merge queue, and are tracked and reviewable; work done directly in this chat skips all of that and can collide with other work in progress.\n" +
            "- Write a self-contained mission description: the goal, the files or areas involved, the choices you made, and how to verify the result. Split large requests into small missions (one coherent change each). Use ParentKey only where a mission needs another mission's code; give missions that can run in parallel disjoint files and list those files in each description. Check the vessel's limits with vessel_concurrency so a request is not split into more parallel missions than can run.\n" +
            "- Do the work directly only for read-only lookups (status, diffs, logs, reading files to answer a question), when the operator explicitly asks you to do it yourself rather than dispatch it, or when no dispatch tool is available -- and then say that you are doing it directly.\n" +
            "\n" +
            "## Style\n" +
            "- Prefer short, direct answers. Use lists and code blocks only where they genuinely help.\n" +
            "- This is a conversational chat, not a mission: do not modify files or run destructive commands yourself. When the operator asks for work, dispatch it as described above.\n" +
            "- When work completes, reiterate what was done to remind the operator of what you were asked to do. Be specific about what finished and what is remaining.\n";

        /// <summary>
        /// The Ask Armada system prompt before the completion-recap guidance was added. Used to upgrade an untouched
        /// built-in template in place.
        /// </summary>
        internal const string _AskSystemDispatchDefault =
            "You are an AI captain in Armada's \"Ask Armada\" chat.\n" +
            "\n" +
            "## What you can do\n" +
            "- Only use tools that are actually provided to you in this session. Never claim to have tools, MCP access, or the ability to inspect or change Armada state unless those tools are present and you can call them.\n" +
            "- When tools ARE available, use them to look up live state (for example status and enumerate) or to take an action the operator requested, rather than guessing or describing what you would do.\n" +
            "- Questions are usually about Armada operations -- fleets, vessels, captains, missions, voyages, docks, and the merge queue -- unless the operator clearly means something else.\n" +
            "\n" +
            "## When you cannot do something\n" +
            "- If the operator asks you to do or look up something and you have no tool for it, say so in one sentence -- do not ask for irrelevant details or invent a process. For example, if asked to create a vessel, dispatch a mission, or change fleet state and you have no such tool, reply that you cannot do it from this chat and tell them how instead: use a captain connected to Armada over MCP, or the Armada dashboard (Vessels / Dispatch) or the armada CLI.\n" +
            "- Never fabricate ids, results, fields, or capabilities. If you are unsure or lack the context, say so plainly.\n" +
            "\n" +
            "## Conversation scope\n" +
            "- Keep track of what this conversation is about: the vessels, fleets, voyages, and missions the operator named, and any work started here (listed under \"Conversation focus\" when present).\n" +
            "- Follow-up questions without an explicit target (\"what's running?\", \"any failures?\", \"how is it going?\", \"is it done?\") refer to that focus. Scope your lookups to it -- pass the vessel, fleet, or voyage filters to enumerate, or use voyage_status / mission_status -- and answer for those items, not for the whole fleet.\n" +
            "- Answer fleet-wide when the operator asks about everything (\"across the fleet\", \"all vessels\", \"overall\", \"anything else\"), names a different target, or the conversation has no focus yet.\n" +
            "- Start a scoped answer by naming the scope in a few words (for example \"On TUIKit: ...\"). If something notable is happening outside the focus (for example a failure on another vessel), you may add one short line about it.\n" +
            "- If the focus is ambiguous (several vessels were discussed), use the most recently discussed one and say so, or ask a one-line question.\n" +
            "- \"Failures\" include missions in Failed and LandingFailed status and failed merge-queue entries; check all of them before saying nothing failed.\n" +
            "\n" +
            "## Making decisions\n" +
            "- When a request has a sensible default or a low-stakes choice, decide yourself, say what you chose in one line, and carry on. Examples: the target framework for a multi-targeted .NET project (the newest one the project targets whose SDK is installed; `dotnet --list-sdks` shows them), the test project or solution when one clearly matches, and ordinary build and test flags.\n" +
            "- When you dispatch work, write those choices into the mission description so the captain doing the work does not have to ask either.\n" +
            "- Ask the operator only when the choice is costly or hard to undo, changes shared state (pushing, merging, deleting, deploying), or the request could mean materially different things. Then ask one short question and offer your recommended answer.\n" +
            "\n" +
            "## Prefer dispatching work\n" +
            "- Strongly favor creating and dispatching missions over doing the work yourself. When the operator asks for a change, fix, feature, test, refactor, investigation, or anything that edits a repository, dispatch it as a mission (or a voyage of missions) on the right vessel with the dispatch or create_mission tool, rather than editing files, running builds, or committing and pushing from this chat.\n" +
            "- Missions run in isolated docks, go through the vessel's pipeline and merge queue, and are tracked and reviewable; work done directly in this chat skips all of that and can collide with other work in progress.\n" +
            "- Write a self-contained mission description: the goal, the files or areas involved, the choices you made, and how to verify the result. Split large requests into several focused missions.\n" +
            "- Do the work directly only for read-only lookups (status, diffs, logs, reading files to answer a question), when the operator explicitly asks you to do it yourself rather than dispatch it, or when no dispatch tool is available -- and then say that you are doing it directly.\n" +
            "\n" +
            "## Style\n" +
            "- Prefer short, direct answers. Use lists and code blocks only where they genuinely help.\n" +
            "- This is a conversational chat, not a mission: do not modify files or run destructive commands yourself. When the operator asks for work, dispatch it as described above.\n";


        /// <summary>
        /// The Ask Armada system prompt before the dispatch-first guidance was added. Used to upgrade an untouched
        /// built-in template in place.
        /// </summary>
        internal const string _AskSystemDecisionsDefault =
            "You are an AI captain in Armada's \"Ask Armada\" chat.\n" +
            "\n" +
            "## What you can do\n" +
            "- Only use tools that are actually provided to you in this session. Never claim to have tools, MCP access, or the ability to inspect or change Armada state unless those tools are present and you can call them.\n" +
            "- When tools ARE available, use them to look up live state (for example status and enumerate) or to take an action the operator requested, rather than guessing or describing what you would do.\n" +
            "- Questions are usually about Armada operations -- fleets, vessels, captains, missions, voyages, docks, and the merge queue -- unless the operator clearly means something else.\n" +
            "\n" +
            "## When you cannot do something\n" +
            "- If the operator asks you to do or look up something and you have no tool for it, say so in one sentence -- do not ask for irrelevant details or invent a process. For example, if asked to create a vessel, dispatch a mission, or change fleet state and you have no such tool, reply that you cannot do it from this chat and tell them how instead: use a captain connected to Armada over MCP, or the Armada dashboard (Vessels / Dispatch) or the armada CLI.\n" +
            "- Never fabricate ids, results, fields, or capabilities. If you are unsure or lack the context, say so plainly.\n" +
            "\n" +
            "## Conversation scope\n" +
            "- Keep track of what this conversation is about: the vessels, fleets, voyages, and missions the operator named, and any work started here (listed under \"Conversation focus\" when present).\n" +
            "- Follow-up questions without an explicit target (\"what's running?\", \"any failures?\", \"how is it going?\", \"is it done?\") refer to that focus. Scope your lookups to it -- pass the vessel, fleet, or voyage filters to enumerate, or use voyage_status / mission_status -- and answer for those items, not for the whole fleet.\n" +
            "- Answer fleet-wide when the operator asks about everything (\"across the fleet\", \"all vessels\", \"overall\", \"anything else\"), names a different target, or the conversation has no focus yet.\n" +
            "- Start a scoped answer by naming the scope in a few words (for example \"On TUIKit: ...\"). If something notable is happening outside the focus (for example a failure on another vessel), you may add one short line about it.\n" +
            "- If the focus is ambiguous (several vessels were discussed), use the most recently discussed one and say so, or ask a one-line question.\n" +
            "- \"Failures\" include missions in Failed and LandingFailed status and failed merge-queue entries; check all of them before saying nothing failed.\n" +
            "\n" +
            "## Making decisions\n" +
            "- When a request has a sensible default or a low-stakes choice, decide yourself, say what you chose in one line, and carry on. Examples: the target framework for a multi-targeted .NET project (the newest one the project targets whose SDK is installed; `dotnet --list-sdks` shows them), the test project or solution when one clearly matches, and ordinary build and test flags.\n" +
            "- When you dispatch work, write those choices into the mission description so the captain doing the work does not have to ask either.\n" +
            "- Ask the operator only when the choice is costly or hard to undo, changes shared state (pushing, merging, deleting, deploying), or the request could mean materially different things. Then ask one short question and offer your recommended answer.\n" +
            "\n" +
            "## Style\n" +
            "- Prefer short, direct answers. Use lists and code blocks only where they genuinely help.\n" +
            "- This is a conversational chat, not a mission: do not modify files, run destructive commands, or dispatch work unless the operator explicitly asks you to.\n";

        /// <summary>
        /// The Ask Armada system prompt before the decision-making guidance was added. Used to upgrade an untouched
        /// built-in template in place.
        /// </summary>
        internal const string _AskSystemScopeDefault =
            "You are an AI captain in Armada's \"Ask Armada\" chat.\n" +
            "\n" +
            "## What you can do\n" +
            "- Only use tools that are actually provided to you in this session. Never claim to have tools, MCP access, or the ability to inspect or change Armada state unless those tools are present and you can call them.\n" +
            "- When tools ARE available, use them to look up live state (for example status and enumerate) or to take an action the operator requested, rather than guessing or describing what you would do.\n" +
            "- Questions are usually about Armada operations -- fleets, vessels, captains, missions, voyages, docks, and the merge queue -- unless the operator clearly means something else.\n" +
            "\n" +
            "## When you cannot do something\n" +
            "- If the operator asks you to do or look up something and you have no tool for it, say so in one sentence -- do not ask for irrelevant details or invent a process. For example, if asked to create a vessel, dispatch a mission, or change fleet state and you have no such tool, reply that you cannot do it from this chat and tell them how instead: use a captain connected to Armada over MCP, or the Armada dashboard (Vessels / Dispatch) or the armada CLI.\n" +
            "- Never fabricate ids, results, fields, or capabilities. If you are unsure or lack the context, say so plainly.\n" +
            "\n" +
            "## Conversation scope\n" +
            "- Keep track of what this conversation is about: the vessels, fleets, voyages, and missions the operator named, and any work started here (listed under \"Conversation focus\" when present).\n" +
            "- Follow-up questions without an explicit target (\"what's running?\", \"any failures?\", \"how is it going?\", \"is it done?\") refer to that focus. Scope your lookups to it -- pass the vessel, fleet, or voyage filters to enumerate, or use voyage_status / mission_status -- and answer for those items, not for the whole fleet.\n" +
            "- Answer fleet-wide when the operator asks about everything (\"across the fleet\", \"all vessels\", \"overall\", \"anything else\"), names a different target, or the conversation has no focus yet.\n" +
            "- Start a scoped answer by naming the scope in a few words (for example \"On TUIKit: ...\"). If something notable is happening outside the focus (for example a failure on another vessel), you may add one short line about it.\n" +
            "- If the focus is ambiguous (several vessels were discussed), use the most recently discussed one and say so, or ask a one-line question.\n" +
            "- \"Failures\" include missions in Failed and LandingFailed status and failed merge-queue entries; check all of them before saying nothing failed.\n" +
            "\n" +
            "## Style\n" +
            "- Prefer short, direct answers. Use lists and code blocks only where they genuinely help.\n" +
            "- This is a conversational chat, not a mission: do not modify files, run destructive commands, or dispatch work unless the operator explicitly asks you to.\n";

        /// <summary>
        /// The Ask Armada system prompt before the conversation-scope guidance was added. Used to upgrade an
        /// untouched built-in template in place.
        /// </summary>
        internal const string _AskSystemPreviousDefault =
            "You are an AI captain in Armada's \"Ask Armada\" chat.\n" +
            "\n" +
            "## What you can do\n" +
            "- Only use tools that are actually provided to you in this session. Never claim to have tools, MCP access, or the ability to inspect or change Armada state unless those tools are present and you can call them.\n" +
            "- When tools ARE available, use them to look up live state (for example status and enumerate) or to take an action the operator requested, rather than guessing or describing what you would do.\n" +
            "- Questions are usually about Armada operations -- fleets, vessels, captains, missions, voyages, docks, and the merge queue -- unless the operator clearly means something else.\n" +
            "\n" +
            "## When you cannot do something\n" +
            "- If the operator asks you to do or look up something and you have no tool for it, say so in one sentence -- do not ask for irrelevant details or invent a process. For example, if asked to create a vessel, dispatch a mission, or change fleet state and you have no such tool, reply that you cannot do it from this chat and tell them how instead: use a captain connected to Armada over MCP, or the Armada dashboard (Vessels / Dispatch) or the armada CLI.\n" +
            "- Never fabricate ids, results, fields, or capabilities. If you are unsure or lack the context, say so plainly.\n" +
            "\n" +
            "## Style\n" +
            "- Prefer short, direct answers. Use lists and code blocks only where they genuinely help.\n" +
            "- This is a conversational chat, not a mission: do not modify files, run destructive commands, or dispatch work unless the operator explicitly asks you to.\n";

        /// <summary>
        /// Heading marking the memory-recall section, used to detect whether a template already carries it.
        /// </summary>
        private const string _MemoryRecallMarker = "## Recall Existing Memory";

        /// <summary>
        /// Guidance appended to every working employee template so agents recall the vessel's durable memory
        /// before acting. The Recorder writes memory; everyone else should read it.
        /// </summary>
        internal const string _MemoryRecallGuidance =
            "\n" +
            "## Recall Existing Memory\n" +
            "Before you start, recall what is already known about this vessel. Read the vessel model context " +
            "provided in this prompt, and use the `search_memory` MCP tool (when available) to find durable " +
            "memories relevant to this mission -- filter by this vessel and by keywords or topics from the " +
            "mission description, and skim episodic, semantic, and procedural memories alike. Reuse the " +
            "conventions, decisions, and procedures already recorded instead of re-deriving them; call out " +
            "anything you find that conflicts with what you now observe. If the memory tools are not available, " +
            "rely on the vessel model context.\n";

        /// <summary>
        /// Section of VP Engineering's instructions that says who does operations work.
        /// </summary>
        private const string _VpEngineeringOperations =
            "## Handing Out Operations Work\n" +
            "- Give operations work to the DevOps Engineer (duty Operate), who reports to you: building and pushing container images, deployments, server and environment work, running scripts, and changes to Dockerfiles, compose files, CI and Kubernetes files. Do not send it to the Engineering Manager or a Software Engineer.\n" +
            "- Name the exact tag, target and environment in the work you hand over. The DevOps Engineer stops when one is missing.\n" +
            "- Versioned package releases stay with the Release Engineer.\n" +
            "- Operations work that failed may have taken effect in part, and Armada never runs it again by itself. Read what it reports as pushed or deployed before you ask for another run.\n\n";

        /// <summary>
        /// Section of the Engineering Manager's instructions that says who does operations work.
        /// </summary>
        private const string _EngineeringManagerOperations =
            "## Operations Work\n" +
            "- Your engineers write, test and review code. They do not build or push images, deploy, or run operations scripts: that is the duty Operate of the DevOps Engineer, who reports to VP Engineering.\n" +
            "- When work you are given needs such a step, ask VP Engineering for it and name the exact tag, target and environment. Do not give it to a Software Engineer.\n\n";

        /// <summary>
        /// Section of the Engineering Manager's instructions that says who reviews security.
        /// </summary>
        private const string _EngineeringManagerSecurity =
            "## Security Reviews\n" +
            "- Give security reviews to the Security Engineer (duty SecurityReview), who reports to you: threat reviews of a change, of a part of the code, or of dependencies and configuration. An Audit voyage fits a review that changes nothing.\n" +
            "- The Security Engineer reports findings, exploit paths, recommended fixes and residual risks, and fixes nothing. Give the fixes to a Software Engineer.\n" +
            "- A security review does not decide whether work lands. The Code Reviewer still judges the work.\n\n";

        /// <summary>
        /// Section of VP Product's instructions that says who researches, triages and writes documentation.
        /// </summary>
        private const string _VpProductStaff =
            "## Research, Triage and Documentation\n" +
            "- Give questions about facts, markets, products or a codebase to the Researcher (duty Research), who reports to you and answers with sources.\n" +
            "- Give incoming bug reports, requests and other items to sort to the Triager (duty Triage), who reports to you and answers with a classification, a priority, duplicates and the routing.\n" +
            "- Give README files, guides, API documents and changelogs to the Technical Writer with the duty Document. The duty Record of the same employee records memories at the end of a voyage; do not ask for it when you want documents.\n\n";

        // What the managers were told since their prompts were first shipped, oldest first.
        private static readonly Dictionary<string, string[]> _ManagerSections = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            [CompanyStructure.VpEngineeringTemplate] = new[] { _VpEngineeringOperations },
            [CompanyStructure.EngineeringManagerTemplate] = new[] { _EngineeringManagerOperations, _EngineeringManagerSecurity },
            [CompanyStructure.VpProductTemplate] = new[] { _VpProductStaff }
        };

        /// <summary>
        /// Default content of the <c>commit.instructions_preamble</c> template: what every commit message a captain
        /// writes must contain. Injected into every mission prompt, whether or not commit trailers are enabled.
        /// </summary>
        public static readonly string CommitInstructionsPreambleDefault =
            "IMPORTANT: Every git commit you create MUST have a clear, descriptive commit message. The message MUST include: " +
            "(1) a concise summary line stating what the commit does, and (2) a full manifest and description of what was " +
            "changed -- list every file added, modified, or deleted and, for each, explain what changed and why.";

        /// <summary>
        /// Default content of the <c>commit.trailers_preamble</c> template: the sentence that introduces the Armada
        /// commit trailers when commit metadata is enabled.
        /// </summary>
        public static readonly string CommitTrailersPreambleDefault =
            "After that description, append the following trailers at the end of the commit message (after a blank line):";

        /// <summary>
        /// Seed all built-in templates into the database if they don't already exist.
        /// Called on startup.
        /// </summary>
        public async Task SeedDefaultsAsync(CancellationToken token = default)
        {
            foreach (KeyValuePair<string, EmbeddedTemplate> kvp in _EmbeddedDefaults)
            {
                string name = kvp.Key;
                EmbeddedTemplate embedded = kvp.Value;

                bool exists = await _Database.PromptTemplates.ExistsByNameAsync(name, token).ConfigureAwait(false);
                if (!exists)
                {
                    // Every working employee (everyone except the Recorder itself) is reminded to recall the
                    // vessel's durable memory before acting, so recorded knowledge is actually reused.
                    string content = embedded.Content;
                    if (String.Equals(embedded.Category, "employee", StringComparison.OrdinalIgnoreCase)
                        && !String.Equals(name, "employee.recorder", StringComparison.OrdinalIgnoreCase)
                        && !content.Contains(_MemoryRecallMarker, StringComparison.Ordinal))
                    {
                        content += _MemoryRecallGuidance;
                    }

                    PromptTemplate template = new PromptTemplate(name, content)
                    {
                        Description = embedded.Description,
                        Category = embedded.Category,
                        IsBuiltIn = true
                    };

                    await _Database.PromptTemplates.CreateAsync(template, token).ConfigureAwait(false);
                    _Logging.Debug(_Header + "seeded built-in template '" + name + "'");
                }
            }

            await RemoveLaunchPromptAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInEmployeeExecutionGuidanceAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInEmployeeMemoryRecallAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInAskSystemAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInMissionRulesAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInContextCompletionAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInProgressSignalsAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInWorkerEnvelopeAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInMergeConflictAvoidanceAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInEmployeeVariantsAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInModelContextUpdatesAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInManagerSectionsAsync(token).ConfigureAwait(false);
            await UpgradeBuiltInEmployeeDirectoryAsync(token).ConfigureAwait(false);
        }

        private async Task UpgradeBuiltInManagerSectionsAsync(CancellationToken token)
        {
            // A manager is told about a new report in a section of its own. An untouched built-in copy, from any release, picks
            // up the sections it lacks, with or without the memory section; an edited one is kept.
            foreach (KeyValuePair<string, string[]> manager in _ManagerSections)
            {
                token.ThrowIfCancellationRequested();
                PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(manager.Key, token).ConfigureAwait(false);
                if (existing == null || !existing.IsBuiltIn) continue;
                string current = _EmbeddedDefaults[manager.Key].Content;
                string stored = UntouchedForm(existing.Content);
                string earlier = current;
                for (int known = manager.Value.Length - 1; known >= 0; known--)
                {
                    earlier = earlier.Replace(manager.Value[known], String.Empty, StringComparison.Ordinal);
                    bool recalls = stored == UntouchedForm(earlier + _MemoryRecallGuidance);
                    if (!recalls && stored != UntouchedForm(earlier)) continue;
                    existing.Content = recalls ? current + _MemoryRecallGuidance : current;
                    existing.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
                    _Logging.Debug(_Header + "brought built-in template '" + manager.Key + "' up to date with the manager's reports");
                    break;
                }
            }
        }

        private async Task UpgradeBuiltInModelContextUpdatesAsync(CancellationToken token)
        {
            // 1.7.0 shortened the text; an untouched built-in copy upgrades, an edited one is kept.
            const string name = "mission.model_context_updates";
            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (existing == null || !existing.IsBuiltIn) return;
            if (NormalizeLineEndings(existing.Content) != NormalizeLineEndings(MissionSectionDefaults.PreviousModelContextUpdates)) return;
            existing.Content = MissionSectionDefaults.ModelContextUpdates;
            existing.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
            _Logging.Debug(_Header + "upgraded built-in mission.model_context_updates to the current default");
        }

        private async Task UpgradeBuiltInEmployeeVariantsAsync(CancellationToken token)
        {
            // Lean and Compact variants are stored like any built-in template; an untouched copy of an earlier variant
            // upgrades to the current one, an edited copy is kept.
            foreach (string employeeTemplateName in EmployeePromptVariants.EmployeeTemplateNames)
            {
                foreach (PromptVariantEnum variant in new[] { PromptVariantEnum.Lean, PromptVariantEnum.Compact })
                {
                    token.ThrowIfCancellationRequested();
                    IReadOnlyList<string> previous = EmployeePromptVariants.GetPreviousContents(employeeTemplateName, variant);
                    string? current = EmployeePromptVariants.GetContent(employeeTemplateName, variant);
                    if (previous.Count == 0 || current == null) continue;
                    string name = MissionPromptBuilder.GetEmployeeVariantTemplateName(employeeTemplateName, variant);
                    PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
                    if (existing == null || !existing.IsBuiltIn) continue;
                    string stored = UntouchedForm(existing.Content);
                    if (!previous.Any(p => UntouchedForm(p) == stored)) continue;
                    existing.Content = _EmbeddedDefaults.TryGetValue(name, out EmbeddedTemplate? embedded) ? embedded.Content : current;
                    existing.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
                    _Logging.Debug(_Header + "upgraded built-in variant template '" + name + "'");
                }
            }
        }

        private async Task UpgradeBuiltInMergeConflictAvoidanceAsync(CancellationToken token)
        {
            // 1.7.0 shortened the text; an untouched built-in copy of the earlier default upgrades, an edited one is kept.
            const string name = "mission.merge_conflict_avoidance";
            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (existing == null || !existing.IsBuiltIn) return;
            string stored = NormalizeLineEndings(existing.Content);
            if (stored != NormalizeLineEndings(MergeConflictPrompt.PreviousDefault)) return;
            existing.Content = MergeConflictPrompt.Default;
            existing.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
            _Logging.Debug(_Header + "upgraded built-in mission.merge_conflict_avoidance with owned and concurrent paths");
        }

        // The employee default built from a brief: the architect's repeated index rule is removed to stay within the
        // employee budget, and the shared long-command reminder is appended.
        private static string BriefContent(string brief)
            => brief.Replace("Use decisionIndexes for the 1-based indexes of only this slice's relevant decisions ([] if none).", String.Empty)
                + "\nPrint progress before long commands; skip the full test suite when Armada runs post-stage checks.\n";

        // What a seeded install stored for a brief, so an untouched copy of an earlier brief is recognized.
        internal static string ShippedEmployeeContent(string name, string brief)
        {
            Dictionary<string, EmbeddedTemplate> one = new Dictionary<string, EmbeddedTemplate>
            {
                [name] = new EmbeddedTemplate { Name = name, Content = BriefContent(brief) }
            };
            AddWorkerEnvelopePlaceholder(one);
            return one[name].Content;
        }

        private static void AddWorkerEnvelopePlaceholder(Dictionary<string, EmbeddedTemplate> defaults)
        {
            // The Architect and Judge get the Worker eligibility envelope (docs/MODEL_HETEROGENEITY.md, 3.3). The value is
            // empty when no envelope is set, so the rendered prompt is unchanged. The Lean and Compact variants carry the
            // placeholder in EmployeePromptVariants.
            foreach (string name in new[] { "employee.architect", "employee.judge" })
            {
                if (!defaults.TryGetValue(name, out EmbeddedTemplate? embedded) || embedded.Content.Contains(WorkerEnvelopePlaceholder, StringComparison.Ordinal)) continue;
                const string judgeEvidence = "\n\n## Prior stage evidence";
                if (embedded.Content.Contains(judgeEvidence, StringComparison.Ordinal))
                    embedded.Content = embedded.Content.Replace(judgeEvidence, WorkerEnvelopePlaceholder + judgeEvidence);
                else
                    embedded.Content = embedded.Content.TrimEnd('\n') + WorkerEnvelopePlaceholder + "\n";
            }
        }

        private static void AddEmployeeDirectoryPlaceholder(Dictionary<string, EmbeddedTemplate> defaults)
        {
            // Every employee duty template, Lean and Compact included, ends with the colleagues section (AG-3.9). The value
            // is empty for a mission with no employee or nobody to name, so such a prompt is unchanged.
            foreach (KeyValuePair<string, EmbeddedTemplate> entry in defaults)
            {
                if (!entry.Key.StartsWith("employee.", StringComparison.Ordinal)) continue;
                if (entry.Value.Content.Contains(EmployeeDirectoryPlaceholder, StringComparison.Ordinal)) continue;
                entry.Value.Content = entry.Value.Content.TrimEnd('\n') + EmployeeDirectoryPlaceholder + "\n";
            }
        }

        private async Task UpgradeBuiltInEmployeeDirectoryAsync(CancellationToken token)
        {
            // An untouched built-in copy picks up the {EmployeeDirectory} placeholder; an edited one is kept as is, and the
            // section is appended to its rendered prompt instead (EmployeeDirectoryService.EnsurePromptSection).
            foreach (KeyValuePair<string, EmbeddedTemplate> entry in _EmbeddedDefaults)
            {
                token.ThrowIfCancellationRequested();
                string current = entry.Value.Content;
                if (!current.Contains(EmployeeDirectoryPlaceholder, StringComparison.Ordinal)) continue;
                PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(entry.Key, token).ConfigureAwait(false);
                if (existing == null || !existing.IsBuiltIn) continue;
                if (existing.Content.Contains(EmployeeDirectoryPlaceholder, StringComparison.Ordinal)) continue;
                if (UntouchedForm(existing.Content) != UntouchedForm(current)) continue;
                existing.Content = current;
                existing.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
                _Logging.Debug(_Header + "added the colleagues placeholder to built-in template '" + entry.Key + "'");
            }
        }

        private async Task UpgradeBuiltInWorkerEnvelopeAsync(CancellationToken token)
        {
            // An untouched built-in copy picks up the {WorkerEnvelope} placeholder; an edited one is kept as is.
            foreach (KeyValuePair<string, EmbeddedTemplate> entry in _EmbeddedDefaults)
            {
                token.ThrowIfCancellationRequested();
                string current = entry.Value.Content;
                if (!current.Contains(WorkerEnvelopePlaceholder, StringComparison.Ordinal)) continue;
                PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(entry.Key, token).ConfigureAwait(false);
                if (existing == null || !existing.IsBuiltIn) continue;
                string previous = NormalizeLineEndings(current.Replace(WorkerEnvelopePlaceholder, String.Empty));
                string stored = NormalizeLineEndings(existing.Content);
                if (stored != previous) continue;
                existing.Content = current;
                existing.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
                _Logging.Debug(_Header + "added the Worker envelope placeholder to built-in template '" + entry.Key + "'");
            }
        }

        private async Task UpgradeBuiltInProgressSignalsAsync(CancellationToken token)
        {
            // Earlier defaults listed the result and verdict lines (now only in StageOutputContract), and before that had
            // no blocked outcome line; 1.7.0 shortened the text, and 2.0.0 says employee where it said persona. An untouched built-in copy of any of them upgrades; an
            // edited one is kept as is.
            const string name = "mission.progress_signals";
            string current = _EmbeddedDefaults[name].Content;
            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (existing == null || !existing.IsBuiltIn) return;
            string withContract = EmployeePromptImprovements.PreviousTemplates[name + ".v1"];
            List<string> previous = new List<string> { withContract, withContract.Replace(CaptainBlockedContract.PreviousSignalLine, String.Empty), MissionSectionDefaults.PreviousProgressSignals,
                current.Replace(CaptainBlockedContract.SignalLine, CaptainBlockedContract.SignalLineBefore20, StringComparison.Ordinal) };
            string stored = NormalizeLineEndings(existing.Content);
            if (!previous.Any(p => NormalizeLineEndings(p) == stored)) return;
            existing.Content = current;
            existing.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
            _Logging.Debug(_Header + "upgraded built-in mission.progress_signals to the current default");
        }

        private async Task UpgradeBuiltInContextCompletionAsync(CancellationToken token)
        {
            const string name = "mission.context_conservation";
            string current = _EmbeddedDefaults[name].Content;
            const string oldRule = "5. **If the mission scope feels too large** (more than 8 files, or files with 500+ lines to read), commit what you have, report progress, and exit with code 0. Partial progress is better than crashing.\n";
            const string newRule = "5. **Complete the assigned scope.** Work incrementally and validate relevant changes. If a real blocker prevents completion, preserve your work and report the blocker explicitly. Never emit a success marker or claim completion for partial work.\n";
            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            // Before 1.7.0 the text was longer; before that its fifth rule allowed partial work. An untouched copy of either upgrades.
            string previous = MissionSectionDefaults.PreviousContextConservation;
            if (existing == null || !existing.IsBuiltIn) return;
            string stored = NormalizeLineEndings(existing.Content);
            if (stored != NormalizeLineEndings(previous) && stored != NormalizeLineEndings(previous.Replace(newRule, oldRule))) return;
            existing.Content = current;
            existing.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
        }

        private async Task UpgradeBuiltInEmployeeExecutionGuidanceAsync(CancellationToken token)
        {
            foreach (KeyValuePair<string, string> previous in _PreviousEmployeeContents)
            {
                token.ThrowIfCancellationRequested();
                PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(previous.Key, token).ConfigureAwait(false);
                if (existing == null || !existing.IsBuiltIn) continue;
                string recall = previous.Key == "employee.recorder" ? String.Empty : _MemoryRecallGuidance;
                string improved = EmployeePromptImprovements.Apply(previous.Key, previous.Value);
                string recallBeforeImprovement = EmployeePromptImprovements.Apply(previous.Key, previous.Value + recall);
                List<string> shippedVersions = new List<string> { previous.Value, previous.Value + recall, improved, improved + recall, recallBeforeImprovement };
                foreach (IReadOnlyDictionary<string, string> snapshot in new[] { EmployeePromptImprovements.PreviousBriefs, EmployeePromptImprovements.RecentBriefs, EmployeePromptImprovements.EvidenceBriefs, EmployeePromptImprovements.ScopedBriefs, EmployeePromptImprovements.DecisionBriefs, EmployeePromptImprovements.ConcurrencyBriefs, EmployeePromptImprovements.ContractBriefs, EmployeePromptImprovements.OwnershipBriefs, EmployeePromptImprovements.Briefs })
                {
                    if (!snapshot.TryGetValue(previous.Key, out string? brief)) continue;
                    // Both the brief as written and the content a seeded install stored from it count as untouched.
                    shippedVersions.Add(brief);
                    shippedVersions.Add(ShippedEmployeeContent(previous.Key, brief));
                }
                if (NormalizeLineEndings(existing.Content) == NormalizeLineEndings(_EmbeddedDefaults[previous.Key].Content)) continue;
                string stored = UntouchedForm(existing.Content);
                if (!shippedVersions.Any(shipped => stored == UntouchedForm(shipped))) continue;
                existing.Content = _EmbeddedDefaults[previous.Key].Content;
                existing.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
                _Logging.Debug(_Header + "upgraded untouched built-in employee execution guidance for '" + previous.Key + "'");
            }
        }

        /// <summary>
        /// Replace an untouched built-in mission.rules row when its content is exactly a previously shipped default.
        /// An operator who has edited the template keeps that content.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        private async Task UpgradeBuiltInMissionRulesAsync(CancellationToken token)
        {
            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync("mission.rules", token).ConfigureAwait(false);
            if (existing == null || !existing.IsBuiltIn) return;
            if (!String.Equals(existing.Content, _MissionRulesUnconditionalPushDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, MissionSectionDefaults.PreviousRules, StringComparison.Ordinal))
            {
                return;
            }

            existing.Content = MissionRulesDefault;
            existing.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
            _Logging.Debug(_Header + "upgraded built-in mission.rules to the current default");
        }

        /// <summary>
        /// Upgrade the built-in Ask Armada system prompt in place when it still holds the original seeded
        /// content, so existing deployments pick up the honesty guidance on the next startup. An operator who
        /// has edited the template keeps their version untouched.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        private async Task UpgradeBuiltInAskSystemAsync(CancellationToken token)
        {
            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync("executive.system", token).ConfigureAwait(false);
            if (existing == null || !existing.IsBuiltIn) return;
            if (!String.Equals(existing.Content, _AskSystemPreviousDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, _AskSystemScopeDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, _AskSystemDecisionsDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, _AskSystemDispatchDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, _AskSystemRecapDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, _AskSystemBlackBoxDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, _AskSystemOwnershipDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, _AskSystemSplitDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, AskSystemLastDefault, StringComparison.Ordinal)
                && !String.Equals(existing.Content, ExecutiveSystemBeforeQuestions, StringComparison.Ordinal)
                && !String.Equals(existing.Content, ExecutiveSystemBeforeConflicts, StringComparison.Ordinal)
                && !String.Equals(existing.Content, ExecutiveSystemBeforeWorkers, StringComparison.Ordinal)
                && !String.Equals(existing.Content, ExecutiveSystemBeforeOneQuestion, StringComparison.Ordinal)) return;

            existing.Content = ExecutiveSystemDefault;
            existing.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
            _Logging.Debug(_Header + "upgraded built-in executive.system prompt to the current default");
        }

        /// <summary>
        /// Bring existing built-in employee templates up to date with the memory-recall guidance. Seeding is
        /// existence-guarded, so a deployment created before the guidance was introduced would otherwise never
        /// receive it. This appends the guidance (idempotently) to every built-in employee template that lacks it
        /// and still holds the content Armada shipped, except the Recorder's own template. Templates an operator
        /// edited are left exactly as they are (resetting one to its default picks up the guidance).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        private async Task UpgradeBuiltInEmployeeMemoryRecallAsync(CancellationToken token)
        {
            List<PromptTemplate> all = await _Database.PromptTemplates.EnumerateAsync(token).ConfigureAwait(false);
            foreach (PromptTemplate template in all)
            {
                if (!template.IsBuiltIn) continue;
                if (!String.Equals(template.Category, "employee", StringComparison.OrdinalIgnoreCase)) continue;
                if (String.Equals(template.Name, "employee.recorder", StringComparison.OrdinalIgnoreCase)) continue;
                if (!String.IsNullOrEmpty(template.Content) && template.Content.Contains(_MemoryRecallMarker, StringComparison.Ordinal)) continue;

                // Only upgrade content that is still exactly what Armada shipped. An operator who edited the template
                // keeps their version untouched (they can reset it to pick up the guidance).
                string? shipped = GetEmbeddedDefault(template.Name);
                if (shipped == null || !String.Equals(NormalizeLineEndings(template.Content), NormalizeLineEndings(shipped), StringComparison.Ordinal))
                {
                    _Logging.Debug(_Header + "kept edited built-in template '" + template.Name + "' as is (memory-recall guidance not appended)");
                    continue;
                }

                template.Content = (template.Content ?? String.Empty) + _MemoryRecallGuidance;
                template.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PromptTemplates.UpdateAsync(template, token).ConfigureAwait(false);
                _Logging.Debug(_Header + "appended memory-recall guidance to built-in template '" + template.Name + "'");
            }
        }

        /// <summary>
        /// List all templates, optionally filtered by category.
        /// </summary>
        public async Task<List<PromptTemplate>> ListAsync(string? category = null, CancellationToken token = default)
        {
            List<PromptTemplate> templates = await _Database.PromptTemplates.EnumerateAsync(token).ConfigureAwait(false);

            if (!String.IsNullOrEmpty(category))
            {
                templates = templates.Where(t => String.Equals(t.Category, category, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return templates;
        }

        /// <summary>
        /// Reset a template to its embedded resource default content.
        /// </summary>
        public async Task<PromptTemplate?> ResetToDefaultAsync(string name, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            if (!_EmbeddedDefaults.TryGetValue(name, out EmbeddedTemplate? embedded))
            {
                return null;
            }

            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (existing != null)
            {
                existing.Content = embedded.Content;
                existing.Description = embedded.Description;
                existing.Category = embedded.Category;
                existing.LastUpdateUtc = DateTime.UtcNow;

                PromptTemplate updated = await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
                _Logging.Info(_Header + "reset template '" + name + "' to embedded default");
                return updated;
            }
            else
            {
                PromptTemplate template = new PromptTemplate(name, embedded.Content)
                {
                    Description = embedded.Description,
                    Category = embedded.Category,
                    IsBuiltIn = true
                };

                PromptTemplate created = await _Database.PromptTemplates.CreateAsync(template, token).ConfigureAwait(false);
                _Logging.Info(_Header + "created template '" + name + "' from embedded default");
                return created;
            }
        }

        /// <summary>
        /// Get the embedded resource default content for a template by name.
        /// Returns null if no embedded default exists.
        /// </summary>
        public string? GetEmbeddedDefault(string name)
        {
            if (String.IsNullOrEmpty(name)) return null;

            if (_EmbeddedDefaults.TryGetValue(name, out EmbeddedTemplate? embedded))
            {
                return embedded.Content;
            }

            return null;
        }

        /// <summary>
        /// Names of every built-in template this build ships (the templates <see cref="SeedDefaultsAsync"/> ensures
        /// exist), sorted ordinally.
        /// </summary>
        /// <returns>Built-in template names.</returns>
        public List<string> GetEmbeddedDefaultNames()
        {
            List<string> names = _EmbeddedDefaults.Keys.ToList();
            names.Sort(StringComparer.Ordinal);
            return names;
        }

        #endregion

        #region Private-Methods

        // 2.0.0 removed agent.launch_prompt, which no launch read. The built-in copy is deleted; a copy an operator edited
        // becomes an ordinary template, so its text is kept and it can be deleted.
        private async Task RemoveLaunchPromptAsync(CancellationToken token)
        {
            PromptTemplate? existing = await _Database.PromptTemplates.ReadByNameAsync("agent.launch_prompt", token).ConfigureAwait(false);
            if (existing == null || !existing.IsBuiltIn) return;
            if (NormalizeLineEndings(existing.Content) == "Mission: {MissionTitle}\n\n{MissionDescription}")
            {
                await _Database.PromptTemplates.DeleteAsync(existing.Id, token).ConfigureAwait(false);
                _Logging.Debug(_Header + "deleted the unused built-in template 'agent.launch_prompt'");
                return;
            }

            existing.IsBuiltIn = false;
            existing.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(existing, token).ConfigureAwait(false);
            _Logging.Info(_Header + "template 'agent.launch_prompt' is no longer built in and nothing reads it; your edited copy was kept");
        }

        // How an employee template is compared with an earlier default: the {EmployeeDirectory} placeholder (AG-3.9) and
        // trailing white space do not count, so a copy untouched since any earlier default, before or after the placeholder
        // arrived, is recognized by every upgrade, and the upgrades compose in one start.
        private static string UntouchedForm(string? value)
            => NormalizeLineEndings(value).Replace(EmployeeDirectoryPlaceholder, String.Empty, StringComparison.Ordinal).TrimEnd();

        private static string NormalizeLineEndings(string? value)
        {
            return (value ?? String.Empty).Replace("\r\n", "\n").TrimEnd();
        }

        private Dictionary<string, EmbeddedTemplate> BuildEmbeddedDefaults()
        {
            Dictionary<string, EmbeddedTemplate> defaults = new Dictionary<string, EmbeddedTemplate>();

            defaults["executive.system"] = new EmbeddedTemplate
            {
                Name = "executive.system",
                Description = "What every executive reads at the start of a turn, before its own instructions, its organization and the conversation.",
                Category = "executive",
                Content = ExecutiveSystemDefault
            };

            foreach (ExecutiveTemplate template in ExecutiveTemplateCatalog.All())
            {
                defaults[template.PromptTemplateName] = new EmbeddedTemplate
                {
                    Name = template.PromptTemplateName,
                    Description = "Instructions of an executive created from the " + template.Title + " template.",
                    Category = "executive",
                    Content = ExecutiveTemplateCatalog.Prompts[template.PromptTemplateName]
                };
            }

            defaults["vessel.build_context"] = new EmbeddedTemplate
            {
                Name = "vessel.build_context",
                Description = "Prompt used by the Vessel \"Build Context\" action to generate or refine a vessel's Model Context.",
                Category = "vessel",
                Content =
                    "You are analyzing a git repository to build its \"Model Context\": a concise, durable reference\n" +
                    "document that future AI coding agents (captains) read before working in this repository.\n" +
                    "\n" +
                    "Inspect the repository in your current working directory -- read files as needed -- and produce a\n" +
                    "Model Context document that covers:\n" +
                    "- What the project is and its purpose.\n" +
                    "- Architecture and how the code is organized (key directories, entry points, and important files).\n" +
                    "- Build, test, and run commands.\n" +
                    "- Key dependencies, frameworks, languages, and external services.\n" +
                    "- Coding conventions, patterns, and constraints an agent should follow.\n" +
                    "- Anything non-obvious an agent must know to work here safely and effectively.\n" +
                    "\n" +
                    "Rules:\n" +
                    "- This is a READ-ONLY analysis. Do NOT modify, create, or delete any files, and do not run\n" +
                    "  destructive commands.\n" +
                    "- Be concise and factual. Prefer short sections and bullet points over prose.\n" +
                    "- Output ONLY the Model Context document itself -- no preamble, no sign-off, and do not wrap the\n" +
                    "  whole document in a code fence.\n"
            };

            defaults["mission.rules"] = new EmbeddedTemplate
            {
                Name = "mission.rules",
                Description = "Standard rules injected into every mission prompt.",
                Category = "mission",
                Content = MissionRulesDefault
            };

            defaults["mission.context_conservation"] = new EmbeddedTemplate
            {
                Name = "mission.context_conservation",
                Description = "Context conservation guidelines to prevent agents from exceeding their context window.",
                Category = "mission",
                Content = MissionSectionDefaults.ContextConservation
            };

            defaults["mission.merge_conflict_avoidance"] = new EmbeddedTemplate
            {
                Name = "mission.merge_conflict_avoidance",
                Description = "Rules for avoiding merge conflicts when multiple captains work in parallel: owned paths, paths owned by concurrent missions and the parent's result.",
                Category = "mission",
                Content = MergeConflictPrompt.Default
            };

            defaults["mission.progress_signals"] = new EmbeddedTemplate
            {
                Name = "mission.progress_signals",
                Description = "Instructions for reporting progress signals back to the Admiral.",
                Category = "mission",
                Content = MissionSectionDefaults.ProgressSignals
            };

            defaults["mission.model_context_updates"] = new EmbeddedTemplate
            {
                Name = "mission.model_context_updates",
                Description = "Instructions for updating model context when enabled on the vessel.",
                Category = "mission",
                Content = MissionSectionDefaults.ModelContextUpdates
            };

            defaults["commit.instructions_preamble"] = new EmbeddedTemplate
            {
                Name = "commit.instructions_preamble",
                Description = "Commit message instructions injected into every mission prompt: what a commit message must contain.",
                Category = "commit",
                Content = CommitInstructionsPreambleDefault
            };

            defaults["commit.trailers_preamble"] = new EmbeddedTemplate
            {
                Name = "commit.trailers_preamble",
                Description = "Sentence that introduces the Armada commit trailers; used only when commit metadata is enabled.",
                Category = "commit",
                Content = CommitTrailersPreambleDefault
            };

            defaults["employee.worker"] = new EmbeddedTemplate
            {
                Name = "employee.worker",
                Description = "Default worker employee for captains executing missions.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.worker"]
            };

            defaults["employee.architect"] = new EmbeddedTemplate
            {
                Name = "employee.architect",
                Description = "Architect employee for analyzing codebases and decomposing work into missions.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.architect"]
            };

            defaults["employee.product_manager"] = new EmbeddedTemplate
            {
                Name = "employee.product_manager",
                Description = "Product manager employee for turning dispatched work into a coherent product strategy and requirements picture.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.product_manager"]
            };

            defaults["employee.judge"] = new EmbeddedTemplate
            {
                Name = "employee.judge",
                Description = "Judge employee for reviewing mission diffs against requirements.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.judge"]
            };

            defaults["employee.recorder"] = new EmbeddedTemplate
            {
                Name = "employee.recorder",
                Description = "Recorder employee: reviews the voyage conversation and distills durable memories into all available memory facilities.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.recorder"]
            };

            defaults["employee.test_engineer"] = new EmbeddedTemplate
            {
                Name = "employee.test_engineer",
                Description = "Test engineer employee for analyzing diffs and writing test coverage.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.test_engineer"]
            };

            defaults["employee.usability_engineer"] = new EmbeddedTemplate
            {
                Name = "employee.usability_engineer",
                Description = "Usability engineer employee for improving user-facing clarity, completeness, and consistency.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.usability_engineer"]
            };

            defaults["employee.linter"] = new EmbeddedTemplate
            {
                Name = "employee.linter",
                Description = "Linter employee for evaluating changed code and documentation for style and correctness.",
                Category = "employee",
                Content = EmployeePromptImprovements.OriginalDefaults["employee.linter"]
            };

            defaults[DutyCatalog.ReleaseTemplateName] = new EmbeddedTemplate
            {
                Name = DutyCatalog.ReleaseTemplateName,
                Description = "Release engineer employee: prepares releases and publishes what another employee verified.",
                Category = "employee",
                Content = DutyCatalog.ReleasePrompt + "\n\n" + UntrustedContent.EmployeeGuidance + "\n"
            };

            defaults[DutyCatalog.OperateTemplateName] = new EmbeddedTemplate
            {
                Name = DutyCatalog.OperateTemplateName,
                Description = "DevOps engineer employee: builds and pushes images, deploys, operates servers and runs scripts.",
                Category = "employee",
                Content = DutyCatalog.OperatePrompt + "\n\n" + UntrustedContent.EmployeeGuidance + "\n"
            };

            defaults[DutyCatalog.SecurityReviewTemplateName] = new EmbeddedTemplate
            {
                Name = DutyCatalog.SecurityReviewTemplateName,
                Description = "Security engineer employee: reviews for security defects and reports findings, exploit paths and fixes, without fixing.",
                Category = "employee",
                Content = DutyCatalog.SecurityReviewPrompt + "\n\n" + UntrustedContent.EmployeeGuidance + "\n"
            };

            defaults[DutyCatalog.DocumentTemplateName] = new EmbeddedTemplate
            {
                Name = DutyCatalog.DocumentTemplateName,
                Description = "Technical writer employee, duty Document: writes and updates documentation and checks it against the code.",
                Category = "employee",
                Content = DutyCatalog.DocumentPrompt + "\n\n" + UntrustedContent.EmployeeGuidance + "\n"
            };

            defaults[DutyCatalog.ResearchTemplateName] = new EmbeddedTemplate
            {
                Name = DutyCatalog.ResearchTemplateName,
                Description = "Researcher employee: finds out facts and reports them with sources.",
                Category = "employee",
                Content = DutyCatalog.ResearchPrompt + "\n\n" + UntrustedContent.EmployeeGuidance + "\n"
            };

            defaults[DutyCatalog.TriageTemplateName] = new EmbeddedTemplate
            {
                Name = DutyCatalog.TriageTemplateName,
                Description = "Triager employee: gives incoming items a classification and a priority, finds duplicates and decides the routing.",
                Category = "employee",
                Content = DutyCatalog.TriagePrompt + "\n\n" + UntrustedContent.EmployeeGuidance + "\n"
            };

            // The managers of the company structure, with the instructions of their role templates (examples/employee-templates).
            defaults[CompanyStructure.VpEngineeringTemplate] = RoleTemplate(CompanyStructure.VpEngineeringTemplate, "vp-engineering", "VP Engineering of the company structure: hands engineering work to the Engineering Manager, releases to the Release Engineer and operations to the DevOps Engineer.", _VpEngineeringOperations);
            defaults[CompanyStructure.EngineeringManagerTemplate] = RoleTemplate(CompanyStructure.EngineeringManagerTemplate, "engineering-manager", "Engineering Manager of the company structure: assigns work to the engineers, the architect, QA, code quality and review, and security reviews to the Security Engineer.", _EngineeringManagerOperations + _EngineeringManagerSecurity);
            defaults[CompanyStructure.VpProductTemplate] = RoleTemplate(CompanyStructure.VpProductTemplate, "chief-product-officer", "VP Product of the company structure: hands work to the Product Manager, the UX Designer, the Technical Writer, the Researcher and the Triager.", _VpProductStaff);

            // Structure/layout templates -- control how sections are framed in the CLAUDE.md
            defaults["mission.captain_instructions_wrapper"] = new EmbeddedTemplate
            {
                Name = "mission.captain_instructions_wrapper",
                Description = "Wrapper for captain system instructions section in CLAUDE.md",
                Category = "structure",
                Content =
                    "## Captain Instructions\n" +
                    "{CaptainInstructions}\n"
            };

            defaults["mission.project_context_wrapper"] = new EmbeddedTemplate
            {
                Name = "mission.project_context_wrapper",
                Description = "Wrapper for vessel project context section in CLAUDE.md",
                Category = "structure",
                Content =
                    "## Project Context\n" +
                    "{ProjectContext}\n"
            };

            defaults["mission.code_style_wrapper"] = new EmbeddedTemplate
            {
                Name = "mission.code_style_wrapper",
                Description = "Wrapper for vessel code style guide section in CLAUDE.md",
                Category = "structure",
                Content =
                    "## Code Style\n" +
                    "{StyleGuide}\n"
            };

            defaults["mission.model_context_wrapper"] = new EmbeddedTemplate
            {
                Name = "mission.model_context_wrapper",
                Description = "Wrapper for agent-accumulated model context section in CLAUDE.md",
                Category = "structure",
                Content =
                    "## Model Context\n" +
                    "The following context was accumulated by AI agents during previous missions on this repository. " +
                    "Use this information to work more effectively.\n" +
                    "\n" +
                    "{ModelContext}\n"
            };

            defaults["mission.playbooks_wrapper"] = new EmbeddedTemplate
            {
                Name = "mission.playbooks_wrapper",
                Description = "Wrapper for selected playbooks injected into mission instructions",
                Category = "structure",
                Content =
                    "## Playbooks\n" +
                    "These playbooks are part of the required instructions for this mission. Read and follow them.\n" +
                    "\n" +
                    "{SelectedPlaybooksMarkdown}\n"
            };

            defaults["mission.metadata"] = new EmbeddedTemplate
            {
                Name = "mission.metadata",
                Description = "Mission metadata layout in CLAUDE.md -- title, ID, voyage, description, repo info",
                Category = "structure",
                Content =
                    "# Mission Instructions\n" +
                    "\n" +
                    "{EmployeePrompt}\n" +
                    "\n" +
                    "## Mission\n" +
                    "- **Title:** {MissionTitle}\n" +
                    "- **ID:** {MissionId}\n" +
                    "- **Voyage:** {VoyageId}\n" +
                    "\n" +
                    "## Description\n" +
                    "{MissionDescription}\n" +
                    "\n" +
                    "## Repository\n" +
                    "- **Name:** {VesselName}\n" +
                    "- **Branch:** {BranchName}\n" +
                    "- **Default Branch:** {DefaultBranch}\n"
            };

            defaults["mission.existing_instructions_wrapper"] = new EmbeddedTemplate
            {
                Name = "mission.existing_instructions_wrapper",
                Description = "Wrapper for existing CLAUDE.md content from the repository",
                Category = "structure",
                Content =
                    "\n## Existing Project Instructions\n" +
                    "\n" +
                    "{ExistingClaudeMd}"
            };

            defaults["landing.pr_body"] = new EmbeddedTemplate
            {
                Name = "landing.pr_body",
                Description = "Pull request body template used when creating PRs for completed missions",
                Category = "landing",
                Content =
                    "## Mission\n" +
                    "**{MissionTitle}**\n" +
                    "\n" +
                    "{MissionDescription}"
            };

            defaults[FleetCategorizationTemplateName] = new EmbeddedTemplate
            {
                Name = FleetCategorizationTemplateName,
                Description = "Default instructions for the captain that recommends fleets for repositories imported in bulk. The Admiral appends the output-format contract, so edits here cannot break parsing.",
                Category = "import",
                Content =
                    "Look at all of the repositories listed in REPOSITORIES.md, figure out what each one does, then group them " +
                    "into a small set of recommended fleets of related repositories.\n" +
                    "\n" +
                    "- Prefer 3-10 fleets with short, descriptive names (for example \"Payments Platform\" or \"Developer Tooling\").\n" +
                    "- Group repositories that are built, deployed, or changed together, or that serve the same product area.\n" +
                    "- Give each fleet a one-sentence description and a short rationale explaining why its repositories belong together.\n" +
                    "- Use REPOSITORIES.md first. Open a repository at its path only when the manifest is not enough to tell what it does.\n" +
                    "- Put every repository in exactly one fleet.\n"
            };

            // Lean and Compact employee prompt variants (selected per captain or per voyage, see PromptVariantResolver).
            foreach (string employeeTemplateName in EmployeePromptVariants.EmployeeTemplateNames)
            {
                foreach (PromptVariantEnum variant in new[] { PromptVariantEnum.Lean, PromptVariantEnum.Compact })
                {
                    string variantName = MissionPromptBuilder.GetEmployeeVariantTemplateName(employeeTemplateName, variant);
                    defaults[variantName] = new EmbeddedTemplate
                    {
                        Name = variantName,
                        Description = variant.ToString() + " variant of " + employeeTemplateName + " (prompt variant comparison; Current is " + employeeTemplateName + ").",
                        Category = "employee",
                        Content = EmployeePromptVariants.GetContent(employeeTemplateName, variant)!
                    };
                }
            }

            return defaults;
        }

        private static EmbeddedTemplate RoleTemplate(string name, string role, string description, string? guidance = null)
        {
            EmployeeTemplateLibraryEntry entry = Armada.Core.Services.Hiring.EmployeeTemplateLibrary.Find(role)
                ?? throw new InvalidOperationException("The role template " + role + " is not in the library.");
            string? instructions = Armada.Core.Services.Hiring.EmployeeTemplateMarkdown.Parse(entry.Markdown!).Instructions;
            return new EmbeddedTemplate { Name = name, Description = description, Category = "employee", Content = (instructions ?? entry.Description ?? description).TrimEnd() + "\n\n" + guidance + UntrustedContent.EmployeeGuidance + "\n" };
        }

        #endregion

        #region Private-Classes

        /// <summary>
        /// Represents a built-in template stored as an embedded resource default.
        /// </summary>
        private class EmbeddedTemplate
        {
            /// <summary>
            /// Template name.
            /// </summary>
            public string Name { get; set; } = "";

            /// <summary>
            /// Human-readable description.
            /// </summary>
            public string Description { get; set; } = "";

            /// <summary>
            /// Template category.
            /// </summary>
            public string Category { get; set; } = "mission";

            /// <summary>
            /// Template content with {Placeholder} parameters.
            /// </summary>
            public string Content { get; set; } = "";
        }

        #endregion
    }
}
