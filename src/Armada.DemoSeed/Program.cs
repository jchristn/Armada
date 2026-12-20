namespace Armada.DemoSeed
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Security;
    using Armada.Core.Settings;
    using Armada.DemoSeed.Organization;
    using Armada.DemoSeed.StandIns;
    using SyslogLogging;

    /// <summary>
    /// Seeds an Armada data directory for the store reviewer demo and store screenshots: settings.json, armada.db with
    /// fictional fleets, vessels, captains, model profiles, a mixed open and frontier pipeline, voyages and missions,
    /// stage outcomes, an admin password and a non-admin reviewer user, and demo-ids.json for the screenshot script.
    /// See docs/DEMO_ADMIRAL.md.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Entry point.
        /// </summary>
        /// <param name="args">See <see cref="DemoSeedOptions"/>.</param>
        /// <returns>0 on success, 2 on bad arguments, 1 on failure.</returns>
        public static async Task<int> Main(string[] args)
        {
            if (args.Length > 1 && args[0] == "stand-in") return await StandInCaptain.RunAsync(args[1], args[2..]).ConfigureAwait(false);

            if (args.Length == 2 && args[0] is "live" or "session") return await PlayLiveAsync(args[0], args[1]).ConfigureAwait(false);

            DemoSeedOptions options;
            try
            {
                options = DemoSeedOptions.Parse(args);
            }
            catch (ArgumentException ex)
            {
                Console.Error.WriteLine("ERROR: " + ex.Message);
                Console.Error.WriteLine("Usage: Armada.DemoSeed --data-dir <dir> [--settings-data-dir /app/data] [--admiral-port 7890] [--mcp-port 7891] [--hostname 127.0.0.1] [--reviewer-email reviewer@example.com] [--tunnel-url http://proxy.example:7893/tunnel] [--instance-id armada-demo] [--captains none|scripted|real] [--owner reviewer|admin] [--freeze active|released] [--orders paused|active]");
                Console.Error.WriteLine("Passwords: --admin-password and --reviewer-password, or " + DemoSeedOptions.AdminPasswordVariable + " and " + DemoSeedOptions.ReviewerPasswordVariable + "; the tunnel password comes from " + DemoSeedOptions.TunnelPasswordVariable + ".");
                return 2;
            }

            try
            {
                Directory.CreateDirectory(options.DataDirectory);
                string dbDirectory = Path.Combine(options.DataDirectory, "db");
                Directory.CreateDirectory(dbDirectory);
                string dbPath = Path.Combine(dbDirectory, Constants.DefaultDatabaseFilename);
                if (File.Exists(dbPath)) throw new IOException(dbPath + " already exists; seed into an empty directory (the reset helper removes it first).");

                ArmadaSettings settings = await WriteSettingsAsync(options).ConfigureAwait(false);

                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                DatabaseSettings dbSettings = new DatabaseSettings();
                dbSettings.Type = DatabaseTypeEnum.Sqlite;
                dbSettings.Filename = dbPath;

                DemoSeedIds ids;
                using (DatabaseDriver db = DatabaseDriverFactory.Create(dbSettings, logging))
                {
                    await db.InitializeAsync().ConfigureAwait(false);
                    await new PromptTemplateService(db, logging).SeedDefaultsAsync().ConfigureAwait(false);
                    UserMaster reviewer = await SeedUsersAsync(db, logging, options).ConfigureAwait(false);
                    // The seeded logins live on the Admiral host, so their usage is keyed by the host id the Admiral will load.
                    string admiralHostId = UsageIdentityFile.Load(options.DataDirectory, logging).HostId;
                    string owner = options.AdministratorOwns ? Constants.DefaultUserId : reviewer.Id;
                    ids = await new DemoWorldSeeder(db, owner, admiralHostId, options.Captains == DemoCaptainsEnum.None ? null : Path.Combine(options.DataDirectory, "git")).SeedAsync().ConfigureAwait(false);
                    ArmadaSettings here = new ArmadaSettings { DataDirectory = options.DataDirectory };
                    here.Vault.MasterKeySource = MasterKeySourceEnum.File;
                    DemoPeople people = new DemoPeople(Constants.DefaultUserId, reviewer.Id, !options.AdministratorOwns);
                    await new OrganizationStorySeeder(db, dbPath, settings, new SecretProtector(MasterKeyProvider.ForSettings(here)), logging, people, options).SeedAsync().ConfigureAwait(false);
                }

                string idsPath = Path.Combine(options.DataDirectory, "demo-ids.json");
                await File.WriteAllTextAsync(idsPath, JsonSerializer.Serialize(ids, new JsonSerializerOptions { WriteIndented = true })).ConfigureAwait(false);
                Console.WriteLine("[demo-seed] seeded " + dbPath);
                Console.WriteLine("MISSION_ID=" + ids.MissionId);
                Console.WriteLine("VOYAGE_ID=" + ids.VoyageId);
                Console.WriteLine("PROFILE_ID=" + ids.ProfileId);
                Console.WriteLine("LOGIN_ID=" + ids.LoginId);
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ERROR: " + ex.Message);
                return 1;
            }
        }

        private static async Task<int> PlayLiveAsync(string part, string baseUrl)
        {
            try
            {
                string password = Environment.GetEnvironmentVariable(DemoSeedOptions.AdminPasswordVariable) ?? throw new InvalidOperationException("Set " + DemoSeedOptions.AdminPasswordVariable + ".");
                LiveStory story = new LiveStory(baseUrl, password);
                if (part == "live") await story.PlayAsync().ConfigureAwait(false);
                else Console.WriteLine(await story.CreateSessionAsync().ConfigureAwait(false));
                return 0;
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArmadaApiException or System.Net.Http.HttpRequestException)
            {
                Console.Error.WriteLine("ERROR: " + ex.Message);
                return 1;
            }
        }

        private static async Task<UserMaster> SeedUsersAsync(DatabaseDriver db, LoggingModule logging, DemoSeedOptions options)
        {
            await new FirstCredentialService(db, logging, options.DataDirectory).EnsureAsync(options.AdminPassword).ConfigureAwait(false);

            UserMaster reviewer = new UserMaster(Constants.DefaultTenantId, options.ReviewerEmail, options.ReviewerPassword);
            reviewer.FirstName = "App";
            reviewer.LastName = "Reviewer";
            reviewer.IsAdmin = false;
            reviewer.IsTenantAdmin = false;
            return await db.Users.CreateAsync(reviewer).ConfigureAwait(false);
        }

        private static async Task<ArmadaSettings> WriteSettingsAsync(DemoSeedOptions options)
        {
            string root = options.SettingsDataDirectory ?? options.DataDirectory;
            string dbPath = Path.Combine(root, "db", Constants.DefaultDatabaseFilename);
            ArmadaSettings settings = new ArmadaSettings();
            settings.DataDirectory = root;
            settings.DatabasePath = dbPath;
            settings.Database.Type = DatabaseTypeEnum.Sqlite;
            settings.Database.Filename = dbPath;
            settings.LogDirectory = Path.Combine(root, "logs");
            settings.DocksDirectory = Path.Combine(root, "docks");
            settings.ReposDirectory = Path.Combine(root, "repos");
            settings.AdmiralPort = options.AdmiralPort;
            settings.McpPort = options.McpPort;
            settings.Rest.Hostname = options.Hostname;
            settings.DataRetentionDays = 0;
            settings.RepositoryHealth.IntervalMinutes = 0;
            settings.SyslogServers = new List<SyslogServer>();
            // No autonomous rescue missions for the seeded failures: the demo should stay as seeded.
            settings.MaxMissionRecoveryAttempts = 0;
            // The seeded logins sit on the Admiral host with no directory behind them. Keep their seeded state: no scheduled
            // verification, no renewal, and no usage capture probing the reviewer machine's own CLIs.
            settings.RuntimeLogins.VerificationEnabled = false;
            settings.RuntimeLogins.RenewalEnabled = false;
            settings.UsageCapture.Enabled = false;
            settings.Vault.MasterKeySource = MasterKeySourceEnum.File;
            // Nothing in the demo may reach a registry of the outside world.
            settings.Publishing.LoopbackOnly = true;
            if (!String.IsNullOrWhiteSpace(options.TunnelUrl))
            {
                settings.RemoteControl.Enabled = true;
                settings.RemoteControl.TunnelUrl = options.TunnelUrl;
                settings.RemoteControl.InstanceId = options.InstanceId;
                settings.RemoteControl.Password = options.TunnelPassword;
            }
            else
            {
                settings.RemoteControl.Enabled = false;
            }

            await settings.SaveAsync(Path.Combine(options.DataDirectory, "settings.json")).ConfigureAwait(false);
            return settings;
        }
    }
}
