namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Seeds the organization and then six weeks of its life.
    /// </summary>
    public sealed class OrganizationStorySeeder
    {
        private readonly DatabaseDriver _Db;
        private readonly string _DatabasePath;
        private readonly ArmadaSettings _Settings;
        private readonly SecretProtector _Protector;
        private readonly LoggingModule _Logging;
        private readonly DemoPeople _People;
        private readonly DemoSeedOptions _Options;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="databasePath">Its file.</param>
        /// <param name="settings">Settings of the Admiral.</param>
        /// <param name="protector">Encrypts the made-up secrets with the key of this data directory.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="people">People.</param>
        /// <param name="options">Options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OrganizationStorySeeder(DatabaseDriver db, string databasePath, ArmadaSettings settings, SecretProtector protector, LoggingModule logging, DemoPeople people, DemoSeedOptions options)
        {
            _Db = db ?? throw new ArgumentNullException(nameof(db));
            _DatabasePath = databasePath ?? throw new ArgumentNullException(nameof(databasePath));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Protector = protector ?? throw new ArgumentNullException(nameof(protector));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _People = people ?? throw new ArgumentNullException(nameof(people));
            _Options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// Seed.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task SeedAsync()
        {
            DateTime now = DateTime.UtcNow;
            DateTime started = now.AddDays(-DemoStory.Days);
            List<Captain> before = await _Db.Captains.EnumerateAsync().ConfigureAwait(false);
            await new OrganizationSeeder(_Db, _Settings, _Logging, _People, _Options.Captains, _Options.DataDirectory, started).SeedAsync().ConfigureAwait(false);
            if (_Options.Captains != DemoCaptainsEnum.None)
            {
                // The captains of the first part exist for their pages only: new work goes to those that can do it.
                foreach (Captain captain in before)
                {
                    if (captain.Runtime != AgentRuntimeEnum.ApiEndpoint) captain.LoginId = null;
                    captain.AllowedDuties = new List<DutyEnum> { DutyEnum.Research };
                    await _Db.Captains.UpdateAsync(captain).ConfigureAwait(false);
                }
            }

            DeliverySeeder delivery = new DeliverySeeder(_Db, _Settings, _Logging, _Options.DataDirectory);
            Dictionary<string, Employee> employees = (await _Db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(Constants.DefaultTenantId)).ConfigureAwait(false)).ToDictionary(e => e.Name, StringComparer.Ordinal);
            DemoStory prepared = await StoryAsync(null, now, employees).ConfigureAwait(false);
            await delivery.PrepareAsync(prepared, _Protector).ConfigureAwait(false);

            await HistoryAsync(prepared, delivery, now, started).ConfigureAwait(false);
            TenantMetadata tenant = await _Db.Tenants.ReadAsync(Constants.DefaultTenantId).ConfigureAwait(false) ?? throw new InvalidOperationException("The tenant is missing.");
            await new InsightsRollupService(_Db, _Settings, _Logging, new LineageRetrospectiveService(_Db, _Logging)).RunTenantAsync(tenant).ConfigureAwait(false);
        }

        private async Task HistoryAsync(DemoStory prepared, DeliverySeeder delivery, DateTime now, DateTime started)
        {
            using DemoRows rows = new DemoRows(_DatabasePath, Constants.DefaultTenantId, now);
            DemoStory story = await StoryAsync(rows, now, prepared.Employees).ConfigureAwait(false);
            foreach (KeyValuePair<string, Secret> secret in prepared.Secrets) story.Secrets[secret.Key] = secret.Value;
            await BackdateAsync(story, started).ConfigureAwait(false);
            await new WorkHistorySeeder(story).SeedAsync().ConfigureAwait(false);
            await new FeatureSeeder(story).SeedAsync().ConfigureAwait(false);
            await new ConversationSeeder(story).SeedAsync().ConfigureAwait(false);
            await new RoutineSeeder(story, _Options.OrdersActive).SeedAsync().ConfigureAwait(false);
            // Nobody outside asks for the standards of the fleet, so the Agent Cards do not list them.
            await story.Rows.ExecuteAsync("INSERT INTO employee_card_skills (employee_id, skill_key, tenant_id, position, hidden, updated_by_user_id, last_update_utc) SELECT employee_id, 'skill-' || skill_id, tenant_id, 0, 1, created_by_user_id, @at FROM employee_skills",
                new Row { ["at"] = started }).ConfigureAwait(false);
            await delivery.SeedAsync(story).ConfigureAwait(false);
            await new OversightSeeder(story).SeedAsync().ConfigureAwait(false);
            await new ShowcaseSeeder(story, _Options.FreezeReleased).SeedAsync().ConfigureAwait(false);
            await new ConversationFolderSeeder(story).SeedAsync().ConfigureAwait(false);
            await rows.CommitAsync().ConfigureAwait(false);
        }

        private async Task<DemoStory> StoryAsync(DemoRows? rows, DateTime now, Dictionary<string, Employee> employees)
        {
            DemoStory story = new DemoStory(rows, _People, _Options.Captains, now);
            foreach (KeyValuePair<string, Employee> employee in employees) story.Employees[employee.Key] = employee.Value;
            foreach (Vessel vessel in await _Db.Vessels.EnumerateAsync().ConfigureAwait(false)) story.Vessels[vessel.Name] = vessel;
            foreach (Captain captain in await _Db.Captains.EnumerateAsync().ConfigureAwait(false)) story.Captains[captain.Name] = captain;
            foreach (StandingOrder order in (await _Db.StandingOrders.EnumeratePageAsync(new EnumerationQuery { MaxResults = 50 }, ScopedEnumerationFilter.ForTenant(Constants.DefaultTenantId)).ConfigureAwait(false)).Objects) story.Orders[order.Definition.Title] = order;
            return story;
        }

        // The organization is as old as its history. The Local Engineer was changed two weeks ago.
        private static async Task BackdateAsync(DemoStory story, DateTime started)
        {
            foreach (string table in new[] { "tenants", "employees", "employee_revisions", "employee_authority_items", "standing_orders", "standing_order_revisions", "vessels", "fleets", "captains" })
                await story.Rows.ExecuteAsync("UPDATE " + table + " SET created_utc = @at", new Row { ["at"] = started }).ConfigureAwait(false);
            // A new conversation starts with the newest captain.
            await story.Rows.ExecuteAsync("UPDATE captains SET created_utc = @at WHERE name = 'claude-1'", new Row { ["at"] = started.AddHours(1) }).ConfigureAwait(false);
            await story.Rows.ExecuteAsync("UPDATE employee_revisions SET created_utc = @at WHERE employee_id = @id AND revision_number > 1", new Row { ["at"] = story.Ago(14), ["id"] = story.IdOf("Local Engineer") }).ConfigureAwait(false);
            await story.Rows.ExecuteAsync("UPDATE employees SET created_utc = @at WHERE id = @id", new Row { ["at"] = story.Ago(19), ["id"] = story.IdOf("Translator") }).ConfigureAwait(false);
            // The administrator applied the manifest, but the executives are the owner's: the owner talks to them, answers what
            // they ask and opens their office. Without this a reviewer who owns the history reads its conversations with the VP
            // of Product and is then told that the executive does not exist.
            await story.Rows.ExecuteAsync("UPDATE employees SET owner_user_id = @owner WHERE has_office = 1 AND is_built_in = 0", new Row { ["owner"] = story.People.OwnerId }).ConfigureAwait(false);
        }
    }
}
