namespace Armada.Core.Services
{
    /// <summary>
    /// The built-in mission prompt sections, worded concisely in 1.7.0, and the texts they replace. A stored built-in
    /// template that still holds a replaced text upgrades on startup; an operator edit is kept.
    /// </summary>
    public static class MissionSectionDefaults
    {
        private const string ScopeRules =
            "## Rules\n" +
            "- Work only in this worktree, within the mission scope and listed files. Report a needed out-of-scope change in your result instead of making it.\n" +
            "{MissionCommitInstruction}" +
            "{MissionPushInstruction}";

        private const string OutputRules =
            "- Write plain ASCII in all output and commit messages: no em dashes, smart quotes, or ANSI color codes.\n" +
            "- You cannot ask the operator questions during a mission; nobody will answer. When a choice has a sensible default (for example the newest target framework whose SDK is installed; `dotnet --list-sdks` lists them), take it, say so in your result, and continue. Stop and report only when the choice is risky or hard to undo, or the mission could mean materially different things.\n";

        /// <summary>
        /// The built-in <c>mission.rules</c>: scope, commits, plain output, and deciding without asking.
        /// </summary>
        public const string Rules = ScopeRules +
            "- On a blocking issue, commit what you have and exit. Exit with code 0 on success.\n" + OutputRules;

        // Codex handles external blockers in its execution guidance. Keep commit and push policy in the slots above.
        internal const string CodexRules = ScopeRules + "- Exit with code 0 on success.\n" + OutputRules;

        internal const string CodexContextConservation =
            "## Context Conservation\n" +
            "- Search within scope. Read only needed line ranges of named files, cap tool output and inspect log deltas. Avoid repeated full reads and polling.\n" +
            "- Validate as you go. Never claim success for partial work.\n";

        internal const string CodexBatch =
            "- For batch work, verify one representative case end to end before scaling up.\n";

        internal const string CodexExecution =
            "- Use scripts for repetition and summarize counts and failures.\n" +
            "- On long tasks keep a short checkpoint of completed items, evidence and the next step within the allowed scope.\n";

        internal const string CodexBlockers =
            "- If a required host or tool is unavailable, continue useful in-scope offline work. Report offline progress separately from live validation and leave unverified items pending.\n" +
            "- Only when no useful work can proceed, include a short checkpoint in your report, follow the BLOCKED protocol in Runtime Signals with the reason and next step, then exit. Never poll to keep the mission alive.\n";

        /// <summary>
        /// The built-in <c>mission.context_conservation</c>: read narrowly and finish the assigned scope.
        /// </summary>
        public const string ContextConservation =
            "## Context Conservation\n" +
            "Your context window is limited, and overflowing it crashes the mission.\n" +
            "- Find code with grep or search, then read only the lines you need. Read a file over 200 lines by line offsets, never whole.\n" +
            "- Read only the files the mission names. Do not explore the codebase or re-read files to check your edits.\n" +
            "- Complete the assigned scope, validating as you go. If a real blocker stops you, keep your work and report the blocker. Never claim completion for partial work.\n";

        /// <summary>
        /// The built-in <c>mission.progress_signals</c>: the optional runtime signal lines and the blocked outcome.
        /// </summary>
        public const string ProgressSignals =
            "## Runtime Signals\n" +
            "Optional. Print each signal alone on its own line, with no bullets, quotes, or Markdown:\n" +
            "- `[ARMADA:PROGRESS] 50`: percent complete (0-100)\n" +
            "- `[ARMADA:STATUS] Testing`: you are running tests (`[ARMADA:STATUS] InProgress` switches back)\n" +
            "- `[ARMADA:MESSAGE] your message here`: a progress message\n" +
            "- `[ARMADA:TOKENS] input=1234 output=567 cached=0`: once near the end, the prompt, completion, and cache-read tokens of this session, if your runtime knows them\n" +
            CaptainBlockedContract.SignalLine;

        /// <summary>
        /// The built-in <c>mission.model_context_updates</c>: when and how to update the vessel model context.
        /// </summary>
        public const string ModelContextUpdates =
            "## Model Context Updates\n" +
            "Before you finish, if you learned something about this repository that would help future captains and is not obvious from the code " +
            "(architecture, conventions, test patterns, build quirks, pitfalls, dependencies), call `update_vessel_context` with `modelContext` " +
            "set to the complete updated model context: the existing content with your additions merged in, organized under headings. " +
            "Otherwise skip this step.\n";

        /// <summary>
        /// <c>mission.rules</c> as shipped before 1.7.0. An untouched stored copy upgrades to <see cref="Rules"/>.
        /// </summary>
        public const string PreviousRules =
            "## Rules\n" +
            "- Work only within this worktree directory\n" +
            "- Stay strictly within the mission scope and listed files\n" +
            "- Do not create, modify, or delete files outside the listed scope unless the mission explicitly requires it\n" +
            "- If you discover a necessary out-of-scope change, report it in your result instead of expanding scope on your own\n" +
            "{MissionCommitInstruction}" +
            "{MissionPushInstruction}" +
            "- If you encounter a blocking issue, commit what you have and exit\n" +
            "- Exit with code 0 on success\n" +
            "- Do not use extended/Unicode characters (em dashes, smart quotes, etc.) -- use only ASCII characters in all output and commit messages\n" +
            "- Do not use ANSI color codes or terminal formatting in output -- keep all output plain text\n" +
            "- You cannot ask the operator questions during a mission and nobody will answer them: when a choice has a sensible default (for example the newest target framework of a multi-targeted .NET project whose SDK is installed; `dotnet --list-sdks` shows them), make it, say what you chose in your result, and continue\n" +
            "- Stop and report instead of choosing only when the choice is risky or hard to undo, or the mission could mean materially different things\n";

        /// <summary>
        /// <c>mission.context_conservation</c> as shipped before 1.7.0. An untouched stored copy upgrades to <see cref="ContextConservation"/>.
        /// </summary>
        public const string PreviousContextConservation =
            "## Context Conservation (CRITICAL)\n" +
            "\n" +
            "You have a limited context window. Exceeding it will crash your process and fail the mission. " +
            "Follow these rules to stay within limits:\n" +
            "\n" +
            "1. **NEVER read entire large files.** If a file is over 200 lines, read only the specific " +
            "section you need using line offsets. Use grep/search to find the right section first.\n" +
            "\n" +
            "2. **Read before you write, but read surgically.** Read only the 10-30 lines around the code " +
            "you need to change, not the whole file.\n" +
            "\n" +
            "3. **Do not explore the codebase broadly.** Only read files explicitly mentioned in your " +
            "mission description. If the mission says to edit README.md, read only the section you need " +
            "to edit, not the entire README.\n" +
            "\n" +
            "4. **Make your changes and finish.** Do not re-read files to verify your changes, do not " +
            "read files for 'context' that isn't directly needed for your edit, and do not explore related " +
            "files out of curiosity.\n" +
            "\n" +
            "5. **Complete the assigned scope.** Work incrementally and validate relevant changes. If a real " +
            "blocker prevents completion, preserve your work and report the blocker explicitly. Never " +
            "emit a success marker or claim completion for partial work.\n";

        /// <summary>
        /// <c>mission.progress_signals</c> as shipped before 1.7.0. An untouched stored copy upgrades to <see cref="ProgressSignals"/>.
        /// </summary>
        public const string PreviousProgressSignals =
            "## Runtime Signals\n" +
            "If you emit Armada signals, print each signal on its own standalone line with no bullets, quoting, or extra Markdown:\n" +
            "- `[ARMADA:PROGRESS] 50` -- report completion percentage (0-100)\n" +
            "- `[ARMADA:STATUS] Testing` -- report that you are now running tests (informational; `[ARMADA:STATUS] InProgress` switches back)\n" +
            "- `[ARMADA:MESSAGE] your message here` -- send a progress message\n" +
            "- `[ARMADA:TOKENS] input=1234 output=567 cached=0` -- report the tokens you consumed this session (input/prompt, output/completion, and cache-read). Emit this once near the end if your runtime can determine the counts; it lets the Admiral record real token usage instead of an estimate.\n" +
            CaptainBlockedContract.PreviousSignalLine;

        /// <summary>
        /// <c>mission.model_context_updates</c> as shipped before 1.7.0. An untouched stored copy upgrades to <see cref="ModelContextUpdates"/>.
        /// </summary>
        public const string PreviousModelContextUpdates =
            "## Model Context Updates\n" +
            "\n" +
            "Model context accumulation is enabled for this vessel. Before you finish your mission, " +
            "review the existing model context above (if any) and consider whether you have discovered " +
            "key information that would help future agents work on this repository more effectively. " +
            "Examples include: architectural insights, code style conventions, naming conventions, " +
            "logging patterns, error handling patterns, testing patterns, build quirks, common pitfalls, " +
            "important dependencies, interdependencies between modules, concurrency patterns, " +
            "and performance considerations.\n" +
            "\n" +
            "If you have useful additions, call `update_vessel_context` with the `modelContext` " +
            "parameter set to the COMPLETE updated model context (not just your additions -- include " +
            "the existing content with your additions merged in). Be thorough -- this context is a " +
            "goldmine for future agents. Focus on information that is not obvious from reading the code, " +
            "and organize it clearly with sections or headings.\n" +
            "\n" +
            "If you have nothing to add, skip this step.\n";
    }
}
