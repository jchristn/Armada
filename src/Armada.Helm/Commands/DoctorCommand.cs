namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Data.Common;
    using System.Globalization;
    using System.Text.Json;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using SyslogLogging;
    using Armada.Client;
    using Armada.Core.Client;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Containment;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// System health check with actionable diagnostics.
    /// </summary>
    [Description("Check system health and report issues with fixes")]
    public class DoctorCommand : BaseCommand<DoctorSettings>
    {
        private readonly DoctorReport _Report = new DoctorReport();
        private bool _Json = false;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, DoctorSettings settings, CancellationToken cancellationToken)
        {
            if (settings.UpgradeCheck) return await CheckUpgradeAsync(settings, cancellationToken).ConfigureAwait(false);

            _Json = IsJsonMode(settings);
            Say("[bold dodgerblue1]Armada Doctor[/]");
            Say("[dim]Checking system health...[/]");
            Say("");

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

                // Nothing below can be read without a credential the Admiral accepts.
                int refused = await CheckCredentialAsync(target).ConfigureAwait(false);
                issues += refused;
                if (refused > 0)
                {
                    Say("");
                    WriteSummary(issues);
                    return 1;
                }
            }
            else
            {
                // A remote Admiral: this machine's settings, database, and agent runtimes are not the ones in use.
                Say("[dodgerblue1]INFO[/]  Target: " + Markup.Escape(target.Describe()) + "; credential: " + Markup.Escape(target.DescribeCredential()));
                Say("[dim]SKIP  Local settings, database, and agent runtimes (they belong to the remote Admiral's host or its Harbors)[/]");
                issues += CheckGit();
                int remoteIssues = await CheckRemoteAdmiralAsync(target).ConfigureAwait(false);
                issues += remoteIssues;
                if (remoteIssues > 0)
                {
                    Say("");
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

            // 10. What the Admiral sees: containment, harness entries, tokens that approve, the master key, and executives
            issues += await CheckContainmentAsync().ConfigureAwait(false);

            // 11. Secrets near their expiry
            await CheckSecretExpiryAsync().ConfigureAwait(false);
            if (!target.IsLocal) CheckOwnAntigravityProfile();

            // 12. Guards that are switched off
            await CheckGuardsAsync().ConfigureAwait(false);

            // 13. How fresh the numbers of Insights are
            await CheckInsightsAsync().ConfigureAwait(false);

            // Summary: warnings never read as "All checks passed" (UT-19), and only failures change the exit code.
            Say("");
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
            foreach (RetiredSurfaceEntry entry in LeftoverSettings.Find(ArmadaSettings.DefaultSettingsPath))
                Warn(Markup.Escape(LeftoverSettings.IsSecret(entry)
                    ? ArmadaSettings.DefaultSettingsPath + " holds " + entry.Name + " in the clear. The next start of the Admiral moves it to " + entry.Replacement + ". If it stays after a start, the Admiral cannot write the file or the vault: its log says which."
                    : ArmadaSettings.DefaultSettingsPath + " still holds " + entry.Name + ", which 2.0.0 does not read. Remove the line. Use instead: " + entry.Replacement));
        }

        /// <summary>
        /// Print a warning row and count it for the summary (UT-19): every WARN row goes through here.
        /// </summary>
        private void Warn(string markup)
        {
            _Report.Add(DoctorCheckStatusEnum.Warn, Markup.Remove(markup));
            if (!_Json) AnsiConsole.MarkupLine("[gold1]WARN[/]  " + markup);
        }

        private void Pass(string markup)
        {
            _Report.Add(DoctorCheckStatusEnum.Pass, Markup.Remove(markup));
            if (!_Json) AnsiConsole.MarkupLine("[green]PASS[/]  " + markup);
        }

        private void Fail(string markup)
        {
            _Report.Add(DoctorCheckStatusEnum.Fail, Markup.Remove(markup));
            if (!_Json) HelmConsole.Error.MarkupLine("[red]FAIL[/]  " + markup);
        }

        private void Say(string markup)
        {
            _Report.AddDetail(Markup.Remove(markup));
            if (!_Json) AnsiConsole.MarkupLine(markup);
        }

        private void WriteSummary(int issues)
        {
            _Report.Summary = DoctorSummary.Text(issues, _Report.Warnings);
            _Report.Issues = issues;
            if (_Json) WriteJson(_Report);
            else AnsiConsole.MarkupLine("[" + DoctorSummary.Color(issues, _Report.Warnings) + "]" + Markup.Escape(_Report.Summary) + "[/]");
        }

        private int CheckSettings()
        {
            if (File.Exists(ArmadaSettings.DefaultSettingsPath))
            {
                Pass("Settings file exists");
                try
                {
                    ArmadaSettings loaded = ArmadaSettings.LoadAsync().GetAwaiter().GetResult();
                    Pass("Settings file is valid JSON");
                    foreach (string finding in RecoveryLimitFindings(loaded)) Warn(Markup.Escape(finding));
                    return 0;
                }
                catch (Exception ex)
                {
                    Fail($"Settings file is invalid: {Markup.Escape(ex.Message)}");
                    Say($"        Fix: Delete {Markup.Escape(ArmadaSettings.DefaultSettingsPath)} and run any command to regenerate.");
                    return 1;
                }
            }
            else
            {
                Warn("No settings file (will be auto-created on first use)");
                return 0;
            }
        }

        /// <summary>
        /// One line per recovery limit that is set above its cap, MaxRecoveryAttempts, and so does less than it says.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>The lines. Empty when every limit is within the cap.</returns>
        internal static List<string> RecoveryLimitFindings(ArmadaSettings settings)
        {
            List<string> findings = new List<string>();
            AddAboveCap(findings, nameof(ArmadaSettings.MaxModelTimeoutRecoveries), settings.MaxModelTimeoutRecoveries, settings.MaxRecoveryAttempts, "");
            AddAboveCap(findings, nameof(ArmadaSettings.MaxHostLostRecoveries), settings.MaxHostLostRecoveries, settings.MaxRecoveryAttempts, "");
            // A model profile with its own MaxResumes has that number as the cap instead.
            AddAboveCap(findings, nameof(ArmadaSettings.UnclassifiedResumeLimit), settings.UnclassifiedResumeLimit, settings.MaxRecoveryAttempts, " for captains whose model profile sets no MaxResumes");
            return findings;
        }

        private static void AddAboveCap(List<string> findings, string name, int limit, int cap, string scope)
        {
            if (limit <= cap) return;
            findings.Add(name + " is " + limit + ", above its cap: MaxRecoveryAttempts is " + cap + ", so Armada uses " + cap + scope
                + ". Raise MaxRecoveryAttempts to " + limit + " or lower " + name + " to " + cap + " in settings.json.");
        }

        private int CheckGit()
        {
            if (RuntimeDetectionService.IsCommandAvailable("git"))
            {
                Pass("git is available");
                return 0;
            }
            else
            {
                Fail("git is not available on PATH");
                Say("        Fix: Install git from https://git-scm.com/");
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
                    Pass($"{rt} runtime available");
                }
                return 0;
            }
            else
            {
                Fail("No agent runtimes found on PATH");
                Say($"        Fix: {RuntimeDetectionService.GetInstallHint(AgentRuntimeEnum.ClaudeCode)}");
                return 1;
            }
        }

        private Task<int> CheckDatabaseAsync()
        {
            string dbPath = GetSettings().DatabasePath;
            if (File.Exists(dbPath))
            {
                Pass("Database file exists");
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
                    Pass("Admiral server is running");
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
                Fail("Admiral at " + Markup.Escape(target.BaseUrl) + " is not reachable");
                Say("        Fix: check the URL, rest.hostname on the server, the firewall, and the proxy. See docs/REMOTE_SERVER.md.");
                return 1;
            }

            Pass("Admiral at " + Markup.Escape(target.BaseUrl) + " is reachable");
            if (target.SendsCredentialInsecurely)
                Warn("The credential travels over plain HTTP; use an https:// URL through a TLS-terminating proxy");

            return await CheckCredentialAsync(target).ConfigureAwait(false);
        }

        private async Task<int> CheckCredentialAsync(AdmiralTarget target)
        {
            try
            {
                await GetAsync<ArmadaStatus>("/api/v1/status").ConfigureAwait(false);
                Pass("Credential accepted (" + Markup.Escape(target.DescribeCredential()) + ")");
                return 0;
            }
            catch (AdmiralTargetException ex)
            {
                Fail("" + Markup.Escape(ex.Message));
                return 1;
            }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException || ex is TaskCanceledException)
            {
                Fail("The Admiral did not answer its status: " + Markup.Escape(ex.Message));
                return 1;
            }
        }

        // An Admiral without the route (404) is older than the check, which is a note. Anything else leaves something
        // unchecked, and that warns, so the summary cannot say that all checks passed.
        private void NotChecked(string what, Exception ex)
        {
            if (ex is System.Net.Http.HttpRequestException http && http.StatusCode == System.Net.HttpStatusCode.NotFound)
                Say("[dim]SKIP  " + what + " (this Admiral is older than this check)[/]");
            else
                Warn(what + " could not be checked: " + Markup.Escape(DoctorSkip.Reason(ex)));
        }

        private async Task CheckSecretExpiryAsync()
        {
            EnumerationResult<Secret>? secrets;
            try
            {
                secrets = await GetAllAsync<Secret>("/api/v1/secrets").ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is AdmiralTargetException || ex is System.Net.Http.HttpRequestException || ex is TaskCanceledException)
            {
                NotChecked("Secrets near their expiry", ex);
                return;
            }

            DateTime now = DateTime.UtcNow;
            foreach (Secret secret in secrets?.Objects ?? new List<Secret>())
            {
                SecretExpiryStageEnum stage = SecretExpiry.StageOf(secret, now);
                if (stage == SecretExpiryStageEnum.None) continue;
                string when = stage == SecretExpiryStageEnum.Expired ? "expired on " : "expires on ";
                Warn("Secret " + Markup.Escape(secret.Name) + " " + when + secret.ExpiresUtc!.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ". Replace it with [green]armada secret replace " + Markup.Escape(secret.Name) + "[/].");
            }
        }

        private async Task<int> CheckStalledCaptainsAsync()
        {
            try
            {
                EnumerationResult<Captain>? captainResult = await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false);
                List<Captain>? captains = captainResult?.Objects;
                if (captains == null) return 0;

                List<Captain> stalled = captains.FindAll(c => c.State == CaptainStateEnum.Stalled);
                if (stalled.Count > 0)
                {
                    Fail($"{stalled.Count} stalled captain(s)");
                    foreach (Captain c in stalled)
                    {
                        Say($"        - {Markup.Escape(c.Name)} ({Markup.Escape(c.Id)})");
                    }
                    Say("        Fix: [green]armada captain stop <name>[/] to recall, or check agent logs with [green]armada log <name>[/].");
                    return 1;
                }
                else if (captains.Count > 0)
                {
                    Pass("No stalled captains");
                }
            }
            catch (Exception ex)
            {
                NotChecked("Stalled captains", ex);
            }

            return 0;
        }

        private async Task<int> CheckRuntimeLoginsAsync()
        {
            EnumerationResult<RuntimeLogin>? loginResult;
            try
            {
                // GET /api/v1/runtime-logins (1.6.0). An older Admiral has no such route.
                loginResult = await GetAllAsync<RuntimeLogin>("/api/v1/runtime-logins").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                NotChecked("Runtime logins", ex);
                return 0;
            }

            List<RuntimeLogin> logins = loginResult?.Objects ?? new List<RuntimeLogin>();
            if (logins.Count == 0)
            {
                Pass("No runtime logins (captains use each host's default login)");
                return 0;
            }

            List<Captain> captains = new List<Captain>();
            try
            {
                EnumerationResult<Captain>? captainResult = await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false);
                if (captainResult?.Objects != null) captains = captainResult.Objects;
            }
            catch (Exception ex)
            {
                NotChecked("The captains of each runtime login", ex);
            }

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
                        Fail("" + indent + text);
                        break;
                    case RuntimeLoginDoctorLevelEnum.Warn:
                        Warn(indent + text);
                        break;
                    case RuntimeLoginDoctorLevelEnum.Pass:
                        Pass("" + indent + text);
                        break;
                    default:
                        Say(line.Depth == 0 ? "[dodgerblue1]INFO[/]  " + text : "      " + indent + "[dim]" + text + "[/]");
                        break;
                }
            }

            return report.Failures;
        }

        private async Task<int> CheckContainmentAsync()
        {
            List<ContainmentFinding> findings = new List<ContainmentFinding>();
            try
            {
                List<ContainmentFinding>? lines = await GetAsync<List<ContainmentFinding>>("/api/v1/doctor").ConfigureAwait(false);
                findings = ContainmentFinding.Select(lines);
                if (lines != null) findings.AddRange(lines.Where(l => l.Name == AntigravityProfileEntries.CheckName || l.Name == DoctorCheckNames.ApprovalTokens || l.Name == DoctorCheckNames.RevealTokens || l.Name == DoctorCheckNames.ToolServers || l.Name == DoctorCheckNames.Toolchains || l.Name == DoctorCheckNames.KeyReaders || l.Name == DoctorCheckNames.ExecutiveCaptains || l.Name == DoctorCheckNames.ScratchStorage || l.Name == DoctorCheckNames.Triggers || l.Name == DoctorCheckNames.Budgets || l.Name == DoctorCheckNames.A2AAddress || l.Name == DoctorCheckNames.ChatConnections || l.Name == DoctorCheckNames.ChatSecrets || l.Name == DoctorCheckNames.ChatChannels));
            }
            catch (Exception ex)
            {
                NotChecked("Containment", ex);
                return 0;
            }

            if (findings.Count == 0) Say("[dim]SKIP  Containment (this Admiral is older than this check)[/]");
            foreach (ContainmentFinding finding in findings)
            {
                string line = Markup.Escape(finding.Name + ": " + finding.Message);
                if (finding.Status == DoctorCheckStatusEnum.Warn) Warn(line);
                else if (finding.Status == DoctorCheckStatusEnum.Pass) Pass("" + line);
                else Fail("" + line);
            }

            return findings.Count(f => f.Status == DoctorCheckStatusEnum.Fail);
        }

        // A guard that is off is a choice, so it warns and never fails.
        private async Task CheckInsightsAsync()
        {
            InsightsRollupStatus? status = null;
            try
            {
                status = await GetAsync<InsightsRollupStatus>("/api/v1/insights/status").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                NotChecked("Insights rollups", ex);
                return;
            }

            if (status == null) Warn("Insights rollups could not be checked: the Admiral answered without them");
            else if (!status.Healthy) Warn(Markup.Escape("Insights: " + status.Problem));
            else Pass("Insights rollups are up to date (" + ((int)(status.Tables.Max(t => t.LagSeconds ?? 0) / 60)).ToString(CultureInfo.InvariantCulture) + " minutes behind)");
        }

        private async Task CheckGuardsAsync()
        {
            GuardsInForce? guards = null;
            try
            {
                guards = await GetAsync<GuardsInForce>("/api/v1/guards/effective").ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                NotChecked("Guards", ex);
                return;
            }

            if (guards == null)
            {
                Warn("Guards could not be checked: the Admiral answered without them");
                return;
            }

            List<GuardExplanation> off = guards.Guards.Where(g => g.Limits.Any(l => !l.Enabled)).ToList();
            foreach (GuardExplanation guard in off) Warn(Markup.Escape("Guard " + guard.Guard + " is off: nothing limits " + guard.Counts + ". Switch it on with: armada guard set " + guard.Limits.First(l => !l.Enabled).Setting + " --on"));
            if (off.Count == 0) Pass("Every guard is on");
        }

        // A remote Admiral cannot see the profile of this machine, where a Harbor may run its captains.
        private void CheckOwnAntigravityProfile()
        {
            ArmadaSettings local = GetSettings();
            List<string> entries = AntigravityProfileEntries.Find(null, local.McpPort, ArmadaMcpConfigBuilder.DefaultHost);
            if (entries.Count > 0) Warn(Markup.Escape(AntigravityProfileEntries.CheckName + ": if a Harbor on this machine runs Antigravity captains, " + AntigravityProfileEntries.Describe(null, entries)));
        }

        private async Task CheckPromptTemplatesAsync()
        {
            List<PromptTemplate> templates = new List<PromptTemplate>();
            try
            {
                templates = await ArmadaPaging.ReadAllAsync(new PagedQuery(), (query, ct) => GetAsync<EnumerationResult<PromptTemplate>>("/api/v1/prompt-templates" + PagingArguments.Querystring(query))).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                NotChecked("Prompt templates", ex);
                return;
            }

            List<string> findings = PromptTemplateFindings(templates);
            foreach (string finding in findings) Warn(Markup.Escape(finding));
            if (findings.Count == 0) Pass("Armada fills every placeholder in the " + templates.Count + " prompt templates");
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
                EnumerationResult<Mission>? missionResult = await GetAllAsync<Mission>("/api/v1/missions?status=Failed").ConfigureAwait(false);
                List<Mission>? missions = missionResult?.Objects;
                if (missions != null && missions.Count > 0)
                {
                    Warn($"{missions.Count} failed mission(s)");
                    foreach (Mission m in missions)
                    {
                        Say($"        - {Markup.Escape(m.Title)} ({Markup.Escape(m.Id)})");
                    }
                    Say("        Fix: [green]armada mission retry <id>[/] to retry.");
                    return 0; // Warning, not failure
                }
            }
            catch (Exception ex)
            {
                NotChecked("Failed missions", ex);
            }

            return 0;
        }
    }
}
