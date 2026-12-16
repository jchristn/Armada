namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 155 (1.8.0, hosted platform): the tenant lifecycle state (<c>tenants.state</c>, <c>state_reason</c>,
    /// <c>state_changed_utc</c>, <c>deletion_scheduled_utc</c>), the per-tenant limits (<c>tenant_entitlements</c>, one
    /// row per tenant, absent means unlimited), and the idempotency record of tenant creation
    /// (<c>tenant_create_requests</c>, kept 24 hours). Every new tenants column is nullable and a null state reads as
    /// Active, so an upgraded database keeps every tenant working. Defined once for both providers.
    /// </summary>
    internal static class HostedTenancySchema
    {
        internal const int Version = 155;

        internal const string EntitlementsTable = "tenant_entitlements";

        internal const string CreateRequestsTable = "tenant_create_requests";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the tenant state, tenant entitlements and tenant creation idempotency")
            .AddColumn("tenants", new SchemaColumn("state", SchemaColumnTypeEnum.Text, length: 32))
            .AddColumn("tenants", new SchemaColumn("state_reason", SchemaColumnTypeEnum.Text, length: 1024))
            .AddColumn("tenants", new SchemaColumn("state_changed_utc", SchemaColumnTypeEnum.Timestamp))
            .AddColumn("tenants", new SchemaColumn("deletion_scheduled_utc", SchemaColumnTypeEnum.Timestamp))
            .CreateTable(new SchemaTable(EntitlementsTable, new[]
            {
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false, length: 256, primaryKey: true),
                new SchemaColumn("plan_name", SchemaColumnTypeEnum.Text, length: 128),
                new SchemaColumn("max_users", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("max_captains", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("max_harbors", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("max_vessels", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("max_concurrent_missions", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("retention_days", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateTable(new SchemaTable(CreateRequestsTable, new[]
            {
                new SchemaColumn("idempotency_key", SchemaColumnTypeEnum.Text, nullable: false, length: 128, primaryKey: true),
                new SchemaColumn("request_hash", SchemaColumnTypeEnum.Text, nullable: false, length: 64),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, length: 256),
                new SchemaColumn("response_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_tenant_create_requests_created", CreateRequestsTable, false, "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
