namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Data.Common;
    using System.Text.Json;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using SyslogLogging;
    using Armada.Client;
    using Armada.Core.Client;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// System health check with actionable diagnostics.
    /// </summary>
    [Description("Check system health and report issues with fixes")]
    public class DoctorCommand : BaseCommand<DoctorSettings>
    {
        private int _Warnings = 0;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, DoctorSettings settings, CancellationToken cancellationToken)
        {
            if (settings.UpgradeCheck) return await CheckUpgradeAsync(settings, cancellationToken).ConfigureAwait(false);

            AnsiConsole.MarkupLine("[bold dodgerblue1]Armada Doctor[/]");
            AnsiConsole.MarkupLine("[dim]Checking system health...[/]");
            AnsiConsole.WriteLine();

            int issues = 0;
            AdmiralTarget target = GetTarget();

            if (target.IsLocal)
            {
                // 1. Settings file
                issues += CheckSettings();

                // 2. Git
                issues += CheckGit();

                // 3. Agent runtimes
                issues += CheckRuntimes();

                // 4. Database
                issues += await CheckDatabaseAsync().ConfigureAwait(false);

                // 5. Admiral server
                issues += await CheckAdmiralAsync().ConfigureAwait(false);

                CheckClearTextCopies();
            }
            else
            {
                // A remote Admiral: this machine's settings, database, and agent runtimes are not the ones in use.
                AnsiConsole.MarkupLine("[dodgerblue1]INFO[/]  Target: " + Markup.Escape(target.Describe()) + "; credential: " + Markup.Escape(target.DescribeCredential()));
                AnsiConsole.MarkupLine("[dim]SKIP  Local settings, database, and agent runtimes (they belong to the remote Admiral's host or its Harbors)[/]");
                issues += CheckGit();
                int remoteIssues = await CheckRemoteAdmiralAsync(target).ConfigureAwait(false);
                issues += remoteIssues;
                if (remoteIssues > 0)
                {
                    AnsiConsole.WriteLine();
                    WriteSummary(issues);
                    return 1;
                }
            }

            // 6. Stalled captains
            issues += await CheckStalledCaptainsAsync().ConfigureAwait(false);

            // 7. Failed missions
            issues += await CheckFailedMissionsAsync().ConfigureAwait(false);

            // 8. Runtime logins
            issues += await CheckRuntimeLoginsAsync().ConfigureAwait(false);

            // 9. Stored prompt templates
            await CheckPromptTemplatesAsync().ConfigureAwait(false);

            // Summary: warnings never read as "All checks passed" (UT-19), and only failures change the exit code.
            AnsiConsole.WriteLine();
            WriteSummary(issues);
            return issues > 0 ? 1 : 0;
        }

        private async Task<int> CheckUpgradeAsync(DoctorSettings settings, CancellationToken token)
        {
            AdmiralTarget target = GetTarget();
            if (!target.IsLocal)
            {
                HelmConsole.Error.MarkupLine("[red]The upgrade check reads the database and settings of this machine. Run it on the host of " + Markup.Escape(target.Describe()) + ".[/]");
                return 1;
            }

            UpgradeCheckReport report;
            try
            {
                // Read without ArmadaSettings.LoadAsync, which may write the file back.
                string path = ArmadaSettings.DefaultSettingsPath;
                ArmadaSettings armada = ArmadaSettings.Parse(File.Exists(path) ? await File.ReadAllTextAsync(path, token).ConfigureAwait(false) : "{}");
                armada.SettingsFilePath = path;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                using (DatabaseDriver driver = DatabaseDriverFactory.Create(armada.Database, logging))
                    report = await new UpgradeCheckService(armada).CheckAsync(driver, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is DbException || ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException)
            {
                HelmConsole.Error.MarkupLine("[red]The upgrade check could not read this installation: " + Markup.Escape(ex.Message) + "[/]");
                return 1;
            }

            if (IsJsonMode(settings)) WriteJson(report);
            else foreach (string line in UpgradeCheckText.Lines(report)) AnsiConsole.WriteLine(line);
            return report.Blockers().Count > 0 ? 1 : 0;
        }

        private void CheckClearTextCopies()
        {
            foreach (string copy in ClearTextCopies.Find(GetSettings()))
                Warn("Holds tokens and keys of the old version in the clear; delete it when you will not go back: " + Markup.Escape(copy));
        }

        private void Warn(string markup)
        {
            _Warnings++;
            AnsiConsole.MarkupLine("[gold1]WARN[/]  " + markup);
        }

        private void WriteSummary(int issues)
        {
            string color = DoctorSummary.Color(issues, _Warnings);
            AnsiConsole.MarkupLine("[" + color + "]" + Markup.Escape(DoctorSummary.Text(issues, _Warnings)) + "[/]");
        }

        private int CheckSettings()
        {
            if (File.Exists(ArmadaSettings.DefaultSettingsPath))
            {
                AnsiConsole.MarkupLine("[green]PASS[/]  Settings file exists");
                try
                {
                    ArmadaSettings loaded = ArmadaSettings.LoadAsync().GetAwaiter().GetResult();
                    AnsiConsole.MarkupLine("[green]PASS[/]  Settings file is valid JSON");
                    return 0;
                }
                catch (Exception ex)
                {
                    HelmConsole.Error.MarkupLine($"[red]FAIL[/]  Settings file is invalid: {Markup.Escape(ex.Message)}");
                    AnsiConsole.MarkupLine($"        Fix: Delete {Markup.Escape(ArmadaSettings.DefaultSettingsPath)} and run any command to regenerate.");
                    return 1;
                }
            }
            else
            {
                Warn("No settings file (will be auto-created on first use)");
                return 0;
            }
        }

        private int CheckGit()
        {
            if (RuntimeDetectionService.IsCommandAvailable("git"))
            {
                AnsiConsole.MarkupLine("[green]PASS[/]  git is available");
                return 0;
            }
            else
            {
                HelmConsole.Error.MarkupLine("[red]FAIL[/]  git is not available on PATH");
                AnsiConsole.MarkupLine("        Fix: Install git from https://git-scm.com/");
                return 1;
            }
        }

        private int CheckRuntimes()
        {
            List<AgentRuntimeEnum> runtimes = RuntimeDetectionService.DetectAllRuntimes();
            if (runtimes.Count > 0)
            {
                foreach (AgentRuntimeEnum rt in runtimes)
                {
                    AnsiConsole.MarkupLine($"[green]PASS[/]  {rt} runtime available");
                }
                return 0;
            }
            else
            {
                HelmConsole.Error.MarkupLine("[red]FAIL[/]  No agent runtimes found on PATH");
                AnsiConsole.MarkupLine($"        Fix: {RuntimeDetectionService.GetInstallHint(AgentRuntimeEnum.ClaudeCode)}");
                return 1;
            }
        }

        private Task<int> CheckDatabaseAsync()
        {
            string dbPath = GetSettings().DatabasePath;
            if (File.Exists(dbPath))
            {
                AnsiConsole.MarkupLine("[green]PASS[/]  Database file exists");
                return Task.FromResult(0);
            }
            else
            {
                Warn("Database not yet created (will be initialized on first use)");
                return Task.FromResult(0);
            }
        }

        private async Task<int> CheckAdmiralAsync()
        {
            try
            {
                bool healthy = await GetApiClient().HealthCheckAsync().ConfigureAwait(false);
                if (healthy)
                {
                    AnsiConsole.MarkupLine("[green]PASS[/]  Admiral server is running");
                    return 0;
                }
            }
            catch { }

            Warn("Admiral server is not running (will auto-start on first command)");
            return 0;
        }

        private async Task<int> CheckRemoteAdmiralAsync(AdmiralTarget target)
        {
            bool healthy = await GetApiClient().HealthCheckAsync().ConfigureAwait(false);
            if (!healthy)
            {
                HelmConsole.Error.MarkupLine("[red]FAIL[/]  Admiral at " + Markup.Escape(target.BaseUrl) + " is not reachable");
                AnsiConsole.MarkupLine("        Fix: check the URL, rest.hostname on the server, the firewall, and the proxy. See docs/REMOTE_SERVER.md.");
                return 1;
            }

            AnsiConsole.MarkupLine("[green]PASS[/]  Admiral at " + Markup.Escape(target.BaseUrl) + " is reachable");
            if (target.SendsCredentialInsecurely)
                Warn("The credential travels over plain HTTP; use an https:// URL through a TLS-terminating proxy");

            try
            {
                await GetAsync<ArmadaStatus>("/api/v1/status").ConfigureAwait(false);
                AnsiConsole.MarkupLine("[green]PASS[/]  Credential accepted (" + Markup.Escape(target.DescribeCredential()) + ")");
                return 0;
            }
            catch (AdmiralTargetException ex)
            {
                HelmConsole.Error.MarkupLine("[red]FAIL[/]  " + Markup.Escape(ex.Message));
                return 1;
            }
        }

        private async Task<int> CheckStalledCaptainsAsync()
        {
            try
            {
                EnumerationResult<Captain>? captainResult = await GetAsync<EnumerationResult<Captain>>("/api/v1/captains").ConfigureAwait(false);
                List<Captain>? captains = captainResult?.Objects;
                if (captains == null) return 0;

                List<Captain> stalled = captains.FindAll(c => c.State == CaptainStateEnum.Stalled);
                if (stalled.Count > 0)
                {
                    HelmConsole.Error.MarkupLine($"[red]FAIL[/]  {stalled.Count} stalled captain(s)");
                    foreach (Captain c in stalled)
                    {
                        AnsiConsole.MarkupLine($"        - {Markup.Escape(c.Name)} ({Markup.Escape(c.Id)})");
                    }
                    AnsiConsole.MarkupLine("        Fix: [green]armada captain stop <name>[/] to recall, or check agent logs with [green]armada log <name>[/].");
                    return 1;
                }
                else if (captains.Count > 0)
                {
                    AnsiConsole.MarkupLine("[green]PASS[/]  No stalled captains");
                }
            }
            catch { }

            return 0;
        }

        private async Task<int> CheckRuntimeLoginsAsync()
        {
            EnumerationResult<RuntimeLogin>? loginResult;
            try
            {
                // GET /api/v1/runtime-logins (1.6.0). An older Admiral has no such route.
                loginResult = await GetAsync<EnumerationResult<RuntimeLogin>>("/api/v1/runtime-logins?maxResults=1000").ConfigureAwait(false);
            }
            catch
            {
                AnsiConsole.MarkupLine("[dim]SKIP  Runtime logins (this Admiral does not report them)[/]");
                return 0;
            }

            List<RuntimeLogin> logins = loginResult?.Objects ?? new List<RuntimeLogin>();
            if (logins.Count == 0)
            {
                AnsiConsole.MarkupLine("[green]PASS[/]  No runtime logins (captains use each host's default login)");
                return 0;
            }

            List<Captain> captains = new List<Captain>();
            try
            {
                EnumerationResult<Captain>? captainResult = await GetAsync<EnumerationResult<Captain>>("/api/v1/captains?maxResults=1000").ConfigureAwait(false);
                if (captainResult?.Objects != null) captains = captainResult.Objects;
            }
            catch { }

            int warningDays = new RuntimeLoginSettings().ExpiryWarningDays;
            if (GetTarget().IsLocal)
            {
                try { warningDays = ArmadaSettings.LoadAsync().GetAwaiter().GetResult().RuntimeLogins.ExpiryWarningDays; }
                catch { }
            }

            RuntimeLoginDoctorReport report = RuntimeLoginDoctorReport.Build(logins, captains, warningDays, DateTime.UtcNow);
            foreach (RuntimeLoginDoctorLine line in report.Lines)
            {
                string indent = new string(' ', line.Depth * 2);
                string text = Markup.Escape(line.Text);
                switch (line.Level)
                {
                    case RuntimeLoginDoctorLevelEnum.Fail:
                        HelmConsole.Error.MarkupLine("[red]FAIL[/]  " + indent + text);
                        break;
                    case RuntimeLoginDoctorLevelEnum.Warn:
                        Warn(indent + text);
                        break;
                    case RuntimeLoginDoctorLevelEnum.Pass:
                        AnsiConsole.MarkupLine("[green]PASS[/]  " + indent + text);
                        break;
                    default:
                        AnsiConsole.MarkupLine(line.Depth == 0 ? "[dodgerblue1]INFO[/]  " + text : "      " + indent + "[dim]" + text + "[/]");
                        break;
                }
            }

            return report.Failures;
        }

        private async Task CheckPromptTemplatesAsync()
        {
            List<PromptTemplate> templates = new List<PromptTemplate>();
            try
            {
                templates = await ArmadaPaging.ReadAllAsync(new PagedQuery(), (query, ct) => GetAsync<EnumerationResult<PromptTemplate>>("/api/v1/prompt-templates" + PagingArguments.Querystring(query))).ConfigureAwait(false);
            }
            catch
            {
                AnsiConsole.MarkupLine("[dim]SKIP  Prompt templates (could not be read from the Admiral)[/]");
                return;
            }

            List<string> findings = PromptTemplateFindings(templates);
            foreach (string finding in findings) Warn(Markup.Escape(finding));
            if (findings.Count == 0) AnsiConsole.MarkupLine("[green]PASS[/]  Armada fills every placeholder in the " + templates.Count + " prompt templates");
        }

        /// <summary>
        /// One line per stored template that holds a placeholder nothing fills.
        /// </summary>
        /// <param name="templates">Templates.</param>
        /// <returns>The lines, ordered by template name.</returns>
        internal static List<string> PromptTemplateFindings(IEnumerable<PromptTemplate> templates)
        {
            List<string> findings = new List<string>();
            foreach (PromptTemplate template in templates.OrderBy(t => t.Name, StringComparer.Ordinal))
            {
                List<string> unfilled = PromptTemplatePlaceholders.Unfilled(template);
                if (unfilled.Count == 0) continue;
                IEnumerable<string> named = unfilled.Select(name =>
                {
                    string? replacement = PromptTemplatePlaceholders.ReplacementFor(name);
                    return "{" + name + "}" + (replacement == null ? "" : " (now {" + replacement + "})");
                });
                findings.Add("Prompt template " + template.Name + " holds " + String.Join(", ", named) + ", which Armada does not fill. The captain sees the text as it is written.");
            }

            return findings;
        }

        private async Task<int> CheckFailedMissionsAsync()
        {
            try
            {
                EnumerationResult<Mission>? missionResult = await GetAsync<EnumerationResult<Mission>>("/api/v1/missions?status=Failed").ConfigureAwait(false);
                List<Mission>? missions = missionResult?.Objects;
                if (missions != null && missions.Count > 0)
                {
                    Warn($"{missions.Count} failed mission(s)");
                    foreach (Mission m in missions)
                    {
                        AnsiConsole.MarkupLine($"        - {Markup.Escape(m.Title)} ({Markup.Escape(m.Id)})");
                    }
                    AnsiConsole.MarkupLine("        Fix: [green]armada mission retry <id>[/] to retry.");
                    return 0; // Warning, not failure
                }
            }
            catch { }

            return 0;
        }
    }
}
