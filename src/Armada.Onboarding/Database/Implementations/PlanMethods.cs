namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Plans on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class PlanMethods : IPlanMethods
    {
        private const string _Table = "plans";
        private const string _Columns = "name, display_name, description, monthly_price_cents, currency, provider_price_id, public, max_users, max_captains, max_harbors, max_vessels, max_employees, max_executives, max_concurrent_missions, retention_days, max_artifact_storage_bytes, max_scratch_storage_bytes, max_tool_servers, max_secrets, max_registries, max_standing_orders, max_wakes_per_day, max_triggers, created_utc, last_update_utc";
        private const string _InsertSql = "INSERT INTO plans (name, display_name, description, monthly_price_cents, currency, provider_price_id, public, max_users, max_captains, max_harbors, max_vessels, max_employees, max_executives, max_concurrent_missions, retention_days, max_artifact_storage_bytes, max_scratch_storage_bytes, max_tool_servers, max_secrets, max_registries, max_standing_orders, max_wakes_per_day, max_triggers, created_utc, last_update_utc) VALUES (@name, @display_name, @description, @monthly_price_cents, @currency, @provider_price_id, @public, @max_users, @max_captains, @max_harbors, @max_vessels, @max_employees, @max_executives, @max_concurrent_missions, @retention_days, @max_artifact_storage_bytes, @max_scratch_storage_bytes, @max_tool_servers, @max_secrets, @max_registries, @max_standing_orders, @max_wakes_per_day, @max_triggers, @created_utc, @last_update_utc)";
        private const string _UpdateSql = "UPDATE plans SET display_name = @display_name, description = @description, monthly_price_cents = @monthly_price_cents, currency = @currency, provider_price_id = @provider_price_id, public = @public, max_users = @max_users, max_captains = @max_captains, max_harbors = @max_harbors, max_vessels = @max_vessels, max_employees = @max_employees, max_executives = @max_executives, max_concurrent_missions = @max_concurrent_missions, retention_days = @retention_days, max_artifact_storage_bytes = @max_artifact_storage_bytes, max_scratch_storage_bytes = @max_scratch_storage_bytes, max_tool_servers = @max_tool_servers, max_secrets = @max_secrets, max_registries = @max_registries, max_secrets, max_registries, max_standing_orders = @max_standing_orders, max_wakes_per_day = @max_wakes_per_day, max_triggers = @max_triggers, created_utc = @created_utc, last_update_utc = @last_update_utc WHERE name = @name";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public PlanMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public Task UpsertAsync(Plan plan, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(plan);
            Dictionary<string, object?> p = Params(plan);
            string sql = _InsertSql + " ON CONFLICT (name) DO UPDATE SET display_name = @display_name, description = @description, monthly_price_cents = @monthly_price_cents, currency = @currency, provider_price_id = @provider_price_id, public = @public, max_users = @max_users, max_captains = @max_captains, max_harbors = @max_harbors, max_vessels = @max_vessels, max_employees = @max_employees, max_executives = @max_executives, max_concurrent_missions = @max_concurrent_missions, retention_days = @retention_days, max_artifact_storage_bytes = @max_artifact_storage_bytes, max_scratch_storage_bytes = @max_scratch_storage_bytes, max_tool_servers = @max_tool_servers, max_secrets = @max_secrets, max_registries = @max_registries, max_secrets, max_registries, max_standing_orders = @max_standing_orders, max_wakes_per_day = @max_wakes_per_day, max_triggers = @max_triggers, last_update_utc = @last_update_utc";
            return _Runner.ExecuteAsync(sql, p, token);
        }

        /// <inheritdoc />
        public Task<Plan?> ReadAsync(string name, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE name = @p", new Dictionary<string, object?> { { "p", name } }, Map, token);
        }

        /// <inheritdoc />
        public Task<List<Plan>> ListAsync(CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " ORDER BY monthly_price_cents, name", null, Map, token);
        }

        private static Plan Map(DbDataReader r)
        {
            return new Plan
            {
                Name = Row.Text(r, "name"),
                DisplayName = Row.TextOrNull(r, "display_name"),
                Description = Row.TextOrNull(r, "description"),
                MonthlyPriceCents = Row.Long(r, "monthly_price_cents"),
                Currency = Row.Text(r, "currency"),
                ProviderPriceId = Row.TextOrNull(r, "provider_price_id"),
                Public = Row.Bool(r, "public"),
                Entitlements = new PlanEntitlements
                {
                    MaxUsers = Row.IntOrNull(r, "max_users"),
                    MaxCaptains = Row.IntOrNull(r, "max_captains"),
                    MaxHarbors = Row.IntOrNull(r, "max_harbors"),
                    MaxVessels = Row.IntOrNull(r, "max_vessels"),
                    MaxEmployees = Row.IntOrNull(r, "max_employees"),
                    MaxExecutives = Row.IntOrNull(r, "max_executives"),
                    MaxConcurrentMissions = Row.IntOrNull(r, "max_concurrent_missions"),
                    RetentionDays = Row.IntOrNull(r, "retention_days"),
                    MaxArtifactStorageBytes = Row.LongOrNull(r, "max_artifact_storage_bytes"),
                    MaxScratchStorageBytes = Row.LongOrNull(r, "max_scratch_storage_bytes"),
                    MaxToolServers = Row.IntOrNull(r, "max_tool_servers"),
                    MaxSecrets = Row.IntOrNull(r, "max_secrets"),
                    MaxRegistries = Row.IntOrNull(r, "max_registries"),
                    MaxStandingOrders = Row.IntOrNull(r, "max_standing_orders"),
                    MaxWakesPerDay = Row.IntOrNull(r, "max_wakes_per_day"),
                    MaxTriggers = Row.IntOrNull(r, "max_triggers")
                }
            };
        }

        private static Dictionary<string, object?> Params(Plan x)
        {
            return new Dictionary<string, object?>
            {
                { "name", x.Name },
                { "display_name", x.DisplayName },
                { "description", x.Description },
                { "monthly_price_cents", x.MonthlyPriceCents },
                { "currency", x.Currency },
                { "provider_price_id", x.ProviderPriceId },
                { "public", x.Public },
                { "max_users", x.Entitlements.MaxUsers },
                { "max_captains", x.Entitlements.MaxCaptains },
                { "max_harbors", x.Entitlements.MaxHarbors },
                { "max_vessels", x.Entitlements.MaxVessels },
                { "max_employees", x.Entitlements.MaxEmployees },
                { "max_executives", x.Entitlements.MaxExecutives },
                { "max_concurrent_missions", x.Entitlements.MaxConcurrentMissions },
                { "retention_days", x.Entitlements.RetentionDays },
                { "max_artifact_storage_bytes", x.Entitlements.MaxArtifactStorageBytes },
                { "max_scratch_storage_bytes", x.Entitlements.MaxScratchStorageBytes },
                { "max_tool_servers", x.Entitlements.MaxToolServers },
                { "max_secrets", x.Entitlements.MaxSecrets },
                { "max_registries", x.Entitlements.MaxRegistries },
                { "max_standing_orders", x.Entitlements.MaxStandingOrders },
                { "max_wakes_per_day", x.Entitlements.MaxWakesPerDay },
                { "max_triggers", x.Entitlements.MaxTriggers },
                { "created_utc", DateTime.UtcNow },
                { "last_update_utc", DateTime.UtcNow }
            };
        }
    }
}
