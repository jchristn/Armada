namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Says what the upgrade to 2.0 would do to an installation, without changing anything (AG-1.7):
    /// <c>armada doctor --upgrade-check</c> prints it, and the Admiral runs it before it migrates and stops on a blocker.
    /// What it says about moved rows comes from the plans the upgrade steps carry out, so both agree. Holds no state
    /// between calls.
    /// </summary>
    public class UpgradeCheckService
    {
        /// <summary>
        /// Subject of the finding about a database that is too old or too new for this build.
        /// </summary>
        internal const string SchemaVersionSubject = "schema version";

        private readonly ArmadaSettings _Settings;
        private readonly Func<string, string?> _ReadEnvironment;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings of the installation.</param>
        /// <param name="readEnvironment">Environment reader, for tests.</param>
        /// <exception cref="ArgumentNullException">The settings are missing.</exception>
        public UpgradeCheckService(ArmadaSettings settings, Func<string, string?>? readEnvironment = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _ReadEnvironment = readEnvironment ?? Environment.GetEnvironmentVariable;
        }

        /// <summary>
        /// Check the installation.
        /// </summary>
        /// <param name="driver">Driver of the installation's database. Only what it would migrate to is read from it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was found.</returns>
        /// <exception cref="ArgumentNullException">The driver is missing.</exception>
        /// <exception cref="System.Data.Common.DbException">The database cannot be read.</exception>
        public async Task<UpgradeCheckReport> CheckAsync(DatabaseDriver driver, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(driver);
            UpgradeCheckReport report = new UpgradeCheckReport { TargetSchemaVersion = driver.GetLatestSchemaVersion() };
            ReadOnlyDatabase? database = await ReadOnlyDatabase.OpenAsync(_Settings, token).ConfigureAwait(false);
            if (database == null) return report;
            await using (database.ConfigureAwait(false))
            {
                SchemaStepContext context = database.Context;
                if (await context.TableExistsAsync("schema_migrations", token).ConfigureAwait(false))
                    report.CurrentSchemaVersion = (int)await context.CountAsync("SELECT COALESCE(MAX(version), 0) FROM schema_migrations", token).ConfigureAwait(false);
                if (report.CurrentSchemaVersion <= 0) return report;
                if (!CheckVersion(report)) return report;

                report.Drops.AddRange((await SchemaClosingPhase.FindPendingAsync(context, driver.SchemaPlan.Removals, token).ConfigureAwait(false)).Select(r => r.Label));
                bool from1x = report.CurrentSchemaVersion <= MigrationBackupService.LastSchemaVersionBefore20;
                report.UpgradePending = from1x || report.Drops.Count > 0;
                if (!report.UpgradePending) return report;

                PersonaMovePlan? personas = await PersonaMovePlan.ReadAsync(context, token).ConfigureAwait(false);
                if (personas != null) AddPersonas(report, personas);
                else if (from1x)
                    report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Schema, UpgradeFindingSeverityEnum.Blocker, "personas", "The database says it is at schema version " + report.CurrentSchemaVersion + " but has no persona table. Restore a backup of it."));

                MuxDirectoryPlan mux = await MuxDirectoryPlan.ReadAsync(context, token).ConfigureAwait(false);
                report.Moves.Add(new UpgradeCount("Mux captains to bind to a login", mux.Captains.Count(c => c.Directory != null)));
                report.Moves.Add(new UpgradeCount("captains to free of the configDirectory option", mux.Captains.Count));
                report.Findings.AddRange(mux.Findings);
                await UpgradeCheckMoves.AddAsync(context, report, personas, token).ConfigureAwait(false);
                await AddAutoApproveAsync(context, report, token).ConfigureAwait(false);
                await AddDefaultCredentialsAsync(context, report, token).ConfigureAwait(false);
                await AddClientsAsync(context, report, token).ConfigureAwait(false);
            }

            AddSettings(report);
            AddBackup(report);
            report.Moves.RemoveAll(m => m.Count == 0);
            UpgradeReportBounds.Apply(report);
            return report;
        }

        private static bool CheckVersion(UpgradeCheckReport report)
        {
            string? problem = null;
            if (report.CurrentSchemaVersion > report.TargetSchemaVersion)
                problem = "The database is at schema version " + report.CurrentSchemaVersion + ", which is newer than this build (" + report.TargetSchemaVersion + "). Install the newer build.";
            else if (MinimumUpgradeSource.IsTooOld(report.CurrentSchemaVersion))
                problem = "The database is at schema version " + report.CurrentSchemaVersion + ", older than " + MinimumUpgradeSource.Release + ". Install " + MinimumUpgradeSource.Release + ", start it once, and then upgrade.";
            if (problem == null) return true;
            report.UpgradePending = MinimumUpgradeSource.IsTooOld(report.CurrentSchemaVersion);
            report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Schema, UpgradeFindingSeverityEnum.Blocker, SchemaVersionSubject, problem));
            return false;
        }

        private static void AddPersonas(UpgradeCheckReport report, PersonaMovePlan plan)
        {
            List<LegacyPersona> personas = plan.Personas.Personas.Where(p => !p.Stored && !p.Copied).ToList();
            report.Moves.Add(new UpgradeCount("personas to become employees", personas.Count));
            report.Moves.Add(new UpgradeCount("built-in employees to add to other tenants", plan.Personas.Personas.Count(p => !p.Stored && p.Copied)));
            report.Moves.Add(new UpgradeCount("captain priorities to move", personas.Sum(p => p.Employee.CaptainPriorities.Count)));
            report.Moves.Add(new UpgradeCount("ladder rungs to move", personas.Sum(p => p.Employee.Ladder.Count)));
            foreach (KeyValuePair<LegacyPersonaReference, List<LegacyNameUse>> table in plan.Uses)
                report.Moves.Add(new UpgradeCount("rows of " + table.Key.Table + " to get an employee", table.Value.Where(u => plan.Personas.Resolve(u.TenantId, u.Name, out bool _) != null).Sum(u => u.Rows)));
            report.Moves.Add(new UpgradeCount("captains with allowed personas to restrict by duty", plan.Captains.Count));
            report.Moves.Add(new UpgradeCount("project profile overrides to key by employee", plan.Profiles.Sum(p => p.Keyed)));
            report.Findings.AddRange(plan.Findings);
        }

        private async Task AddAutoApproveAsync(SchemaStepContext context, UpgradeCheckReport report, CancellationToken token)
        {
            report.Findings.AddRange((await AutoApprovePlan.ReadAsync(context, token).ConfigureAwait(false)).Findings);

            report.Findings.AddRange((await ConversationAutoApprovePlan.ReadAsync(context, token).ConfigureAwait(false)).Findings);

            if (_Settings.Permissions.TurnDefaultPolicy == CliPermissionPolicyEnum.Bypass)
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.AutoApprove, UpgradeFindingSeverityEnum.Warning, "permissions.turnDefaultPolicy",
                    "The turns of every conversation run commands without asking. The upgrade sets this when ask.captainAutoApprove was on. Set it to ApproveInArmada to be asked."));
        }

        private static async Task AddDefaultCredentialsAsync(SchemaStepContext context, UpgradeCheckReport report, CancellationToken token)
        {
            // The values themselves never reach the report.
            List<bool> passwords = await context.QueryAsync("SELECT password_sha256, active FROM users WHERE LOWER(email) = '" + Constants.DefaultUserEmail + "'",
                reader => BlackBoxSqlDialect.ReadBool(reader["active"], true) && PasswordHasher.MatchesDefaultPassword(BlackBoxSqlDialect.ReadString(reader["password_sha256"])), token).ConfigureAwait(false);
            if (passwords.Contains(true))
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredential, UpgradeFindingSeverityEnum.Warning, Constants.DefaultUserEmail,
                    Constants.DefaultUserEmail + " still has the password every installation starts with. 2.0 stops accepting it. Change it before you upgrade, or you lose that sign-in."));

            if (!await context.ColumnExistsAsync("credentials", "bearer_token", token).ConfigureAwait(false)) return;
            List<bool> tokens = await context.QueryAsync("SELECT active FROM credentials WHERE bearer_token = '" + Constants.DefaultBearerToken + "'", reader => BlackBoxSqlDialect.ReadBool(reader["active"], true), token).ConfigureAwait(false);
            if (tokens.Contains(true))
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredential, UpgradeFindingSeverityEnum.Warning, "default token",
                    "The token every installation starts with is still accepted. 2.0 disables it. Give what uses it a token of its own."));
        }

        private static async Task AddClientsAsync(SchemaStepContext context, UpgradeCheckReport report, CancellationToken token)
        {
            report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Client, UpgradeFindingSeverityEnum.Warning, "clients",
                "Update the CLI with its TUI, the VS Code extension, the mobile app, programs on the .NET SDK and scripts that name personas to 2.0.0. See docs/UPGRADING.md."));
            List<string> harbors = (await context.QueryAsync("SELECT name, protocol_version FROM harbors ORDER BY name", reader =>
            {
                string version = reader.IsDBNull(1) ? "" : reader.GetString(1);
                return version.Length > 0 && !version.StartsWith("0.", StringComparison.Ordinal) && !version.StartsWith("1.", StringComparison.Ordinal) ? "" : reader.GetString(0);
            }, token).ConfigureAwait(false)).Where(name => name.Length > 0).ToList();
            if (harbors.Count > 0)
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Client, UpgradeFindingSeverityEnum.Warning, "Harbors",
                    "Install the 2.0.0 Harbor on " + Sample(harbors) + ". The Admiral refuses an older one, so they take no work until then.", harbors.Count));
        }

        private void AddSettings(UpgradeCheckReport report)
        {
            // The first start renames what only got a new name, so those keys ask nothing of anybody.
            string moved = RenamedSettings(out bool renames);
            List<RetiredSurfaceEntry> keys = RetiredSettingsScan.Scan(moved);
            if (renames)
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Setting, UpgradeFindingSeverityEnum.Info, "settings.json", "The first start gives the settings that have a new name in 2.0 that name, with the value they have, and keeps a copy of the old file beside it."));
            List<RetiredSurfaceEntry> secrets = keys.Where(LeftoverSettings.IsSecret).ToList();
            foreach (RetiredSurfaceEntry key in secrets)
            {
                // The settings read the password every 1.x installation shipped with as none, so there is nothing to move.
                bool shipped = SettingsSecretSlot.All.Any(slot => String.Equals(slot.Path, key.Name, StringComparison.OrdinalIgnoreCase) && slot.SecretName == "settings.remote-control-password" && slot.ReadValue(_Settings) == null);
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Setting, UpgradeFindingSeverityEnum.Info, key.Name, shipped
                    ? "It is the password every 1.x installation started with. 2.0 does not accept it and takes it out of settings.json. Remote access needs a password of your own before it can be turned on."
                    : "The first start moves " + key.Name + " into the vault and takes it out of settings.json. It becomes " + key.Replacement + "."));
            }

            foreach (RetiredSurfaceEntry key in keys.Except(secrets))
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Setting, UpgradeFindingSeverityEnum.Info, key.Name, "2.0 ignores the setting " + key.Name + (key.Replacement.StartsWith("nothing: ", StringComparison.Ordinal) ? ". Nothing replaces it: " + key.Replacement.Substring("nothing: ".Length) : ". Use instead: " + key.Replacement) + "."));

            bool templated = !String.IsNullOrEmpty(_ReadEnvironment("KUBERNETES_SERVICE_HOST"));
            if (keys.Count > 0 && templated)
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.SettingsTemplate, UpgradeFindingSeverityEnum.Warning, "settings template",
                    "settings.json is written from a template at every start (the armada-admiral-settings ConfigMap in k8s/), so change it there. Remove: " + String.Join(", ", keys.Select(k => k.Name)) + "."
                    + (secrets.Count == 0 ? "" : " The secrets among them are in the vault after the first start; until they are out of the template, each start reads them from it again.")));
        }

        private string RenamedSettings(out bool renames)
        {
            renames = false;
            string text = "";
            try
            {
                if (File.Exists(_Settings.EffectiveSettingsFilePath)) text = File.ReadAllText(_Settings.EffectiveSettingsFilePath);
                renames = SettingsNameMove.TryMove(text, out string moved);
                return moved;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                return text;
            }
        }

        private void AddBackup(UpgradeCheckReport report)
        {
            if (_Settings.Database.Type == DatabaseTypeEnum.Sqlite || MigrationBackupService.ConfirmsExactly(_Settings.Database, _ReadEnvironment, report.TargetSchemaVersion)) return;
            string version = report.TargetSchemaVersion.ToString(CultureInfo.InvariantCulture);
            report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Backup, UpgradeFindingSeverityEnum.Blocker, "backup",
                "No backup is confirmed. Back up the database (for example: " + MigrationBackupService.BuildDumpCommand(_Settings.Database, report.TargetSchemaVersion) + "), then set database.confirmedBackupForSchemaVersion or "
                + MigrationBackupService.ConfirmBackupEnvVar + " to " + version + "."));
        }

        private static string Sample(List<string> names)
        {
            const int shown = 10;
            string text = String.Join(", ", names.Take(shown));
            return names.Count > shown ? text + " and " + (names.Count - shown) + " more" : text;
        }
    }
}
