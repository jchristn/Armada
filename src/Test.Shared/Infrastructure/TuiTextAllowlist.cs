namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Text in the TUI sources that may stay out of the translation catalog, each with the reason. Add an entry only for
    /// something that is not prose for a person: a key, a name, an example value, a prompt an agent reads, or the name of
    /// a record that is stored.
    /// </summary>
    public static class TuiTextAllowlist
    {
        #region Public-Members

        /// <summary>
        /// Whole files, relative to <c>src/Armada.Tui</c>.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Screens/Admin/ApiExplorerSpec.cs", "code snippets and request samples" },
            { "Screens/Admin/ServerMcpSnippets.cs", "configuration snippets to paste into other tools" },
            { "Screens/Activity/ActivityExports.cs", "content of exported files" },
            { "Screens/Build/WorkspacePaths.cs", "prompt drafts an agent reads, word for word as the dashboard writes them" },
            { "Services/TuiTelemetry.cs", "telemetry names and descriptions" },
            { "Services/OsNotifier.cs", "operating system scripts" }
        };

        /// <summary>
        /// Members, as <c>file#member</c>.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Members = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Ask/AskController.cs#ContextPrefix", "start of a message an employee reads" },
            { "Ask/AskController.cs#EntityKind", "start of a message an employee reads" },
            { "Screens/Build/BuildText.cs#DuplicateName", "name of a new record" },
            { "Screens/Configuration/EmployeeForms.cs#DuplicateName", "name of a new record" },
            { "Screens/Configuration/PlaybookForms.cs#DefaultContent", "content of a new playbook, which a model reads" },
            { "Screens/Configuration/PromptParameter.cs#All", "names of prompt parameters" },
            { "Screens/Delivery/IncidentScreen.cs#HotfixPrompt", "prompt an agent reads" },
            { "Screens/Operations/Backlog/BacklogLogic.cs#PlanningPrompt", "prompt an agent reads" },
            { "Screens/Operations/Backlog/BacklogLogic.cs#DispatchPrompt", "prompt an agent reads" },
            { "Screens/Operations/Backlog/BacklogLogic.cs#ReleaseNotes", "stored text of a new release" },
            { "Screens/Operations/BlackBox/BlackBoxResilienceText.cs#DraftBrief", "mission brief an agent reads" },
            { "Screens/Operations/BlackBox/BlackBoxText.cs#AskPrompt", "prompt an agent reads" },
            { "Screens/Operations/BlackBox/BlackBoxText.cs#DataLossWord", "word to type, checked by the server" },
            { "Theming/ThemeService.cs#BuildTuiKitTheme", "internal name of the theme" },
            { "Widgets/DateField.cs#Parse", "date formats" }
        };

        /// <summary>
        /// Exact texts (surrounding blanks and punctuation left out).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Texts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Armada", "product name" },
            { "Armada TUI v", "product name, before the version" },
            { "Weathertop", "product name" },
            { "Swagger", "product name" },
            { "1Password", "product name" },
            { "Claude Code", "product name" },
            { "Codex", "product name" },
            { "Gemini", "product name" },
            { "Cursor", "product name" },
            { "Mux", "product name" },
            { "Unicode", "name of a character set" },
            { "Architect", "name of a built-in employee" },
            { "Worker", "name of a built-in employee" },
            { "Content-Type", "HTTP header" },
            { "Authorization", "HTTP header" },
            { "Bearer", "HTTP header value" },
            { "Header-Name: value", "example value" },
            { "Bash(git status:*)", "example value" },
            { "https://github.com/org/repo.git or /path/to/repo", "example value" },
            { "op://Engineering/Armada Prod/database-password", "example value" },
            { "staging, production, customer-a", "example value" },
            { "git pull --ff-only", "example value" },
            { "git status -sb", "example value" },
            { "npm test", "example value" },
            { "armada login", "command" },
            { "armada mcp install", "command" },
            { "CandidateLimitReached", "server code the screen looks up" },
            { "CSHARP_BACKEND_ARCHITECTURE.md", "example value" },
            { "firstPassRate", "id of a measure" },
            { "allowanceShare", "id of a measure" },
            { "by_direction", "id of a list of words" },
            { "by_outcome", "id of a list of words" },
            { "state", "id of a list of words" },
            { "mission.rules.custom", "name of a prompt template" },
            { "Stop All in the terminal UI", "stored reason of a freeze" },
            { "Vessel health evaluation", "name of a stored job" },
            { "Plan a hotfix for incident", "message an employee reads" },
            { "Copy", "name of a new record" },
            { "Deploy", "name of a new record" },
            { "Hotfix", "name of a new record" },
            { "Incident", "name of a new record" },
            { "Planning", "name of a new record" },
            { "Release", "name of a new record" },
            { "Response", "name of a new record" },
            { "Runbook", "name of a new record" },
            { "Default Project Profile", "name of a new record" },
            { "Default Workflow", "name of a new record" },
            { "Untitled Skill", "name of a new record" },
            { "New", "start of \"New <kind>\", which the entity label check covers" },
            { "Delete", "start of \"Delete <kind>\", which the entity label check covers" }
        };

        /// <summary>
        /// Calls whose text a person never reads. A name that ends in <c>*</c> matches the start of the call,
        /// one that starts with <c>*</c> its end.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Calls = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "*Exception", "a programming error, which the log keeps in English" },
            { "Contains", "text looked for" },
            { "TryGetValue", "lookup key" },
            { "ToString", "number or date format" },
            { "Of", "argument names" },
            { "Meta", "lookup key" },
            { "*Regex", "pattern for a sentence of the server" },
            { "Match", "pattern for a sentence of the server" }
        };

        #endregion
    }
}
