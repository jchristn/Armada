namespace Armada.Helm
{
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Settings;
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Armada CLI entry point.
    /// </summary>
    public class Program
    {
        private static readonly string[] _Banner = new[]
        {
            @"                        _      ",
            @" __ _ _ _ _ __  __ _ __| |__ _ ",
            @"/ _` | '_| '  \/ _` / _` / _` |",
            @"\__,_|_| |_|_|_\__,_\__,_\__,_|",
        };
        private static readonly string _VersionLabel = "v" + Constants.ProductVersion;
        private static Grid? _HelpGrid = null;

        /// <summary>
        /// Write the Armada banner to the console.
        /// </summary>
        public static void WriteBanner()
        {
            foreach (string line in _Banner)
            {
                AnsiConsole.MarkupLine($"[dodgerblue1]{Markup.Escape(line)}[/]");
            }
            AnsiConsole.WriteLine();
        }

        private static void WriteVersionSubtitle()
        {
            AnsiConsole.MarkupLine("[dim]Multi-Agent Orchestration System  " + _VersionLabel + "[/]");
            AnsiConsole.WriteLine();
        }

        /// <summary>
        /// Add a section heading to the help menu.
        /// </summary>
        private static void HelpHeading(string title)
        {
            if (_HelpGrid == null) return;
            _HelpGrid.AddEmptyRow();
            _HelpGrid.AddRow(new Markup($"[bold dodgerblue1]{Markup.Escape(title)}[/]"), new Text(String.Empty));
        }

        /// <summary>
        /// Add a command row to the help menu. Rows share one grid so every description starts in the
        /// same column and long descriptions wrap inside their own column instead of under the command.
        /// </summary>
        private static void HelpRow(string command, string description)
        {
            if (_HelpGrid == null) return;
            _HelpGrid.AddRow(
                new Markup($"  [green]{Markup.Escape(command)}[/]"),
                new Markup($"[dim]{Markup.Escape(description)}[/]"));
        }

        /// <summary>
        /// Render the full grouped command menu shown for `armada`, `armada help`, `armada --help`, `-h`, `/?`, and `-?`.
        /// </summary>
        private static void PrintHelp()
        {
            AnsiConsole.MarkupLine("[dim]Usage:[/] armada <command> [[options]]");
            AnsiConsole.MarkupLine("[dim]Per-command help:[/] armada <command> --help   (also -h, /?, -?)");

            _HelpGrid = new Grid();
            _HelpGrid.AddColumn(new GridColumn().NoWrap().PadRight(2));
            _HelpGrid.AddColumn(new GridColumn().PadRight(0));

            HelpHeading("Common");
            HelpRow("go \"<task>\"", "Dispatch a task (--captain, --login, --runtime, --strategy)");
            HelpRow("status [--all]", "System status dashboard (--all for everything)");
            HelpRow("status --work [--all]", "Open work: state, place, reason and next step of each mission");
            HelpRow("watch [--interval N]", "Live-updating status dashboard");
            HelpRow("inbox [--critical]", "Items awaiting your attention");
            HelpRow("inbox answer <id> <option>", "Answer an item as armada inbox listed it (--reason, --choice, --current)");
            HelpRow("inbox snooze <id>", "Hide an item for a while (--minutes)");
            HelpRow("log <captain> [--follow]", "Tail a captain's output log");
            HelpRow("diff <mission>", "Show a mission's code changes");
            HelpRow("doctor", "Check system health and report issues");
            HelpRow("tui [--profile NAME]", "Open the terminal UI (also --server URL)");
            HelpRow("health [--evaluate]", "Show vessel health (dependencies, tests, branches)");

            HelpHeading("Missions (armada mission ...)");
            HelpRow("mission list", "List missions");
            HelpRow("mission show <id|name>", "Show mission details");
            HelpRow("mission create", "Create a standalone mission (--employee, --duty, --mode, --runtime, --login)");
            HelpRow("mission cancel <id>", "Cancel a mission");
            HelpRow("mission restart <id>", "Restart a failed mission (edit instructions)");
            HelpRow("mission retry <id>", "Retry a failed mission as it was defined");
            HelpRow("mission retry-landing <id>", "Land finished work that has not landed");
            HelpRow("mission failure <id>", "Show the mission's black box entry (--brief)");
            HelpRow("mission lint-brief", "Lint a mission brief before dispatch (--brief-file, --vessel)");
            HelpRow("mission selection <id>", "Captain selection: summary, --history, or --preview");
            HelpRow("mission selection-recovery <id>", "Allow audited selection recovery (--allow-fallback, --reason)");
            HelpRow("mission attempts <id>", "Attempts, repairs and tier-ups");

            HelpHeading("Voyages (armada voyage ...)");
            HelpRow("voyage list", "List all voyages");
            HelpRow("voyage show <id|name>", "Show voyage details");
            HelpRow("voyage create", "Launch a voyage with missions (--employee, --duty, --captain, --login, --runtime)");
            HelpRow("voyage cancel <id>", "Cancel a voyage and its pending missions");
            HelpRow("voyage retry <id>", "Retry failed missions in a voyage");
            HelpRow("voyage failure <id>", "Show the voyage's black box entry");
            HelpRow("voyage cascade <id>", "Which failure took the voyage's other missions down");

            HelpHeading("Black box (armada blackbox ...)");
            HelpRow("blackbox show <id> [--brief]", "Failure record of a mission, voyage, or entry (--brief | pbcopy)");
            HelpRow("blackbox list", "List failures (--vessel, --triage, --since 30d, ...)");
            HelpRow("blackbox objects <id>", "List an entry's evidence objects");
            HelpRow("blackbox cat <id> <name>", "Print an evidence object (--offset, --length)");
            HelpRow("blackbox download <id>", "Download an entry as a .zip (-o file.zip)");
            HelpRow("blackbox recover <id> <path>", "Dry run a recovery path (--execute to run it)");
            HelpRow("blackbox resolve <id>", "Resolve an entry (--resolution, --note, --link)");
            HelpRow("blackbox note <id> \"<text>\"", "Add a note to an entry");
            HelpRow("blackbox pin|unpin|delete <id...>", "Pin, unpin, or delete entries");
            HelpRow("blackbox purge [filters]", "Purge by filter (dry run unless --execute)");
            HelpRow("blackbox gc [--dry-run]", "Run black box garbage collection");
            HelpRow("blackbox retention", "Retention policy, usage, and GC runs");
            HelpRow("blackbox storage status|migrate", "Storage target health, or migrate --to <target>");
            HelpRow("blackbox storage migration <id>", "Show a storage migration job");
            HelpRow("blackbox bundle [-o bundle.md]", "Maintainer bundle of entries by fingerprint");
            HelpRow("blackbox backfill [--since 30d]", "Record entries for past failures");
            HelpRow("blackbox export-fixture <id>", "Write a sanitized regression fixture");
            HelpRow("blackbox timeline <id>", "Combined timeline of an entry (--newest-first)");
            HelpRow("blackbox diff <id> <otherId>", "What changed between two attempts");
            HelpRow("blackbox nearby <id>", "Successful landings near a failure on the same files");
            HelpRow("blackbox cascade <voyageId>", "Voyage cascade graph (alias of voyage cascade)");
            HelpRow("blackbox recovery-stats", "Recovery path success rates (--rule, --vessel)");
            HelpRow("blackbox gaps", "Armada resilience gaps by fingerprint (--vessel, --phase, --since)");

            HelpHeading("Fleet actions (armada action ...)");
            HelpRow("action list [--runs]", "List fleet actions (or their runs)");
            HelpRow("action run", "Run a fleet action over vessels");
            HelpRow("action status <run>", "Show a fleet action run and its targets");
            HelpRow("action cancel <run>", "Cancel a fleet action run");

            HelpHeading("Backlog (armada backlog ...)");
            HelpRow("backlog list", "List backlog items");
            HelpRow("backlog show <id|title>", "Show a backlog item");
            HelpRow("backlog create", "Create a backlog item");
            HelpRow("backlog update <id>", "Update a backlog item");
            HelpRow("backlog delete <id>", "Delete a backlog item");
            HelpRow("backlog reorder <id>", "Change a backlog item's rank");

            HelpHeading("Playbooks (armada playbook ...)");
            HelpRow("playbook list", "List reusable markdown playbooks");
            HelpRow("playbook show <id|file>", "Show a playbook");
            HelpRow("playbook add", "Create a new playbook");
            HelpRow("playbook remove <id|file>", "Delete a playbook");

            HelpHeading("Vessels (armada vessel ...)");
            HelpRow("vessel list", "List all vessels (repositories)");
            HelpRow("vessel add", "Register a new vessel");
            HelpRow("vessel remove <id|name>", "Decommission a vessel");
            HelpRow("vessel import <paths...>", "Discover repositories and import them as vessels (--root)");
            HelpRow("vessel history <id|name>", "Commit history by day (--before, --all, --verbose)");
            HelpRow("vessel history <id|name> --heatmap", "Commit activity heatmap for the last year (--from/--to)");
            HelpRow("vessel update <id|name>", "Change settings (--serialize-overlapping-missions)");
            HelpRow("vessel overlap-preview <id|name>", "Preview a brief's overlaps and lint (--brief-file)");
            HelpRow("vessel reservations <id|name>", "Soft directory reservations of active missions");
            HelpRow("vessel doctor <id|name>", "Recurring black box configuration recommendations");

            HelpHeading("Captains (armada captain ...)");
            HelpRow("captain list", "List all captains (agents)");
            HelpRow("captain add", "Recruit a new captain");
            HelpRow("captain update <id>", "Update an existing captain");
            HelpRow("captain stop <id|name>", "Recall a captain");
            HelpRow("captain remove <id|name>", "Remove a captain");

            HelpHeading("Freezes and guards");
            HelpRow("freeze tenant --cancel", "Stop all work and hold the rest");
            HelpRow("freeze <employee|subtree|lineage> <id>", "Hold part of the work (--reason, --cancel, --dry-run)");
            HelpRow("freeze list", "What is frozen and what it holds");
            HelpRow("unfreeze <id>", "Release a freeze; held work starts again");
            HelpRow("unfreeze <id> --limit <n> | --close", "Settle a guard's freeze: go on up to a limit, or cancel the rest");
            HelpRow("guard show", "Limits that stop runaway work, and where each comes from");
            HelpRow("guard explain [guard]", "What a guard does and how much is used (--employee, --lineage)");
            HelpRow("guard events", "What the guards stopped (--guard, --employee, --lineage)");
            HelpRow("guard set <limit> <value>", "Change a limit (--off, --on, --default, --employee)");
            HelpRow("budget set <scope> [id]", "Limit what work uses (--tokens, --cost or --allowance; --period; --action)");
            HelpRow("budget list", "The budgets you set and how much is used");
            HelpRow("budget clear <id>", "Remove a budget");
            HelpRow("insights <view>", "How the organization does: attention, people, capacity and more (--range, --table, --csv)");
            HelpRow("insights status", "How fresh the numbers are (also: rollup, time-zone)");
            HelpRow("usage --by <what>", "Tokens and API-equivalent cost by employee, subtree, executive, lineage or login");
            HelpRow("lineage list", "What each piece of work caused");
            HelpRow("lineage show <id>", "Its missions and the freeze that holds it");
            HelpRow("lineage retro <id>", "What it took, from start to close");
            HelpRow("a2a tasks [id]", "Work managers assigned to their reports (--status, --employee)");

            HelpHeading("Questions, findings and messages");
            HelpRow("finding list | show | dispose | verify", "What employees found wrong with each other's work");
            HelpRow("dispute list", "Findings two employees disagree about; a person or a manager decides");
            HelpRow("question answer | dismiss <id>", "Answer a conversation card (--option, --text, --conversation)");
            HelpRow("escalation list | answer <id>", "Questions employees could not settle");
            HelpRow("consult list", "Questions employees asked each other");
            HelpRow("message", "Messages between you and employees");
            HelpRow("report", "Reports employees file");
            HelpRow("brief", "What an executive reports to its owner");
            HelpRow("order", "Standing orders: what an employee looks after, and when it wakes");
            HelpRow("wake", "Wakes of standing orders, and one-time wakes (schedule, cancel)");
            HelpRow("trigger", "What starts work on a webhook, an event or a GitHub delivery");
            HelpRow("notify", "Addresses Armada posts events to");
            HelpRow("chat connection | link | person | post | manifest", "Slack and Microsoft Teams: connect them, link channels and your own account");

            HelpHeading("Publishing and secrets");
            HelpRow("release start <vessel> --dry-run", "What a release would publish, and what is missing");
            HelpRow("release start <vessel>", "Start one; a person approves the version (release approve <id>)");
            HelpRow("release status <id>", "Where a release is and what it waits for (also list, retry, cancel, withdraw, settle, audit)");
            HelpRow("registry list|add|update|remove|probe", "Where packages go, and how their keys stand");
            HelpRow("secret add|replace|list|remove <name>", "The vault: values stay encrypted and are never listed");
            HelpRow("secret grant <secret> --employee <name>", "Who may use it, and where (--preview; also grants, revoke, uses)");
            HelpRow("deps show <fleet>", "Which repositories use what another one publishes (--scan)");
            HelpRow("toolchain list", "The tools each computer has for building and publishing (--probe)");

            HelpHeading("Runtime logins (armada runtime-login ...)");
            HelpRow("runtime-login list", "Vendor accounts captains run as (--runtime, --status)");
            HelpRow("runtime-login show <id|name>", "Login, usage and bound captains");
            HelpRow("runtime-login add <name>", "Add a login and print its sign-in commands");
            HelpRow("runtime-login update <id|name>", "Rename, change directory, cap or reactivate");
            HelpRow("runtime-login remove <id|name>", "Remove (--replacement <login> or --unbind)");
            HelpRow("runtime-login verify <id|name>", "Probe the login on its host now");
            HelpRow("runtime-login sign-in <id|name>", "Print the sign-in commands for its host");
            HelpRow("runtime-login discover", "Untracked logins on a host (--harbor)");
            HelpRow("runtime-login adopt <name>", "Track a discovered login and verify it");
            HelpRow("runtime-login import <id|name>", "Copy the host's current login (or --file) into it");
            HelpRow("runtime-login set-key <id|name>", "Set an API key from standard input");
            HelpRow("runtime-login drain <id|name>", "Stop new missions on the login");
            HelpRow("runtime-login open-terminal <id|name>", "Open a sign-in terminal on the login's host");

            HelpHeading("Employees and model profiles");
            HelpRow("employee list", "List employees");
            HelpRow("employee show <name>", "Captain priorities, tier-up ladder and track record");
            HelpRow("employee priorities <name>", "Replace captain priorities (--priority, --clear) or --strategy");
            HelpRow("employee stage-time <name>", "Show or set the stage time budget and timeouts");
            HelpRow("employee ladder <name>", "Show or replace the tier-up ladder (--rung, --clear)");
            HelpRow("employee revisions <name>", "List the revisions of an employee, or read one (--number, --diff)");
            HelpRow("employee say <name> <message>", "Talk to any employee (--vessel, --conversation, --follow)");
            HelpRow("employee rollback <name> <number>", "Restore an earlier revision (--reason, --evidence)");
            HelpRow("employee memory list <name>", "An employee's notes (--reads, --pinned, --scope, --key)");
            HelpRow("employee memory add <name>", "Write a note (--content, --scope, --key, --pin, --untrusted)");
            HelpRow("employee memory show|update|pin|unpin|remove <name> <id>", "Read, change, pin, unpin or delete a note");
            HelpRow("executive create <name>", "Create an executive (--start, --vessel, --fleet, --captain, --dry-run)");
            HelpRow("executive list | show | retire <name>", "The executives, one of them, or retire one (--successor)");
            HelpRow("executive say <name> <message>", "Talk to an executive (--conversation, --folder, --follow)");
            HelpRow("executive conversations <name>", "Its conversations (--search, --archived, --shared, --folder, --unfiled)");
            HelpRow("executive folders list <name>", "Your conversation folders, as a tree with their IDs");
            HelpRow("executive folders create <name> <folder-name>", "Make a folder (--parent)");
            HelpRow("executive folders update <name> <folder>", "Rename, move, open or close one (--name, --parent, --top, --before, --last, --collapse, --expand)");
            HelpRow("executive folders delete <name> <folder>", "Delete a folder and what is in it (--keep-conversations, --yes)");
            HelpRow("executive folders move <name> <conversation>...", "Move conversations (--to, --out, --before, --last)");
            HelpRow("executive members list|add|remove <name>", "The people of its office (--can-approve)");
            HelpRow("authority show <employee>", "What an employee may do without asking");
            HelpRow("authority grant <employee> <kind>", "Grant authority (--scope, --delegable, --days, --dry-run)");
            HelpRow("authority revoke <employee> <item>", "Take an authority item away");
            HelpRow("auto-approve list", "Whether employees' requests to run or store commands are approved at once");
            HelpRow("auto-approve on", "Approve them at once in your name (--employee, --team or --everyone; --store-commands, --check-commands, --fleet-action-commands)");
            HelpRow("auto-approve revoke <id>", "Stop approving them at once");
            HelpRow("audit agents", "What employees did, and what allowed it (--employee, --lineage, --decision)");
            HelpRow("org tree [name]", "Who reports to whom (--include-retired)");
            HelpRow("org export [name]", "The organization as a manifest (--out FILE)");
            HelpRow("org apply <file>", "Apply a manifest (--dry-run, --reason, --grant-authority)");
            HelpRow("org revert <id>", "Undo a manifest apply");
            HelpRow("org advice [name]", "Advice about the organization (--kind)");
            HelpRow("pipeline stage-target <pipeline> [order]", "Show or set who runs a stage (--captain, --login, --runtime, --clear)");
            HelpRow("model-profile list", "List model profiles (tier, served context)");
            HelpRow("model-profile show <id>", "Context, tier, recovery policy and timeouts");
            HelpRow("model-profile update <id>", "Change tier, recovery policy or timeouts");

            HelpHeading("More employees and work (armada <command> --help)");
            HelpRow("employee-template", "The job descriptions employees are hired from");
            HelpRow("agent-card", "What an employee says about itself to other agents");
            HelpRow("directory", "Find employees by duty, skill, tag or words");
            HelpRow("remote", "Agents outside Armada, hired as employees");
            HelpRow("trial", "Trials and shadow runs of changed employees");
            HelpRow("plan", "Check a draft plan before it is dispatched");
            HelpRow("artifact", "Files that are not commits");
            HelpRow("scratch", "Directories of missions without a repository");
            HelpRow("toolserver", "MCP servers employees may be given");

            HelpHeading("Battery and gate (armada battery ...)");
            HelpRow("battery runs", "List battery runs (--status, --captain)");
            HelpRow("battery cancel <run>", "Cancel a battery run (--reason)");
            HelpRow("battery reviewers", "Measure what your reviewers catch (--employee, --captain, --runs, --dry-run)");
            HelpRow("battery minimum", "What a reviewer must have found (--economy, --standard, --premium)");
            HelpRow("battery report [id]", "Latest reliability gate report, or one by ID");

            HelpHeading("Fleets (armada fleet ...)");
            HelpRow("fleet list", "List all fleets (groups of repos)");
            HelpRow("fleet add", "Create a new fleet");
            HelpRow("fleet remove <id|name>", "Remove a fleet");

            HelpHeading("Server (armada server ...)");
            HelpRow("server start", "Start the Admiral server");
            HelpRow("server status", "Check Admiral server health");
            HelpRow("server stop", "Stop the Admiral server");
            HelpRow("server restart", "Restart the Admiral server");

            HelpHeading("Configuration (armada config ...)");
            HelpRow("config show", "Display current settings");
            HelpRow("config set <key> <value>", "Set a configuration value");
            HelpRow("config init", "Interactive setup (optional; config auto-initializes)");

            HelpHeading("Signing in");
            HelpRow("login | logout | whoami", "Sign in to the Admiral, sign out, or see who you are");
            HelpRow("password", "Change your own password, typed at a prompt");
            HelpRow("token", "Tokens for scripts, Harbors and agent harnesses");

            HelpHeading("Remote Admirals (armada profile ...)");
            HelpRow("profile list", "List saved Admiral profiles and the active target");
            HelpRow("profile add <name>", "Save a remote Admiral (--server <url>, --token, --use)");
            HelpRow("profile use <name>", "Switch the active target ('local' for this machine)");
            HelpRow("profile remove <name>", "Remove a profile and its stored token");

            HelpHeading("MCP integration (armada mcp ...)");
            HelpRow("mcp install", "Configure MCP for Claude Code, Codex, Gemini, Cursor, Mux");
            HelpRow("mcp remove", "Remove MCP integration from those clients");
            HelpRow("mcp stdio", "Bridge a client's stdio to the Admiral's MCP endpoint");

            HelpHeading("Danger zone");
            HelpRow("reset", "Destructively reset all Armada data back to zero");

            HelpHeading("Global options");
            HelpRow("--help, -h, /?, -?", "Show help (top-level or per-command)");
            HelpRow("--version", "Show the Armada version");
            HelpRow("--server <url>", "Talk to this Admiral (or ARMADA_SERVER_URL)");
            HelpRow("--token <bearer>", "Credential for it (or ARMADA_TOKEN)");
            HelpRow("--profile <name>", "Use a saved profile ('local' for this machine)");

            AnsiConsole.Write(_HelpGrid);
            _HelpGrid = null;

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[dim]Docs:[/] https://github.com/jchristn/Armada");
            AnsiConsole.WriteLine();
        }

        /// <summary>
        /// Register every Armada CLI command and branch. Shared by <see cref="Main"/> and
        /// <see cref="DescribeCommandModelXml"/> so the API surface file describes exactly what ships.
        /// </summary>
        /// <param name="config">Spectre configurator.</param>
        public static void ConfigureCommands(IConfigurator config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            config.SetApplicationName("armada");
            config.SetApplicationVersion(Constants.ProductVersion);
            config.SetExceptionHandler(HelmErrorHandler.Handle);
            // Unknown options and stray arguments are errors, so a typo such as --bogus is never silently ignored.
            config.UseStrictParsing();

            // --- Common commands (top-level, used most often) ---
            config.AddCommand<GoCommand>("go")
                .WithDescription("Dispatch a task in natural language")
                .WithExample("go", "\"Add input validation to signup\"")
                .WithExample("go", "\"Fix login bug\"", "--repo", ".")
                .WithExample("go", "\"Update dependencies\"", "--runtime", "claude", "--strategy", "lowest-usage");

            config.AddCommand<StatusCommand>("status")
                .WithDescription("Show status dashboard (contextual to current repo)")
                .WithExample("status")
                .WithExample("status", "--all")
                .WithExample("status", "--work");

            config.AddCommand<WatchCommand>("watch")
                .WithDescription("Live-updating status dashboard")
                .WithExample("watch")
                .WithExample("watch", "--interval", "2");

            config.AddCommand<LogCommand>("log")
                .WithDescription("Tail a captain's output log")
                .WithExample("log", "captain-1")
                .WithExample("log", "captain-1", "--follow");

            config.AddCommand<DiffCommand>("diff")
                .WithDescription("Show diff of a mission's changes")
                .WithExample("diff", "msn_abc123")
                .WithExample("diff", "\"Add validation\"");

            config.AddCommand<DoctorCommand>("doctor")
                .WithDescription("Check system health and report issues");

            config.AddCommand<TuiCommand>("tui")
                .WithDescription("Open the Armada terminal UI")
                .WithExample("tui")
                .WithExample("tui", "--server", "http://127.0.0.1:7890")
                .WithExample("tui", "--profile", "work");

            config.AddBranch("inbox", inbox =>
            {
                inbox.SetDescription("Show items awaiting your attention, grouped as Needs You groups them, and answer them");
                inbox.SetDefaultCommand<InboxCommand>();
                inbox.AddExample("inbox", "--critical");
                inbox.AddExample("inbox", "--snoozed");
                inbox.AddCommand<InboxAnswerCommand>("answer")
                    .WithDescription("Answer an item of any kind with one of its options")
                    .WithExample("inbox", "answer", "aap_abc123", "approve")
                    .WithExample("inbox", "answer", "aap_abc123", "deny", "--reason", "\"not this week\"")
                    .WithExample("inbox", "answer", "msn_abc123,msn_def456", "restart");
                inbox.AddCommand<InboxSnoozeCommand>("snooze")
                    .WithDescription("Hide an item from you for a while")
                    .WithExample("inbox", "snooze", "aap_abc123", "--minutes", "60");
            });

            config.AddCommand<HealthCommand>("health")
                .WithDescription("Show vessel health (outdated dependencies, tests, branches, divergence)")
                .WithExample("health")
                .WithExample("health", "--status", "Fail")
                .WithExample("health", "--fleet", "flt_abc123", "--evaluate");

            config.AddCommand<ResetCommand>("reset")
                .WithDescription("Destructively reset all Armada data back to zero");

            // --- Entity management ---
            config.AddBranch("mission", mission =>
            {
                mission.SetDescription("Manage missions (tasks)");
                mission.AddCommand<MissionListCommand>("list")
                    .WithDescription("List missions");
                mission.AddCommand<MissionCreateCommand>("create")
                    .WithDescription("Create a new mission")
                    .WithExample("mission", "create", "\"Audit the parser\"", "--vessel", "my-repo", "--duty", "Judge", "--mode", "Audit");
                mission.AddCommand<MissionAssignmentCommand>("assignment")
                    .WithDescription("Explain why this employee runs a mission on this captain")
                    .WithExample("mission", "assignment", "msn_example");
                mission.AddCommand<MissionSelectionCommand>("selection")
                    .WithDescription("Inspect captain selection, history or a read-only preview")
                    .WithExample("mission", "selection", "msn_example", "--history", "--json");
                mission.AddCommand<MissionSelectionRecoveryCommand>("selection-recovery")
                    .WithDescription("Set audited captain-selection recovery permissions for a Pending mission")
                    .WithExample("mission", "selection-recovery", "msn_example", "--allow-fallback", "--reason", "\"Preferred captain offline\"");
                mission.AddCommand<MissionShowCommand>("show")
                    .WithDescription("Show mission details (accepts name or ID)");
                mission.AddCommand<MissionAttemptsCommand>("attempts")
                    .WithDescription("Show a mission's attempts, failure kinds, repairs and tier-ups")
                    .WithExample("mission", "attempts", "msn_example");
                mission.AddCommand<MissionCancelCommand>("cancel")
                    .WithDescription("Cancel a mission");
                mission.AddCommand<MissionRestartCommand>("restart")
                    .WithDescription("Restart a failed mission, or a stage held over its budget (with optional instruction, budget or captain changes)");
                mission.AddCommand<MissionRetryCommand>("retry")
                    .WithDescription("Retry a failed mission (starts it again as it was defined)");
                mission.AddCommand<MissionRetryLandingCommand>("retry-landing")
                    .WithDescription("Retry the landing of finished work that has not landed (WorkProduced or LandingFailed)")
                    .WithExample("mission", "retry-landing", "msn_abc123");
                mission.AddCommand<MissionFailureCommand>("failure")
                    .WithDescription("Show the mission's black box entry (alias of blackbox show)")
                    .WithExample("mission", "failure", "msn_abc123", "--brief");
                mission.AddCommand<MissionLintBriefCommand>("lint-brief")
                    .WithDescription("Lint a mission brief (warnings only)")
                    .WithExample("mission", "lint-brief", "--brief-file", "brief.md", "--vessel", "my-repo");
            });

            config.AddBranch("voyage", voyage =>
            {
                voyage.SetDescription("Manage voyages (batches of missions)");
                voyage.AddCommand<VoyageListCommand>("list")
                    .WithDescription("List all voyages");
                voyage.AddCommand<VoyageCreateCommand>("create")
                    .WithDescription("Launch a new voyage with missions");
                voyage.AddCommand<VoyageShowCommand>("show")
                    .WithDescription("Show voyage details (accepts name or ID)");
                voyage.AddCommand<VoyageWhyCommand>("why")
                    .WithDescription("Explain why a voyage is not finished: every blocker and what to do about it")
                    .WithExample("voyage", "why", "vyg_abc123");
                voyage.AddCommand<VoyageTreeCommand>("tree")
                    .WithDescription("Show a voyage's missions as a tree of parents, children and stages")
                    .WithExample("voyage", "tree", "vyg_abc123");
                voyage.AddCommand<VoyageCancelCommand>("cancel")
                    .WithDescription("Cancel a voyage");
                voyage.AddCommand<VoyageRetryCommand>("retry")
                    .WithDescription("Retry failed missions in a voyage");
                voyage.AddCommand<VoyageFailureCommand>("failure")
                    .WithDescription("Show the voyage's black box entry (alias of blackbox show)")
                    .WithExample("voyage", "failure", "vyg_abc123");
                voyage.AddCommand<BlackBoxCascadeCommand>("cascade")
                    .WithDescription("Show which failure in a voyage took the others down")
                    .WithExample("voyage", "cascade", "vyg_abc123");
            });

            config.AddBranch("blackbox", blackbox =>
            {
                blackbox.SetDescription("Mission and voyage black box: failure records, briefs, evidence, and recovery");
                blackbox.AddCommand<BlackBoxShowCommand>("show")
                    .WithDescription("Show the black box entry of a mission, voyage, or entry ID")
                    .WithExample("blackbox", "show", "msn_abc123")
                    .WithExample("blackbox", "show", "msn_abc123", "--brief")
                    .WithExample("blackbox", "show", "bbx_abc123", "--json");
                blackbox.AddCommand<BlackBoxListCommand>("list")
                    .WithDescription("List black box entries, newest first")
                    .WithExample("blackbox", "list", "--vessel", "vsl_abc123", "--triage", "ArmadaDefect", "--since", "30d");
                blackbox.AddCommand<BlackBoxObjectsCommand>("objects")
                    .WithDescription("List an entry's evidence objects");
                blackbox.AddCommand<BlackBoxCatCommand>("cat")
                    .WithDescription("Print an evidence object (or a byte range) to stdout")
                    .WithExample("blackbox", "cat", "bbx_abc123", "evidence/git-status.txt", "--offset", "0", "--length", "65536");
                blackbox.AddCommand<BlackBoxDownloadCommand>("download")
                    .WithDescription("Download an entry as a .zip")
                    .WithExample("blackbox", "download", "bbx_abc123", "-o", "failure.zip");
                blackbox.AddCommand<BlackBoxRecoverCommand>("recover")
                    .WithDescription("Run a recovery path (dry run unless --execute)")
                    .WithExample("blackbox", "recover", "bbx_abc123", "rp1")
                    .WithExample("blackbox", "recover", "bbx_abc123", "rp1", "--execute");
                blackbox.AddCommand<BlackBoxResolveCommand>("resolve")
                    .WithDescription("Resolve an entry")
                    .WithExample("blackbox", "resolve", "bbx_abc123", "--resolution", "Resolved", "--note", "\"Fixed the checkout\"");
                blackbox.AddCommand<BlackBoxNoteCommand>("note")
                    .WithDescription("Add a note to an entry")
                    .WithExample("blackbox", "note", "bbx_abc123", "\"Checked the dock by hand\"");
                blackbox.AddCommand<BlackBoxPinCommand>("pin")
                    .WithDescription("Pin entries (kept by garbage collection)");
                blackbox.AddCommand<BlackBoxUnpinCommand>("unpin")
                    .WithDescription("Unpin entries");
                blackbox.AddCommand<BlackBoxDeleteCommand>("delete")
                    .WithDescription("Delete entries and their evidence");
                blackbox.AddCommand<BlackBoxPurgeCommand>("purge")
                    .WithDescription("Purge entries by filter (dry run unless --execute)")
                    .WithExample("blackbox", "purge", "--vessel", "vsl_abc123", "--before", "2026-09-01")
                    .WithExample("blackbox", "purge", "--vessel", "vsl_abc123", "--before", "2026-09-01", "--execute");
                blackbox.AddCommand<BlackBoxGcCommand>("gc")
                    .WithDescription("Run garbage collection now (--dry-run reports what would go)")
                    .WithExample("blackbox", "gc", "--dry-run");
                blackbox.AddCommand<BlackBoxRetentionCommand>("retention")
                    .WithDescription("Show the retention policy, usage, and garbage collection runs");
                blackbox.AddBranch("storage", storage =>
                {
                    storage.SetDescription("Black box storage target");
                    storage.AddCommand<BlackBoxStorageStatusCommand>("status")
                        .WithDescription("Show the storage target, health, and usage");
                    storage.AddCommand<BlackBoxStorageMigrateCommand>("migrate")
                        .WithDescription("Migrate objects to another storage target")
                        .WithExample("blackbox", "storage", "migrate", "--to", "Disk");
                    storage.AddCommand<BlackBoxStorageMigrationCommand>("migration")
                        .WithDescription("Show a storage migration job");
                });
                blackbox.AddCommand<BlackBoxBundleCommand>("bundle")
                    .WithDescription("Build the maintainer bundle (up to 50 entries by fingerprint)")
                    .WithExample("blackbox", "bundle", "--triage", "ArmadaDefect", "-o", "bundle.md");
                blackbox.AddCommand<BlackBoxBackfillCommand>("backfill")
                    .WithDescription("Backfill entries for past failures")
                    .WithExample("blackbox", "backfill", "--since", "30d");
                blackbox.AddCommand<BlackBoxExportFixtureCommand>("export-fixture")
                    .WithDescription("Export an entry as a sanitized regression fixture")
                    .WithExample("blackbox", "export-fixture", "bbx_abc123", "--name", "land-003-example");
                blackbox.AddCommand<BlackBoxTimelineCommand>("timeline")
                    .WithDescription("Show an entry's combined timeline (oldest first)")
                    .WithExample("blackbox", "timeline", "bbx_abc123", "--max-results", "50");
                blackbox.AddCommand<BlackBoxDiffCommand>("diff")
                    .WithDescription("Show what changed between two entries")
                    .WithExample("blackbox", "diff", "bbx_abc123", "bbx_def456");
                blackbox.AddCommand<BlackBoxNearbyCommand>("nearby")
                    .WithDescription("List the successful landings near a failure that touched the same files");
                blackbox.AddCommand<BlackBoxCascadeCommand>("cascade")
                    .WithDescription("Show a voyage's cascade graph (alias of voyage cascade)")
                    .WithExample("blackbox", "cascade", "vyg_abc123");
                blackbox.AddCommand<BlackBoxRecoveryStatsCommand>("recovery-stats")
                    .WithDescription("Show recovery path success rates")
                    .WithExample("blackbox", "recovery-stats", "--rule", "BBX-LAND-001");
                blackbox.AddCommand<BlackBoxGapsCommand>("gaps")
                    .WithDescription("List Armada resilience gaps (handoff and landing failures triaged ArmadaDefect, by fingerprint)")
                    .WithExample("blackbox", "gaps", "--phase", "Landing", "--since", "30d");
            });

            config.AddBranch("battery", battery =>
            {
                battery.SetDescription("Fixture battery runs");
                battery.AddCommand<BatteryRunsCommand>("runs")
                    .WithDescription("List battery runs (--status, --captain)");
                battery.AddCommand<BatteryCancelCommand>("cancel")
                    .WithDescription("Cancel a battery run (cancels its open mission, releases its dock)")
                    .WithExample("battery", "cancel", "bat_example", "--reason", "\"Wrong pack\"");
                battery.AddCommand<BatteryReviewersCommand>("reviewers")
                    .WithDescription("Measure which planted defects the employees that check work catch. Shows what runs, then asks")
                    .WithExample("battery", "reviewers", "--dry-run")
                    .WithExample("battery", "reviewers", "--employee", "\"Code Reviewer\"", "--runs", "5");
                battery.AddCommand<BatteryMinimumCommand>("minimum")
                    .WithDescription("Show or set the share of planted defects a reviewer must have found, by tier of the work")
                    .WithExample("battery", "minimum")
                    .WithExample("battery", "minimum", "--premium", "80", "--economy", "off");
                battery.AddCommand<BatteryReportCommand>("report")
                    .WithDescription("Show the latest reliability gate report (or one by ID)")
                    .WithExample("battery", "report")
                    .WithExample("battery", "report", "gate-example");
            });

            config.AddBranch("executive", executive =>
            {
                executive.SetDescription("Executives: the employees people talk to, with authority a person gives them");
                executive.AddCommand<ExecutiveCreateCommand>("create")
                    .WithDescription("Create an executive. It may do nothing without asking unless --start says otherwise")
                    .WithExample("executive", "create", "\"Product\"", "--template", "VpOfProduct")
                    .WithExample("executive", "create", "\"Product\"", "--start", "dispatch", "--vessel", "my-app", "--dry-run");
                executive.AddCommand<ExecutiveListCommand>("list")
                    .WithDescription("List the executives you may talk to");
                executive.AddCommand<ExecutiveShowCommand>("show")
                    .WithDescription("Show an executive and what it may do without asking");
                executive.AddCommand<ExecutiveRetireCommand>("retire")
                    .WithDescription("Retire an executive. Its record and conversations stay");
                executive.AddCommand<ExecutiveConversationsCommand>("conversations")
                    .WithDescription("List your conversations with an executive");
                executive.AddCommand<ExecutiveSayCommand>("say")
                    .WithDescription("Say something to an executive")
                    .WithExample("executive", "say", "Product", "\"What is left for the release?\"", "--follow");
                executive.AddBranch("folders", folders =>
                {
                    folders.SetDescription("Folders for your conversations with an executive. Nobody else sees them");
                    folders.AddCommand<ExecutiveFoldersListCommand>("list")
                        .WithDescription("List your folders as a tree, with counts and IDs");
                    folders.AddCommand<ExecutiveFolderCreateCommand>("create")
                        .WithDescription("Make a folder")
                        .WithExample("executive", "folders", "create", "Product", "\"Docs\"", "--parent", "\"Release 2.1\"");
                    folders.AddCommand<ExecutiveFolderUpdateCommand>("update")
                        .WithDescription("Rename a folder, move it, or show it open or closed")
                        .WithExample("executive", "folders", "update", "Product", "\"Release 2.1/Docs\"", "--top", "--last");
                    folders.AddCommand<ExecutiveFolderDeleteCommand>("delete")
                        .WithDescription("Delete a folder with its subfolders and conversations; --keep-conversations moves them up one level");
                    folders.AddCommand<ExecutiveFolderMoveCommand>("move")
                        .WithDescription("Move conversations into a folder, within it, or out of it")
                        .WithExample("executive", "folders", "move", "Product", "ath_example", "--to", "\"Release 2.1/Docs\"", "--last");
                });
                executive.AddBranch("members", members =>
                {
                    members.SetDescription("The people who may talk to an executive");
                    members.AddCommand<ExecutiveMembersListCommand>("list")
                        .WithDescription("List the members of an office");
                    members.AddCommand<ExecutiveMemberAddCommand>("add")
                        .WithDescription("Let a person talk to an executive; --can-approve lets them answer what it asks");
                    members.AddCommand<ExecutiveMemberRemoveCommand>("remove")
                        .WithDescription("Take a person out of an office");
                });
            });
            config.AddBranch("authority", authority =>
            {
                authority.SetDescription("What employees may do without asking");
                authority.AddCommand<AuthorityShowCommand>("show")
                    .WithDescription("Show what an employee may do without asking, and the items behind it");
                authority.AddCommand<AuthorityGrantCommand>("grant")
                    .WithDescription("Let an employee do something without asking")
                    .WithExample("authority", "grant", "Product", "dispatch", "--scope", "Vessel=my-app", "--dry-run");
                authority.AddCommand<AuthorityRevokeCommand>("revoke")
                    .WithDescription("Take authority back, with everything handed down from it");
            });
            config.AddBranch("auto-approve", autoApprove =>
            {
                autoApprove.SetDescription("Whether employees' requests to run or store commands on your hosts are approved at once (off unless you turn it on)");
                autoApprove.AddCommand<AutoApproveListCommand>("list")
                    .WithDescription("Show whether it is on, for whom, and what it approved");
                autoApprove.AddCommand<AutoApproveOnCommand>("on")
                    .WithDescription("Approve at once, in your name, an employee's requests to run or store commands (asks for your password)")
                    .WithExample("auto-approve", "on", "--employee", "Builder", "--store-commands", "--reason", "Build scripts change often");
                autoApprove.AddCommand<AutoApproveRevokeCommand>("revoke")
                    .WithDescription("Stop approving them at once; they wait for a person again");
            });
            config.AddBranch("audit", audit =>
            {
                audit.SetDescription("Records of what was done");
                audit.AddCommand<AuditAgentsCommand>("agents")
                    .WithDescription("List what employees did, with the authority or approval behind each act");
            });

            config.AddBranch("employee", employee =>
            {
                employee.SetDescription("Employees: who does the work. Their duties, captain priorities, tier-up ladders and revisions");
                employee.AddCommand<EmployeeListCommand>("list")
                    .WithDescription("List employees");
                employee.AddCommand<EmployeeShowCommand>("show")
                    .WithDescription("Show an employee's captain priorities, tier-up ladder and track record");
                employee.AddCommand<EmployeePrioritiesCommand>("priorities")
                    .WithDescription("Replace an employee's captain priorities, or set its selection strategy")
                    .WithExample("employee", "priorities", "\"Software Engineer\"", "--priority", "login=personal", "--priority", "runtime=ClaudeCode", "--strategy", "lowest-usage")
                    .WithExample("employee", "priorities", "\"Code Reviewer\"", "--strategy", "server");
                employee.AddCommand<EmployeeStageTimeCommand>("stage-time")
                    .WithDescription("Show or set an employee's first-response timeout, stage budget and overrun action")
                    .WithExample("employee", "stage-time", "\"Software Engineer\"", "--stage-budget", "30", "--overrun-action", "reroute")
                    .WithExample("employee", "stage-time", "\"Software Engineer\"", "--first-response-timeout", "inherit");
                employee.AddCommand<EmployeeLadderCommand>("ladder")
                    .WithDescription("Show or replace an employee's tier-up ladder")
                    .WithExample("employee", "ladder", "\"Software Engineer\"", "--rung", "model=qwen3.8,tier=Standard", "--rung", "runtime=ClaudeCode,tier=Premium")
                    .WithExample("employee", "ladder", "\"Software Engineer\"", "--clear");
                employee.AddCommand<EmployeeRevisionsCommand>("revisions")
                    .WithDescription("List an employee's revisions, or read one")
                    .WithExample("employee", "revisions", "\"Software Engineer\"")
                    .WithExample("employee", "revisions", "\"Software Engineer\"", "--number", "3")
                    .WithExample("employee", "revisions", "\"Software Engineer\"", "--number", "3", "--diff")
                    .WithExample("employee", "revisions", "\"Software Engineer\"", "--effect");
                employee.AddCommand<EmployeeHireCommand>("hire")
                    .WithDescription("Hire an employee from a template or a definition; --dry-run prints the preview")
                    .WithExample("employee", "hire", "\"Data Analyst\"", "--template", "data-analyst", "--manager", "emp_...", "--dry-run");
                employee.AddCommand<EmployeeInboxCommand>("inbox")
                    .WithDescription("Show what was filed for an employee: notes, assignments, escalations and the rest")
                    .WithExample("employee", "inbox", "Chief", "--state", "Pending");
                employee.AddCommand<EmployeeRollbackCommand>("rollback")
                    .WithDescription("Restore an earlier revision of an employee, as a new revision")
                    .WithExample("employee", "rollback", "\"Software Engineer\"", "3", "--reason", "\"Revision 4 skips the tests\"");
                employee.AddCommand<EmployeeRetuneCommand>("retune")
                    .WithDescription("Change an employee's instructions or duties; --trial or --shadow tries it first, --dry-run shows the diff")
                    .WithExample("employee", "retune", "\"Software Engineer\"", "--instructions-file", "worker.md", "--trial", "--reason", "\"Run the tests first\"")
                    .WithExample("employee", "retune", "\"Software Engineer\"", "--instructions", "\"Use pnpm\"", "--vessel", "vsl_web", "--dry-run");
                employee.AddCommand<EmployeeMoveCommand>("move")
                    .WithDescription("Move an employee, with everyone below it, under another manager; --dry-run shows what it would do")
                    .WithExample("employee", "move", "\"Software Engineer\"", "--manager", "Lead", "--dry-run");
                employee.AddCommand<EmployeeRetireCommand>("retire")
                    .WithDescription("Retire an employee; --dry-run shows its open work and the authority that stops")
                    .WithExample("employee", "retire", "\"Software Engineer\"", "--successor", "Lead", "--dry-run");
                employee.AddCommand<EmployeeRestoreCommand>("restore")
                    .WithDescription("Bring a retired employee back");
                employee.AddCommand<EmployeeSayCommand>("say")
                    .WithDescription("Say something to an employee; --vessel gives a new conversation a vessel to read, and a remote employee gets it as a task")
                    .WithExample("employee", "say", "\"Software Engineer\"", "\"Why do the payment tests fail?\"", "--vessel", "my-app", "--follow");
                employee.AddCommand<EmployeeLockCommand>("lock")
                    .WithDescription("Lock an employee, or fields of it, against retuning")
                    .WithExample("employee", "lock", "\"Code Reviewer\"", "--field", "Ladder", "--reason", "\"Tuned by hand\"");
                employee.AddCommand<EmployeeUnlockCommand>("unlock")
                    .WithDescription("Remove locks from an employee");
                employee.AddCommand<EmployeeExposeCommand>("expose")
                    .WithDescription("Set who outside the tree may reach an employee over A2A")
                    .WithExample("employee", "expose", "\"Code Reviewer\"", "Tenant");

                employee.AddBranch("envelope", envelope =>
                {
                    envelope.SetDescription("An employee's envelopes: the largest task it does reliably, per duty and tier or per captain target");
                    envelope.AddCommand<EmployeeEnvelopeShowCommand>("show")
                        .WithDescription("Show an employee's envelopes, with the measured ones beside them")
                        .WithExample("employee", "envelope", "show", "Engineer");
                    envelope.AddCommand<EmployeeEnvelopeSetCommand>("set")
                        .WithDescription("Set, replace or clear an envelope, or accept the measured one")
                        .WithExample("employee", "envelope", "set", "Engineer", "--duty", "Build", "--tier", "Economy", "--files", "3", "--steps", "12", "--context", "32000")
                        .WithExample("employee", "envelope", "set", "Engineer", "--duty", "Build", "--tier", "Economy", "--accept-measured");
                });
                employee.AddBranch("memory", memory =>
                {
                    memory.SetDescription("An employee's notes: its own, its team's as a manager and its organization's as the root");
                    memory.AddCommand<EmployeeMemoryCommand>("list")
                        .WithDescription("List an employee's notes; with --reads, also what its runs read")
                        .WithExample("employee", "memory", "list", "\"Software Engineer\"", "--reads", "--pinned");
                    memory.AddCommand<EmployeeMemoryCommand>("show")
                        .WithDescription("Show one note, with who wrote it and where it came from")
                        .WithExample("employee", "memory", "show", "\"Software Engineer\"", "mem_abc");
                    memory.AddCommand<EmployeeMemoryCommand>("add")
                        .WithDescription("Write a note into an employee's memory")
                        .WithExample("employee", "memory", "add", "\"Software Engineer\"", "--content", "\"Run the linter before committing\"", "--key", "lint", "--pin")
                        .WithExample("employee", "memory", "add", "CTO", "--scope", "Organization", "--content", "\"Every change needs a test\"");
                    memory.AddCommand<EmployeeMemoryCommand>("update")
                        .WithDescription("Change a note; refused if it moved on since --expected-version")
                        .WithExample("employee", "memory", "update", "\"Software Engineer\"", "mem_abc", "--content", "\"Run lint and tests\"");
                    memory.AddCommand<EmployeeMemoryCommand>("pin")
                        .WithDescription("Pin a note: every prompt of the employees that read it carries it")
                        .WithExample("employee", "memory", "pin", "\"Software Engineer\"", "mem_abc");
                    memory.AddCommand<EmployeeMemoryCommand>("unpin")
                        .WithDescription("Unpin a note")
                        .WithExample("employee", "memory", "unpin", "\"Software Engineer\"", "mem_abc");
                    memory.AddCommand<EmployeeMemoryCommand>("remove")
                        .WithDescription("Delete a note")
                        .WithExample("employee", "memory", "remove", "\"Software Engineer\"", "mem_abc");
                });
                employee.AddBranch("agent-card", card =>
                {
                    card.SetDescription("An employee's Agent Card: what it says about the employee to other agents");
                    card.AddCommand<AgentCardShowCommand>("show")
                        .WithDescription("Show an employee's Agent Card; with --json, the card as an A2A client reads it")
                        .WithExample("employee", "agent-card", "show", "\"Code Reviewer\"");
                    card.AddCommand<AgentCardSetCommand>("set")
                        .WithDescription("Write over an employee's Agent Card")
                        .WithExample("employee", "agent-card", "set", "\"Code Reviewer\"", "--description", "\"Reviews payment changes\"", "--example", "duty-judge=\"Review the retry change\"");
                    card.AddCommand<AgentCardLintCommand>("lint")
                        .WithDescription("Check what an employee's Agent Card lacks")
                        .WithExample("employee", "agent-card", "lint", "\"Code Reviewer\"");
                });
            });

            config.AddBranch("a2a", a2a =>
            {
                a2a.SetDescription("A2A: call any A2A agent, read Agent Cards and directories, and list the work asked of employees");
                a2a.AddCommand<A2AAgentCardCommand>("agent-card")
                    .WithDescription("Read the Agent Card an A2A agent serves")
                    .WithExample("a2a", "agent-card", "https://armada.example.com/a2a/default/code-reviewer");
                a2a.AddCommand<A2ADirectoryCommand>("directory")
                    .WithDescription("List the Agent Cards an Admiral's tenant shows you")
                    .WithExample("a2a", "directory", "https://armada.example.com/a2a/default");
                a2a.AddCommand<A2ASendCommand>("send")
                    .WithDescription("Send a message to an A2A agent")
                    .WithExample("a2a", "send", "\"Code Reviewer\"", "\"Is the retry change safe?\"", "--stream");
                a2a.AddCommand<AgentTasksCommand>("tasks")
                    .WithDescription("List agent tasks, or show one with its history");
                a2a.AddBranch("peer", peer =>
                {
                    peer.SetDescription("Peers: other agent systems that may send tasks to exposed employees");
                    peer.AddCommand<PeerAddCommand>("add")
                        .WithDescription("Register a peer; its credential is shown once")
                        .WithExample("a2a", "peer", "add", "partner", "--duty", "Judge", "--per-hour", "20");
                    peer.AddCommand<PeerListCommand>("list")
                        .WithDescription("List the peers of the tenant");
                    peer.AddCommand<PeerRemoveCommand>("remove")
                        .WithDescription("Remove a peer; its credential stops working at once");
                });
            });

            config.AddBranch("directory", directory =>
            {
                directory.SetDescription("The directory: find employees by duty, skill, tag or words");
                directory.AddCommand<DirectorySearchCommand>("search")
                    .WithDescription("Find employees, with how to reach each")
                    .WithExample("directory", "search", "--duty", "Judge")
                    .WithExample("directory", "search", "payments", "--from", "\"Software Engineer\"");
            });

            config.AddBranch("employee-template", templates =>
            {
                templates.SetDescription("Employee templates: the job descriptions employees are hired from, and the library that ships with Armada");
                templates.AddCommand<EmployeeTemplateListCommand>("list")
                    .WithDescription("List employee templates: the built-in ones, then the tenant's own");
                templates.AddCommand<EmployeeTemplateShowCommand>("show")
                    .WithDescription("Show an employee template with its instructions");
                templates.AddCommand<EmployeeTemplateImportCommand>("import")
                    .WithDescription("Add a template from a role file, or from the library by name")
                    .WithExample("employee-template", "import", "software-engineer")
                    .WithExample("employee-template", "import", "./release-captain.md");
                templates.AddCommand<EmployeeTemplateLibraryCommand>("library")
                    .WithDescription("List the role templates that ship with Armada, in the order a company is hired in");
            });

            config.AddBranch("org", org =>
            {
                org.SetDescription("The organization: who reports to whom, and the connections between teams");
                org.AddCommand<OrgTreeCommand>("tree")
                    .WithDescription("Show who reports to whom, for one employee or for everyone")
                    .WithExample("org", "tree")
                    .WithExample("org", "tree", "CEO", "--json");
                org.AddCommand<OrgConnectCommand>("connect")
                    .WithDescription("Connect the teams under two employees, so that their employees reach each other")
                    .WithExample("org", "connect", "\"Payments lead\"", "\"Platform lead\"", "--reason", "\"Shared billing work\"");
                org.AddCommand<OrgDisconnectCommand>("disconnect")
                    .WithDescription("Remove a team connection")
                    .WithExample("org", "disconnect", "tcn_abc");
                org.AddCommand<OrgExportCommand>("export")
                    .WithDescription("Write the organization, or one subtree, as a manifest (YAML)")
                    .WithExample("org", "export", "--output", "org.yaml")
                    .WithExample("org", "export", "\"Head of Platform\"");
                org.AddCommand<OrgApplyCommand>("apply")
                    .WithDescription("Apply an organization manifest; --dry-run prints what it would do")
                    .WithExample("org", "apply", "org.yaml", "--dry-run")
                    .WithExample("org", "apply", "org.yaml", "--reason", "\"New platform team\"");
                org.AddCommand<OrgRevertCommand>("revert")
                    .WithDescription("Undo a manifest apply")
                    .WithExample("org", "revert", "mfa_abc123");
                org.AddCommand<OrgAdoptCompanyCommand>("adopt-company")
                    .WithDescription("Reorganize the built-in employees into the company structure; --dry-run prints what it would change")
                    .WithExample("org", "adopt-company", "--dry-run")
                    .WithExample("org", "adopt-company", "--yes");
                org.AddCommand<OrgAdviceCommand>("advice")
                    .WithDescription("Show advice about the organization; changes nothing")
                    .WithExample("org", "advice")
                    .WithExample("org", "advice", "--kind", "Idle");
            });

            config.AddBranch("model-profile", profile =>
            {
                profile.SetDescription("Model profiles: tier, recovery policy, timeouts");
                profile.AddCommand<ModelProfileListCommand>("list")
                    .WithDescription("List model profiles");
                profile.AddCommand<ModelProfileShowCommand>("show")
                    .WithDescription("Show a model profile's context, tier, recovery policy and timeouts");
                profile.AddCommand<ModelProfileUpdateCommand>("update")
                    .WithDescription("Change a model profile's tier, recovery policy or timeouts (-1 clears an override)")
                    .WithExample("model-profile", "update", "mdl_example", "--tier", "Standard", "--max-resumes", "2", "--stall-minutes", "20");
            });

            config.AddBranch("action", action =>
            {
                action.SetDescription("Run fleet actions (a command or AI prompt across many vessels)");
                action.AddCommand<ActionListCommand>("list")
                    .WithDescription("List fleet actions (or runs with --runs)");
                action.AddCommand<ActionRunCommand>("run")
                    .WithDescription("Run a fleet action over vessels (--vessel, --fleet)");
                action.AddCommand<ActionStatusCommand>("status")
                    .WithDescription("Show a fleet action run and its targets");
                action.AddCommand<ActionCancelCommand>("cancel")
                    .WithDescription("Cancel a fleet action run");
            });

            config.AddBranch("playbook", playbook =>
            {
                playbook.SetDescription("Manage reusable markdown playbooks");
                playbook.AddCommand<PlaybookListCommand>("list")
                    .WithDescription("List all playbooks");
                playbook.AddCommand<PlaybookAddCommand>("add")
                    .WithDescription("Create a new playbook");
                playbook.AddCommand<PlaybookShowCommand>("show")
                    .WithDescription("Show playbook details (accepts ID or file name)");
                playbook.AddCommand<PlaybookRemoveCommand>("remove")
                    .WithDescription("Delete a playbook (accepts ID or file name)");
            });

            config.AddBranch("backlog", backlog =>
            {
                backlog.SetDescription("Manage backlog items");
                backlog.AddCommand<BacklogListCommand>("list")
                    .WithDescription("List backlog items")
                    .WithExample("backlog", "list")
                    .WithExample("backlog", "list", "--backlog-state", "ReadyForPlanning");
                backlog.AddCommand<BacklogShowCommand>("show")
                    .WithDescription("Show backlog item details (accepts ID or title)")
                    .WithExample("backlog", "show", "obj_abc123");
                backlog.AddCommand<BacklogCreateCommand>("create")
                    .WithDescription("Create a backlog item")
                    .WithExample("backlog", "create", "--title", "\"Improve release rollback\"")
                    .WithExample("backlog", "create", "--title", "\"Import customer incidents\"", "--priority", "P1", "--backlog-state", "ReadyForPlanning");
                backlog.AddCommand<BacklogUpdateCommand>("update")
                    .WithDescription("Update a backlog item")
                    .WithExample("backlog", "update", "obj_abc123", "--owner", "\"delivery-team\"", "--target-version", "\"0.8.1\"");
                backlog.AddCommand<BacklogDeleteCommand>("delete")
                    .WithDescription("Delete a backlog item")
                    .WithExample("backlog", "delete", "obj_abc123");
                backlog.AddCommand<BacklogReorderCommand>("reorder")
                    .WithDescription("Update the rank of a backlog item")
                    .WithExample("backlog", "reorder", "obj_abc123", "--rank", "10");
            });

            config.AddBranch("vessel", vessel =>
            {
                vessel.SetDescription("Manage vessels (repositories)");
                vessel.AddCommand<VesselListCommand>("list")
                    .WithDescription("List all vessels");
                vessel.AddCommand<VesselAddCommand>("add")
                    .WithDescription("Register a new vessel");
                vessel.AddCommand<VesselScaffoldCommand>("scaffold")
                    .WithDescription("Create a new repository from a template or from nothing and register it")
                    .WithExample("vessel", "scaffold", "acme/billing", "--fleet", "backend", "--template", "service", "--dry-run");
                vessel.AddCommand<VesselImportCommand>("import")
                    .WithDescription("Discover repositories and import them as vessels")
                    .WithExample("vessel", "import", "~/Code/my-repo", "--root", "~/Code", "--dry-run");
                vessel.AddCommand<VesselRemoveCommand>("remove")
                    .WithDescription("Decommission a vessel (accepts name or ID)");
                vessel.AddCommand<VesselUpdateCommand>("update")
                    .WithDescription("Update a vessel's settings (accepts name or ID)")
                    .WithExample("vessel", "update", "my-repo", "--serialize-overlapping-missions", "true");
                vessel.AddCommand<VesselOverlapPreviewCommand>("overlap-preview")
                    .WithDescription("Preview a mission's overlaps and brief lint on a vessel (nothing is dispatched)")
                    .WithExample("vessel", "overlap-preview", "my-repo", "--brief-file", "brief.md");
                vessel.AddCommand<VesselConcurrencyCommand>("concurrency")
                    .WithDescription("Show a vessel's voyage slots, waiting missions and slot wait")
                    .WithExample("vessel", "concurrency", "my-repo");
                vessel.AddCommand<VesselReservationsCommand>("reservations")
                    .WithDescription("List a vessel's soft directory reservations");
                vessel.AddCommand<VesselDoctorCommand>("doctor")
                    .WithDescription("List a vessel's recurring black box configuration recommendations")
                    .WithExample("vessel", "doctor", "my-repo", "--window-days", "30");
                vessel.AddCommand<VesselHistoryCommand>("history")
                    .WithDescription("Show a vessel's commit history or activity heatmap (accepts name or ID)")
                    .WithExample("vessel", "history", "my-repo", "--before", "2026-01-01")
                    .WithExample("vessel", "history", "my-repo", "--heatmap");
            });

            config.AddBranch("captain", captain =>
            {
                captain.SetDescription("Manage captains (agents)");
                captain.AddCommand<CaptainListCommand>("list")
                    .WithDescription("List all captains");
                captain.AddCommand<CaptainAddCommand>("add")
                    .WithDescription("Recruit a new captain");
                captain.AddCommand<CaptainUpdateCommand>("update")
                    .WithDescription("Update an existing captain");
                captain.AddCommand<CaptainStopCommand>("stop")
                    .WithDescription("Recall a captain (accepts name or ID)");
                captain.AddCommand<CaptainRemoveCommand>("remove")
                    .WithDescription("Remove a captain (accepts name or ID)");
            });

            config.AddBranch("freeze", freeze =>
            {
                freeze.SetDescription("Hold work until a person releases it");
                freeze.AddCommand<FreezeListCommand>("list")
                    .WithDescription("List freezes with the work they hold");
                freeze.AddCommand<FreezeCommand>("tenant")
                    .WithDescription("Freeze your tenant; with --cancel all running work stops")
                    .WithExample("freeze", "tenant", "--cancel", "--reason", "\"wrong branch\"");
                freeze.AddCommand<FreezeCommand>("server")
                    .WithDescription("Freeze every tenant (global admin)");
                freeze.AddCommand<FreezeCommand>("employee")
                    .WithDescription("Freeze one employee");
                freeze.AddCommand<FreezeCommand>("subtree")
                    .WithDescription("Freeze an employee with everyone below it");
                freeze.AddCommand<FreezeCommand>("lineage")
                    .WithDescription("Freeze everything one piece of work caused");
            });
            config.AddBranch("guard", guard =>
            {
                guard.SetDescription("The limits that stop agents from keeping each other busy");
                guard.AddCommand<GuardShowCommand>("show")
                    .WithDescription("Show every limit and where it comes from");
                guard.AddCommand<GuardSetCommand>("set")
                    .WithDescription("Change a limit for the tenant, or with --employee for an executive's team")
                    .WithExample("guard", "set", "lineageWork", "400")
                    .WithExample("guard", "set", "lineageWork", "--default");
                guard.AddCommand<GuardEventsCommand>("events")
                    .WithDescription("List guard trips, newest first");
                guard.AddCommand<GuardExplainCommand>("explain")
                    .WithDescription("Which limits apply, how much is used, and what happens at the limit")
                    .WithExample("guard", "explain", "--lineage", "lin_abc123");
            });
            config.AddBranch("lineage", lineage =>
            {
                lineage.SetDescription("What one piece of work caused");
                lineage.AddCommand<LineageListCommand>("list")
                    .WithDescription("List lineages");
                lineage.AddCommand<LineageShowCommand>("show")
                    .WithDescription("Show a lineage with its missions and the freeze that holds it");
                lineage.AddCommand<LineageRetroCommand>("retro")
                    .WithDescription("Show what a lineage took, from start to close");
            });
            config.AddBranch("insights", insights =>
            {
                insights.SetDescription("How the organization does, with the interval of every rate");
                insights.AddCommand<InsightsViewCommand>("attention")
                    .WithDescription("What the work took from people")
                    .WithExample("insights", "attention", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("organization")
                    .WithDescription("How the organizations do")
                    .WithExample("insights", "organization", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("people")
                    .WithDescription("A scorecard per employee")
                    .WithExample("insights", "people", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("feedback")
                    .WithDescription("Findings and what became of them")
                    .WithExample("insights", "feedback", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("escalations")
                    .WithDescription("Questions that went up")
                    .WithExample("insights", "escalations", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("guards")
                    .WithDescription("Guards that stopped work")
                    .WithExample("insights", "guards", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("wakes")
                    .WithDescription("Wakes of standing orders")
                    .WithExample("insights", "wakes", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("a2a")
                    .WithDescription("Tasks to and from other teams")
                    .WithExample("insights", "a2a", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("publishing")
                    .WithDescription("Releases and what followed")
                    .WithExample("insights", "publishing", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("capacity")
                    .WithDescription("Seats, allowance and waiting")
                    .WithExample("insights", "capacity", "--range", "30d");
                insights.AddCommand<InsightsViewCommand>("cost")
                    .WithDescription("Tokens and their API-equivalent cost")
                    .WithExample("insights", "cost", "--range", "30d");
                insights.AddCommand<InsightsStatusCommand>("status")
                    .WithDescription("Show how fresh the numbers are, and their time zone");
                insights.AddCommand<InsightsRollupCommand>("rollup")
                    .WithDescription("Count a range of days again")
                    .WithExample("insights", "rollup", "--from", "2026-12-01", "--to", "2026-12-07");
                insights.AddCommand<InsightsTimeZoneCommand>("time-zone")
                    .WithDescription("Set the time zone in which days are counted")
                    .WithExample("insights", "time-zone", "America/Los_Angeles");
            });
            config.AddCommand<UsageCommand>("usage")
                .WithDescription("Show tokens and their API-equivalent cost")
                .WithExample("usage", "--by", "subtree", "--range", "30d");
            config.AddBranch("budget", budget =>
            {
                budget.SetDescription("Limit what work uses; nothing is limited until you set one");
                budget.AddCommand<BudgetListCommand>("list")
                    .WithDescription("List the budgets people set, with how much is used");
                budget.AddCommand<BudgetSetCommand>("set")
                    .WithDescription("Set a budget, or change the limit of one that is there")
                    .WithExample("budget", "set", "tenant", "--cost", "200", "--period", "month", "--action", "warn")
                    .WithExample("budget", "set", "subtree", "emp_abc123", "--tokens", "5000000", "--period", "week", "--action", "freeze");
                budget.AddCommand<BudgetClearCommand>("clear")
                    .WithDescription("Remove a budget");
            });
            config.AddBranch("question", question =>
            {
                question.SetDescription("Answer or dismiss questions in a conversation");
                question.AddCommand<QuestionAnswerCommand>("answer").WithDescription("Answer a question set by ID");
                question.AddCommand<QuestionDismissCommand>("dismiss").WithDescription("Dismiss a question set by ID");
            });
            config.AddBranch("escalation", escalation =>
            {
                escalation.SetDescription("Questions employees could not settle");
                escalation.AddCommand<EscalationListCommand>("list")
                    .WithDescription("List escalations, or show one with its history");
                escalation.AddCommand<EscalationAnswerCommand>("answer")
                    .WithDescription("Answer an escalation");
            });
            config.AddBranch("dispute", dispute =>
            {
                dispute.SetDescription("Findings two employees disagree about");
                dispute.AddCommand<DisputeListCommand>("list")
                    .WithDescription("List disputes, or show both positions of one");
                dispute.AddCommand<DisputeDecideCommand>("decide")
                    .WithDescription("Decide a dispute");
            });
            config.AddBranch("remote", remote =>
            {
                remote.SetDescription("Remote employees: agents outside Armada hired as employees");
                remote.AddCommand<RemoteAddCommand>("add")
                    .WithDescription("Hire an agent outside Armada as a remote employee")
                    .WithExample("remote", "add", "https://agent.example.com", "--duty", "Judge", "--manager", "\"Review lead\"");
                remote.AddCommand<RemoteRefreshCommand>("refresh")
                    .WithDescription("Fetch a remote employee's Agent Card now, and show its changes");
                remote.AddCommand<RemoteAcceptCommand>("accept")
                    .WithDescription("Accept a changed Agent Card, or an agent a peer announced into a tree");
            });
            config.AddBranch("order", order =>
            {
                order.SetDescription("Standing orders: what an employee looks after, and when it wakes");
                order.AddCommand<OrderListCommand>("list")
                    .WithDescription("List standing orders");
                order.AddCommand<OrderShowCommand>("show")
                    .WithDescription("Show a standing order with its latest wakes");
                order.AddCommand<OrderWriteCommand>("create")
                    .WithDescription("Set a standing order on an employee")
                    .WithExample("order", "create", "--employee", "Watcher", "--objective", "\"Keep main green\"", "--min-minutes", "30");
                order.AddCommand<OrderWriteCommand>("update")
                    .WithDescription("Change a standing order; options left out stay as they are");
                order.AddCommand<OrderActCommand>("pause")
                    .WithDescription("Pause a standing order");
                order.AddCommand<OrderActCommand>("resume")
                    .WithDescription("Resume a paused standing order, or activate a draft");
                order.AddCommand<OrderActCommand>("wake")
                    .WithDescription("Wake a standing order now");
            });
            config.AddBranch("wake", wake =>
            {
                wake.SetDescription("Wakes of standing orders, and one-time wakes");
                wake.AddCommand<WakeListCommand>("list")
                    .WithDescription("List wakes");
                wake.AddCommand<WakeListCommand>("show")
                    .WithDescription("Show a wake");
                wake.AddCommand<WakeScheduleCommand>("schedule")
                    .WithDescription("Wake an employee once, at a time or after a delay")
                    .WithExample("wake", "schedule", "Watcher", "\"Check that the deploy is healthy\"", "--after", "2h");
                wake.AddCommand<WakeCancelCommand>("cancel")
                    .WithDescription("Cancel a one-time wake that still waits");
            });
            config.AddBranch("consult", consult =>
            {
                consult.SetDescription("Questions employees ask each other");
                consult.AddCommand<ConsultListCommand>("list")
                    .WithDescription("List consults, newest first");
                consult.AddCommand<ConsultShowCommand>("show")
                    .WithDescription("Show a consult with its answer");
            });
            config.AddBranch("message", message =>
            {
                message.SetDescription("Messages to employees");
                message.AddCommand<MessageSendCommand>("send")
                    .WithDescription("Send a message to employees, or answer a thread")
                    .WithExample("message", "send", "\"Hold the release until Friday\"", "--to", "Director", "--urgent");
                message.AddCommand<MessageThreadCommand>("thread")
                    .WithDescription("List threads, or show one with its messages");
            });
            config.AddBranch("finding", finding =>
            {
                finding.SetDescription("What employees found wrong with each other's work");
                finding.AddCommand<FindingListCommand>("list")
                    .WithDescription("List findings that are not closed; --all lists closed ones too");
                finding.AddCommand<FindingShowCommand>("show")
                    .WithDescription("Show a finding with its history");
                finding.AddCommand<FindingDisposeCommand>("dispose")
                    .WithDescription("Answer a finding: Fixed, Rejected, Deferred or Duplicate");
                finding.AddCommand<FindingVerifyCommand>("verify")
                    .WithDescription("Agree with the answer to a finding, or reopen it with --reopen");
            });
            config.AddCommand<UnfreezeCommand>("unfreeze")
                .WithDescription("Release a freeze");
            config.AddBranch("plan", plan =>
            {
                plan.SetDescription("Plans: check a draft before it is dispatched");
                plan.AddCommand<PlanFitCommand>("fit")
                    .WithDescription("Check whether a draft plan fits the employees and captains it names; exits 1 when it does not")
                    .WithExample("plan", "fit", "plan.json", "--vessel", "vsl_web", "--executive", "\"VP of Product\"");
            });

            config.AddBranch("trial", trial =>
            {
                trial.SetDescription("Trials and shadow runs of retuned employees");
                trial.AddCommand<TrialListCommand>("list")
                    .WithDescription("List running trials; --all lists ended ones too");
                trial.AddCommand<TrialShowCommand>("show")
                    .WithDescription("Show a trial with its counts and outcome");
                trial.AddCommand<TrialStartCommand>("start")
                    .WithDescription("Try a draft revision as a trial, or with --shadow as a read-only replay")
                    .WithExample("trial", "start", "\"Software Engineer\"", "5", "--shadow");
                trial.AddCommand<TrialStopCommand>("stop")
                    .WithDescription("Stop a trial early; its revision is rolled back");
            });

            config.AddBranch("runtime-login", login =>
            {
                login.SetDescription("Manage runtime logins (the vendor accounts captains run as); every <login> is a name or an ID");
                login.AddCommand<RuntimeLoginListCommand>("list")
                    .WithDescription("List runtime logins with status and the 5-hour and weekly limits left")
                    .WithExample("runtime-login", "list", "--runtime", "claude")
                    .WithExample("runtime-login", "list", "--sort", "weekly");
                login.AddCommand<RuntimeLoginShowCommand>("show")
                    .WithDescription("Show a runtime login, its usage and its captains");
                login.AddCommand<RuntimeLoginAddCommand>("add")
                    .WithDescription("Add a runtime login, print its sign-in commands and offer to verify")
                    .WithExample("runtime-login", "add", "personal", "--runtime", "claude")
                    .WithExample("runtime-login", "add", "billing", "--runtime", "codex", "--api-key-stdin");
                login.AddCommand<RuntimeLoginUpdateCommand>("update")
                    .WithDescription("Update a runtime login (omitted options keep their values)");
                login.AddCommand<RuntimeLoginRemoveCommand>("remove")
                    .WithDescription("Remove a runtime login (--replacement <login> or --unbind for bound captains)")
                    .WithExample("runtime-login", "remove", "work", "--unbind");
                login.AddCommand<RuntimeLoginVerifyCommand>("verify")
                    .WithDescription("Check a runtime login on its host now")
                    .WithExample("runtime-login", "verify", "personal");
                login.AddCommand<RuntimeLoginSignInCommand>("sign-in")
                    .WithDescription("Print the commands that sign a runtime login in on its host")
                    .WithExample("runtime-login", "sign-in", "personal");
                login.AddCommand<RuntimeLoginDiscoverCommand>("discover")
                    .WithDescription("List untracked login locations on the Admiral host or a Harbor");
                login.AddCommand<RuntimeLoginAdoptCommand>("adopt")
                    .WithDescription("Track a discovered login and verify it")
                    .WithExample("runtime-login", "adopt", "work", "--runtime", "codex", "--config-dir", "~/.armada/logins/work");
                login.AddCommand<RuntimeLoginImportCommand>("import")
                    .WithDescription("Copy the host's current login (or --file) into a runtime login, then verify");
                login.AddCommand<RuntimeLoginSetKeyCommand>("set-key")
                    .WithDescription("Set an API-key login's key from standard input (never an argument)")
                    .WithExample("runtime-login", "set-key", "billing", "<", "key.txt");
                login.AddCommand<RuntimeLoginDrainCommand>("drain")
                    .WithDescription("Stop new missions on a runtime login and report what still runs");
                login.AddCommand<RuntimeLoginOpenTerminalCommand>("open-terminal")
                    .WithDescription("Open a sign-in terminal on the login's host with the command ready (when the host allows it)")
                    .WithExample("runtime-login", "open-terminal", "work");
            });

            config.AddBranch("pipeline", pipeline =>
            {
                pipeline.SetDescription("Pipelines: who runs each stage");
                pipeline.AddCommand<PipelineStageTargetCommand>("stage-target")
                    .WithDescription("Show a pipeline's stage targets, or set or clear one stage's captain target")
                    .WithExample("pipeline", "stage-target", "Reviewed")
                    .WithExample("pipeline", "stage-target", "Reviewed", "2", "--runtime", "claude", "--strategy", "lowest-usage")
                    .WithExample("pipeline", "stage-target", "Reviewed", "2", "--clear");
                pipeline.AddCommand<PipelineStageTimeCommand>("stage-time")
                    .WithDescription("Show a pipeline's stage time settings, or set one stage's first-response timeout, budget and overrun action")
                    .WithExample("pipeline", "stage-time", "Reviewed")
                    .WithExample("pipeline", "stage-time", "Reviewed", "2", "--first-response-timeout", "300", "--stage-budget", "20");
                pipeline.AddCommand<PipelineComposeCommand>("compose")
                    .WithDescription("Compose a stage list for one voyage, checked against the composition policy")
                    .WithExample("pipeline", "compose", "--stage", "Build", "--stage", "Test", "--stage", "Judge")
                    .WithExample("pipeline", "compose", "--stage", "Build:Backend Builder", "--stage", "Judge", "--preview");
                pipeline.AddCommand<PipelineSuggestCommand>("suggest")
                    .WithDescription("Rank pipelines for a piece of work by how earlier voyages did on similar work")
                    .WithExample("pipeline", "suggest", "\"Add retry to the parser\"");
                pipeline.AddCommand<PipelineSliceCapCommand>("slice-cap")
                    .WithDescription("Show or set the most slices a pipeline's plan may have (probe lets the size probe decide)")
                    .WithExample("pipeline", "slice-cap", "FullPipeline")
                    .WithExample("pipeline", "slice-cap", "FullPipeline", "2")
                    .WithExample("pipeline", "slice-cap", "FullPipeline", "probe");
                pipeline.AddCommand<PipelineParallelSlicesCommand>("parallel-slices")
                    .WithDescription("Show or set the most slices of one plan that run at once (server uses the server setting)")
                    .WithExample("pipeline", "parallel-slices", "FullPipeline")
                    .WithExample("pipeline", "parallel-slices", "FullPipeline", "3")
                    .WithExample("pipeline", "parallel-slices", "FullPipeline", "server");
            });

            config.AddBranch("fleet", fleet =>
            {
                fleet.SetDescription("Manage fleets (groups of repos)");
                fleet.AddCommand<FleetListCommand>("list")
                    .WithDescription("List all fleets");
                fleet.AddCommand<FleetAddCommand>("add")
                    .WithDescription("Create a new fleet");
                fleet.AddCommand<FleetRemoveCommand>("remove")
                    .WithDescription("Remove a fleet (accepts name or ID)");
            });

            // --- Infrastructure ---
            config.AddBranch("server", server =>
            {
                server.SetDescription("Manage the Admiral server");
                server.AddCommand<ServerStartCommand>("start")
                    .WithDescription("Start the Admiral server");
                server.AddCommand<ServerStatusCommand>("status")
                    .WithDescription("Check Admiral server health");
                server.AddCommand<ServerStopCommand>("stop")
                    .WithDescription("Stop the Admiral server");
                server.AddCommand<ServerRestartCommand>("restart")
                    .WithDescription("Restart the Admiral server");
                server.AddCommand<ServerResetAdminCommand>("reset-admin")
                    .WithDescription("Give an administrator who lost the password a one-time sign-in code, on the Admiral's computer");
            });

            config.AddBranch("config", cfg =>
            {
                cfg.SetDescription("Manage configuration");
                cfg.AddCommand<ConfigShowCommand>("show")
                    .WithDescription("Display current settings");
                cfg.AddCommand<ConfigSetCommand>("set")
                    .WithDescription("Set a configuration value");
                cfg.AddCommand<ConfigInitCommand>("init")
                    .WithDescription("Interactive setup (optional; config auto-initializes)");
            });

            config.AddCommand<LoginCommand>("login")
                .WithDescription("Sign in to the Admiral and keep the session for later commands");
            config.AddCommand<LogoutCommand>("logout")
                .WithDescription("Sign out and forget the stored session");
            config.AddCommand<PasswordCommand>("password")
                .WithDescription("Change your password (ends your other sessions)");
            config.AddCommand<WhoamiCommand>("whoami")
                .WithDescription("Show who you are signed in as");
            config.AddBranch("token", tokens =>
            {
                tokens.SetDescription("Manage tokens for scripts, Harbors and agent harnesses");
                tokens.AddCommand<TokenCreateCommand>("create")
                    .WithDescription("Create a token (--kind personal, harbor, harness or provisioning)");
                tokens.AddCommand<TokenListCommand>("list")
                    .WithDescription("List tokens without their values");
                tokens.AddCommand<TokenRevokeCommand>("revoke")
                    .WithDescription("Revoke a token");
                tokens.AddCommand<TokenRotateCommand>("rotate")
                    .WithDescription("Replace the value of a token, or of every token issued before 2.0");
                tokens.AddCommand<TokenRevealCommand>("reveal")
                    .WithDescription("Print the value of a stored token (administrators)");
                tokens.AddCommand<TokenRevealsCommand>("reveals")
                    .WithDescription("List who revealed which token, when and why");
                tokens.AddCommand<TokenEnrollCommand>("enroll")
                    .WithDescription("Create an enrollment code for another machine, or exchange one here with --redeem");
                tokens.AddCommand<TokenUpdateCommand>("update")
                    .WithDescription("Change what a token may do (--approve <kinds>, --reveal <secrets>)");
            });

            config.AddBranch("artifact", artifacts =>
            {
                artifacts.SetDescription("Manage artifacts: files that are not commits");
                artifacts.AddCommand<ArtifactListCommand>("list")
                    .WithDescription("List artifacts (--mission <id> for one mission's)");
                artifacts.AddCommand<ArtifactGetCommand>("get")
                    .WithDescription("Download an artifact to a file or to standard output");
                artifacts.AddCommand<ArtifactPutCommand>("put")
                    .WithDescription("Store a file as an artifact");
            });

            config.AddBranch("scratch", scratch =>
            {
                scratch.SetDescription("Manage scratch workspaces: directories of missions without a repository");
                scratch.AddCommand<ScratchListCommand>("list")
                    .WithDescription("List scratch workspaces");
                scratch.AddCommand<ScratchShowCommand>("show")
                    .WithDescription("Show a scratch workspace and its files");
                scratch.AddCommand<ScratchCleanCommand>("clean")
                    .WithDescription("Delete a scratch workspace's directory now");
            });

            config.AddBranch("toolserver", toolServers =>
            {
                toolServers.SetDescription("Manage tool servers: MCP servers employees may be given");
                toolServers.AddCommand<ToolServerListCommand>("list")
                    .WithDescription("List tool servers and their last probe");
                toolServers.AddCommand<ToolServerAddCommand>("add")
                    .WithDescription("Register a tool server (--command or --url, and --effect)");
                toolServers.AddCommand<ToolServerUpdateCommand>("update")
                    .WithDescription("Change a tool server; an option left out keeps its value");
                toolServers.AddCommand<ToolServerRemoveCommand>("remove")
                    .WithDescription("Remove a tool server and every grant of it");
                toolServers.AddCommand<ToolServerProbeCommand>("probe")
                    .WithDescription("Ask a tool server for its tools and record its health");
                toolServers.AddCommand<ToolServerGrantCommand>("grant")
                    .WithDescription("Give a tool server to an employee");
                toolServers.AddCommand<ToolServerRevokeCommand>("revoke")
                    .WithDescription("Take a tool server away from an employee");
            });

            config.AddBranch("deps", deps =>
            {
                deps.SetDescription("Show what the vessels of a fleet use from each other");
                deps.AddCommand<DepsShowCommand>("show")
                    .WithDescription("Show which vessels of a fleet use what another vessel publishes");
            });

            config.AddBranch("toolchain", toolchains =>
            {
                toolchains.SetDescription("Show the tools publishing relies on");
                toolchains.AddCommand<ToolchainListCommand>("list")
                    .WithDescription("List the tools publishing relies on and their versions on each host");
            });

            config.AddBranch("release", releases =>
            {
                releases.SetDescription("Work with releases");
                releases.AddCommand<ReleaseListCommand>("list")
                    .WithDescription("List releases");
                releases.AddCommand<ReleaseStartCommand>("start")
                    .WithDescription("Run the release pipeline for a vessel (--dry-run says what it would do and starts nothing)");
                releases.AddCommand<ReleaseStatusCommand>("status")
                    .WithDescription("Show the stage of a release and what it waits for");
                releases.AddCommand<ReleaseApproveCommand>("approve")
                    .WithDescription("Approve the version or the withdrawal of a release (--deny says no)");
                releases.AddCommand<ReleaseRetryCommand>("retry")
                    .WithDescription("Try the stage again that a release stopped in; nothing is pushed twice");
                releases.AddCommand<ReleaseCancelCommand>("cancel")
                    .WithDescription("End a release that is under way; what was published stays");
                releases.AddCommand<ReleaseWithdrawCommand>("withdraw")
                    .WithDescription("Propose to withdraw a published release; a person decides");
                releases.AddCommand<ReleaseSettleCommand>("settle")
                    .WithDescription("Say that the repositories a release left for you are updated");
                releases.AddCommand<ReleaseAuditCommand>("audit")
                    .WithDescription("Show or export who approved, built, verified and published a release");
            });

            config.AddBranch("registry", registries =>
            {
                registries.SetDescription("Manage the package registries that vessels publish to");
                registries.AddCommand<RegistryListCommand>("list")
                    .WithDescription("List registries and how their keys stand");
                registries.AddCommand<RegistryAddCommand>("add")
                    .WithDescription("Add a registry; its key stays in the vault");
                registries.AddCommand<RegistryUpdateCommand>("update")
                    .WithDescription("Change a registry or add a package to it");
                registries.AddCommand<RegistryRemoveCommand>("remove")
                    .WithDescription("Remove a registry from Armada; what was published stays");
                registries.AddCommand<RegistryProbeCommand>("probe")
                    .WithDescription("Ask a registry about a version, without pushing anything");
            });

            config.AddBranch("report", reports =>
            {
                reports.SetDescription("Reports employees file: status, incidents, decisions, handoffs and briefs");
                reports.AddCommand<ReportListCommand>("list")
                    .WithDescription("List the reports you may read, newest first")
                    .WithExample("report", "list", "--health", "Unhealthy");
                reports.AddCommand<ReportShowCommand>("show")
                    .WithDescription("Show a report");
            });
            config.AddBranch("brief", briefs =>
            {
                briefs.SetDescription("Briefs: what a root executive reports to its owner");
                briefs.AddCommand<BriefShowCommand>("show")
                    .WithDescription("Show a brief, the newest when no id is given");
            });
            config.AddBranch("chat", chat =>
            {
                chat.SetDescription("Slack and Microsoft Teams: talk to executives there, and follow what employees do");
                chat.AddBranch("connection", connections =>
                {
                    connections.SetDescription("The Slack workspaces and Teams bots Armada is connected to");
                    connections.AddCommand<ChatConnectionListCommand>("list").WithDescription("List connections and how they stand");
                    connections.AddCommand<ChatConnectionShowCommand>("show").WithDescription("Show a connection: how it stands, and what helps");
                    connections.AddCommand<ChatConnectionAddCommand>("add").WithDescription("Connect Slack or Teams; its tokens are typed without echo or read from files")
                        .WithExample("chat", "connection", "add", "acme", "--provider", "Slack")
                        .WithExample("chat", "connection", "add", "contoso", "--provider", "Teams", "--tenant-id", "<id>", "--app-id", "<id>", "--client-secret-file", "./secret.txt");
                    connections.AddCommand<ChatConnectionUpdateCommand>("update").WithDescription("Change a connection, turn it on or off, or replace its credentials");
                    connections.AddCommand<ChatConnectionRemoveCommand>("remove").WithDescription("Remove a connection, its links and its linked accounts; conversations stay");
                });
                chat.AddCommand<ChatManifestCommand>("manifest").WithDescription("Print or save what creates the app at Slack, or the app package of Teams")
                    .WithExample("chat", "manifest", "Slack")
                    .WithExample("chat", "manifest", "Teams", "--connection", "contoso", "--output", "armada-teams.zip");
                chat.AddBranch("link", links =>
                {
                    links.SetDescription("The channels Armada works in, and what each is for");
                    links.AddCommand<ChatLinkListCommand>("list").WithDescription("List linked channels");
                    links.AddCommand<ChatLinkShowCommand>("show").WithDescription("Show a linked channel");
                    links.AddCommand<ChatLinkAddCommand>("add").WithDescription("Link a channel to an executive, a team, a piece of work or Needs You")
                        .WithExample("chat", "link", "add", "acme", "https://acme.slack.com/archives/C0123456789", "--kind", "Office", "--employee", "Ava")
                        .WithExample("chat", "link", "add", "acme", "direct", "--kind", "NeedsYou");
                    links.AddCommand<ChatLinkUpdateCommand>("update").WithDescription("Change a linked channel, or turn it on or off")
                        .WithExample("chat", "link", "update", "direct", "--answer-kind", "failed", "--answer-kind", "landing_failed");
                    links.AddCommand<ChatLinkRemoveCommand>("remove").WithDescription("Remove the link of a channel; conversations stay");
                    links.AddCommand<ChatLinkTestCommand>("test").WithDescription("Post a short test and say whether it arrived");
                });
                chat.AddBranch("person", people =>
                {
                    people.SetDescription("Which chat account acts as which person");
                    people.AddCommand<ChatPersonListCommand>("list").WithDescription("List your linked accounts; an administrator sees all");
                    people.AddCommand<ChatPersonLinkCommand>("link").WithDescription("Link your own account: prints a code that you send to the app");
                    people.AddCommand<ChatPersonUnlinkCommand>("unlink").WithDescription("Unlink an account; it counts as a stranger at once");
                });
                chat.AddBranch("post", posts =>
                {
                    posts.SetDescription("What Armada posted");
                    posts.AddCommand<ChatPostListCommand>("list").WithDescription("List posts, and why one waits or was not delivered");
                });
            });

            config.AddBranch("notify", notify =>
            {
                notify.SetDescription("Notification endpoints: addresses Armada posts signed JSON events to");
                notify.AddCommand<NotifyListCommand>("list")
                    .WithDescription("List notification endpoints");
                notify.AddCommand<NotifyAddCommand>("add")
                    .WithDescription("Add an endpoint; prints its signing secret once")
                    .WithExample("notify", "add", "pager", "https://hooks.example.com/armada", "--event", "escalation.to_person", "--event", "freeze.placed");
                notify.AddCommand<NotifyUpdateCommand>("update")
                    .WithDescription("Change an endpoint; an option left out is kept");
                notify.AddCommand<NotifyRemoveCommand>("remove")
                    .WithDescription("Remove an endpoint, its signing secret and its delivery log");
                notify.AddCommand<NotifyTestCommand>("test")
                    .WithDescription("Send one signed test event now");
            });
            config.AddBranch("secret", secrets =>
            {
                secrets.SetDescription("Manage the vault: secrets the Admiral keeps encrypted");
                secrets.AddCommand<SecretAddCommand>("add")
                    .WithDescription("Store a secret (value from stdin, --from-file or a prompt), or name one that is on a Harbor or with a provider");
                secrets.AddCommand<SecretReplaceCommand>("replace")
                    .WithDescription("Replace the value of a secret (from stdin, --from-file or a prompt)");
                secrets.AddCommand<SecretListCommand>("list")
                    .WithDescription("List secrets without their values");
                secrets.AddCommand<SecretGrantCommand>("grant")
                    .WithDescription("Let an employee, a tool server or a workflow profile use a secret (--preview says what it would do)");
                secrets.AddCommand<SecretGrantsCommand>("grants")
                    .WithDescription("List who may use which secret, where and how");
                secrets.AddCommand<SecretRevokeCommand>("revoke")
                    .WithDescription("Take a secret grant back");
                secrets.AddCommand<SecretUsesCommand>("uses")
                    .WithDescription("List which run received which secret, when and where");
                secrets.AddCommand<SecretRemoveCommand>("remove")
                    .WithDescription("Delete a secret");
                secrets.AddCommand<SecretRevealCommand>("reveal")
                    .WithDescription("Print the value of a secret and nothing else");
                secrets.AddCommand<SecretRevealsCommand>("reveals")
                    .WithDescription("List who revealed which secret, when and why");
                secrets.AddCommand<SecretRotateKeyCommand>("rotate-key")
                    .WithDescription("Change the master key, and encrypt every stored value again under it");
            });

            config.AddBranch("trigger", triggers =>
            {
                triggers.SetDescription("Manage triggers: what starts work on a webhook, an Armada event or a GitHub delivery");
                triggers.AddCommand<TriggerListCommand>("list").WithDescription("List triggers");
                triggers.AddCommand<TriggerShowCommand>("show").WithDescription("Show a trigger");
                triggers.AddCommand<TriggerCreateCommand>("create").WithDescription("Create a trigger and print its signing secret once");
                triggers.AddCommand<TriggerUpdateCommand>("update").WithDescription("Change a trigger, turn it on or off, or rotate its secret");
                triggers.AddCommand<TriggerRemoveCommand>("delete").WithDescription("Delete a trigger");
                triggers.AddCommand<TriggerTestCommand>("test").WithDescription("Say what a sample payload would start; --fire fires it");
                triggers.AddCommand<TriggerFiresCommand>("fires").WithDescription("List the deliveries a trigger received and what they started");
            });

            config.AddBranch("profile", profile =>
            {
                profile.SetDescription("Manage saved Admiral targets (remote servers, shared with armada tui)");
                profile.AddCommand<ProfileListCommand>("list")
                    .WithDescription("List saved Admiral profiles and the active target");
                profile.AddCommand<ProfileAddCommand>("add")
                    .WithDescription("Add or update a profile (--server <url>, --token <bearer>, --use)");
                profile.AddCommand<ProfileUseCommand>("use")
                    .WithDescription("Make a profile the active target ('local' for this machine)");
                profile.AddCommand<ProfileRemoveCommand>("remove")
                    .WithDescription("Remove a profile and its stored token");
            });

            config.AddBranch("mcp", mcp =>
            {
                mcp.SetDescription("Manage MCP integration");
                mcp.AddCommand<McpInstallCommand>("install")
                    .WithDescription("Give your own harnesses (Claude Code, Codex, Gemini, Cursor, Mux, OpenCode, pi, Antigravity) an Armada entry");
                mcp.AddCommand<McpRemoveCommand>("remove")
                    .WithDescription("Remove the Armada entries of your harnesses and revoke their token");
                mcp.AddCommand<McpStdioCommand>("stdio")
                    .WithDescription("Bridge a harness's stdin and stdout to the running Admiral");
            });
        }

        /// <summary>
        /// The CLI command model (every command, branch, argument, and option) as Spectre.Console.Cli XML, produced by the
        /// built-in <c>cli xmldoc</c> command against <see cref="ConfigureCommands"/>. Used by the API surface generator and
        /// the API contract test.
        /// </summary>
        /// <returns>Command model XML.</returns>
        public static string DescribeCommandModelXml()
        {
            using (StringWriter writer = new StringWriter())
            {
                IAnsiConsole console = AnsiConsole.Create(new AnsiConsoleSettings
                {
                    Ansi = AnsiSupport.No,
                    ColorSystem = ColorSystemSupport.NoColors,
                    Out = new AnsiConsoleOutput(writer)
                });
                console.Profile.Width = 100000;

                CommandApp app = new CommandApp(new TypeRegistrar());
                app.Configure(config =>
                {
                    ConfigureCommands(config);
                    config.ConfigureConsole(console);
                });
                app.Run(new string[] { "cli", "xmldoc" });
                return writer.ToString();
            }
        }

        static int Main(string[] args)
        {
            if (args.Any(arg => arg.Equals("--allow-concurrent", StringComparison.OrdinalIgnoreCase) || arg.StartsWith("--allow-concurrent=", StringComparison.OrdinalIgnoreCase)))
            {
                Console.Error.WriteLine("--allow-concurrent was removed in v1.3.0. Use --max-parallel-voyages and --max-parallel-missions-per-voyage instead.");
                return 1;
            }
            // Normalize Windows-style help flags (/?  -?) to the standard --help everywhere,
            // so `armada /?`, `armada mission /?`, etc. all work.
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "/?" || args[i] == "-?")
                    args[i] = "--help";
            }

            // `armada help` -> top-level menu; `armada help <command...>` -> that command's help.
            if (args.Length >= 1 && string.Equals(args[0], "help", StringComparison.OrdinalIgnoreCase))
            {
                if (args.Length == 1)
                {
                    args = new string[] { "--help" };
                }
                else
                {
                    string[] rewritten = new string[args.Length];
                    Array.Copy(args, 1, rewritten, 0, args.Length - 1);
                    rewritten[args.Length - 1] = "--help";
                    args = rewritten;
                }
            }

            Armada.Core.ApiSurface.RetiredSurfaceEntry? removed = Armada.Core.ApiSurface.RetiredSurface.MatchCommandLine(args);
            if (removed != null) return HelmErrorHandler.WriteRemoved(removed, Console.Error);

            bool wantsTopLevelHelp =
                args.Length == 0
                || string.Equals(args[0], "--help", StringComparison.OrdinalIgnoreCase)
                || string.Equals(args[0], "-h", StringComparison.OrdinalIgnoreCase);

            // First-run welcome (no config yet, and no explicit help request)
            if (args.Length == 0 && !File.Exists(ArmadaSettings.DefaultSettingsPath))
            {
                WriteBanner();
                WriteVersionSubtitle();
                AnsiConsole.MarkupLine("Welcome to Armada. To dispatch your first task:");
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine("  [green]armada go \"your task description\"[/]");
                AnsiConsole.WriteLine();
                AnsiConsole.MarkupLine("Run [green]armada help[/] to see everything Armada can do.");
                return 0;
            }

            // Top-level help: render the full grouped command menu (banner + sections).
            if (wantsTopLevelHelp)
            {
                WriteBanner();
                WriteVersionSubtitle();
                PrintHelp();
                return 0;
            }

            TypeRegistrar registrar = new TypeRegistrar();
            CommandApp app = new CommandApp(registrar);

            app.Configure(ConfigureCommands);

            return app.Run(args);
        }
    }
}
