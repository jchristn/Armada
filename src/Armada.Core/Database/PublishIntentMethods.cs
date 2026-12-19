namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Publish intents. The same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class PublishIntentMethods : IPublishIntentMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal PublishIntentMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<PublishIntent?> TryClaimAsync(PublishIntent intent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            if (String.IsNullOrEmpty(intent.ClaimKey)) throw new ArgumentException("An intent is claimed with its claim key.", nameof(intent));
            PublishIntent? held = await ReadStandingAsync(intent.ClaimKey, token).ConfigureAwait(false);
            if (held != null) return held;
            SqlRow row = RowOf(intent);
            try
            {
                await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
                {
                    await _Sql.ExecuteAsync(conn, tx, row.Insert(PublishIntentsSchema.Table), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
                    await WritePartsAsync(conn, tx, intent.Id, intent.Parts, token).ConfigureAwait(false);
                }, token).ConfigureAwait(false);
                return null;
            }
            catch (Exception ex) when (UniqueConstraintViolation.Translate(ex) != null)
            {
                // Somebody claimed it between the read and the insert. The unique index decided.
                return await ReadStandingAsync(intent.ClaimKey, token).ConfigureAwait(false) ?? throw new InvalidOperationException("The claim on " + intent.Package + " " + intent.Version + " moved while it was made. Try again.", ex);
            }
        }

        /// <inheritdoc />
        public async Task<PublishIntent?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await SelectAsync("WHERE id = @id", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<PublishIntent?> ReadStandingAsync(string claimKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(claimKey)) throw new ArgumentNullException(nameof(claimKey));
            return (await SelectAsync("WHERE claim_key = @claim_key", cmd => _Sql.Add(cmd, "@claim_key", claimKey), token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<PublishIntent>> EnumerateByReleaseAsync(string releaseId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(releaseId)) throw new ArgumentNullException(nameof(releaseId));
            return SelectAsync("WHERE release_id = @release_id ORDER BY created_utc, id", cmd => _Sql.Add(cmd, "@release_id", releaseId), token);
        }

        /// <inheritdoc />
        public Task<List<PublishIntent>> EnumerateByMissionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));
            return SelectAsync("WHERE mission_id = @mission_id ORDER BY created_utc, id", cmd => _Sql.Add(cmd, "@mission_id", missionId), token);
        }

        /// <inheritdoc />
        public Task<bool> TryStartPushAsync(string id, string? missionId, CancellationToken token = default)
        {
            return ChangeAsync("push_started_utc = @now, attempts = attempts + 1, mission_id = @mission_id", "state IN ('Intent', 'Partial') AND claim_key IS NOT NULL AND push_started_utc IS NULL", id,
                cmd => _Sql.Add(cmd, "@mission_id", missionId), token);
        }

        /// <inheritdoc />
        public Task<bool> TryClearPushAsync(string id, int attempts, CancellationToken token = default)
        {
            return ChangeAsync("push_started_utc = NULL", "state IN ('Intent', 'Partial') AND attempts = @attempts", id, cmd => _Sql.Add(cmd, "@attempts", attempts), token);
        }

        /// <inheritdoc />
        public async Task<bool> TryMoveAsync(PublishIntent intent, PublishIntentStateEnum from, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            if (intent.State == PublishIntentStateEnum.Abandoned) throw new ArgumentException("An intent is abandoned through TryAbandonAsync.", nameof(intent));
            return await ChangeAsync("state = @state, already_published = @already_published, expected_digest = @expected_digest, registry_digest = @registry_digest, pushed_utc = @pushed_utc, "
                + "confirmed_utc = @confirmed_utc, reason = @reason", "state = @from AND claim_key IS NOT NULL", intent.Id, cmd =>
                {
                    _Sql.Add(cmd, "@state", intent.State.ToString());
                    _Sql.Add(cmd, "@already_published", intent.AlreadyPublished ? 1 : 0);
                    _Sql.Add(cmd, "@expected_digest", intent.ExpectedDigest);
                    _Sql.Add(cmd, "@registry_digest", intent.RegistryDigest);
                    _Sql.AddDate(cmd, "@pushed_utc", intent.PushedUtc);
                    _Sql.AddDate(cmd, "@confirmed_utc", intent.ConfirmedUtc);
                    _Sql.Add(cmd, "@reason", intent.Reason);
                    _Sql.Add(cmd, "@from", from.ToString());
                }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<bool> TryAbandonAsync(string id, string reason, CancellationToken token = default)
        {
            return ChangeAsync("state = 'Abandoned', claim_key = NULL, reason = @reason", "state = 'Intent' AND push_started_utc IS NULL", id, cmd => _Sql.Add(cmd, "@reason", reason), token);
        }

        /// <inheritdoc />
        public Task<bool> TryFreeLostAsync(string id, int attempts, string reason, CancellationToken token = default)
        {
            return ChangeAsync("state = 'Abandoned', claim_key = NULL, push_started_utc = NULL, reason = @reason", "state = 'Pushed' AND pushed_utc IS NULL AND push_started_utc IS NOT NULL AND attempts = @attempts", id, cmd =>
            {
                _Sql.Add(cmd, "@reason", reason);
                _Sql.Add(cmd, "@attempts", attempts);
            }, token);
        }

        /// <inheritdoc />
        public async Task<List<PublishIntent>> EnumerateLostAsync(IReadOnlyCollection<string> harborIds, int limit, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(harborIds);
            if (harborIds.Count == 0) return new List<PublishIntent>();
            List<string> ids = harborIds.ToList();
            string names = String.Join(", ", ids.Select((id, i) => "@harbor" + i));
            return await SelectAsync("WHERE state = 'Pushed' AND push_started_utc IS NOT NULL AND pushed_utc IS NULL AND release_id IN (SELECT release_id FROM " + ReleaseRunsSchema.Table + " WHERE harbor_id IN (" + names + ")) ORDER BY last_update_utc, id" + _Sql.Page(0, limit), cmd =>
            {
                for (int i = 0; i < ids.Count; i++) _Sql.Add(cmd, "@harbor" + i, ids[i]);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task SavePartsAsync(string id, List<PublishIntentPart> parts, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            ArgumentNullException.ThrowIfNull(parts);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + PublishIntentsSchema.PartsTable + " WHERE intent_id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
                await WritePartsAsync(conn, tx, id, parts, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<PublishIntent>> EnumerateAsync(EnumerationQuery query, string? tenantId, PublishIntentStateEnum? state, string? releaseId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> extra = new List<string>();
            if (state.HasValue) extra.Add("state = @state");
            if (releaseId != null) extra.Add("release_id = @release_id");
            string where = SqlPaging.Where(query, tenantId, extra);
            Action<DbCommand> bind = cmd =>
            {
                SqlPaging.Bind(_Sql, cmd, query, tenantId);
                if (state.HasValue) _Sql.Add(cmd, "@state", state.Value.ToString());
                if (releaseId != null) _Sql.Add(cmd, "@release_id", releaseId);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + PublishIntentsSchema.Table + " " + where + ";", bind, token).ConfigureAwait(false);
            List<PublishIntent> page = await SelectAsync(where + SqlPaging.Order(_Sql, query), bind, token).ConfigureAwait(false);
            return EnumerationResult<PublishIntent>.Create(query, page, total);
        }

        private async Task<bool> ChangeAsync(string set, string condition, string id, Action<DbCommand> bind, CancellationToken token)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => changed = await _Sql.ExecuteAsync(conn, tx,
                "UPDATE " + PublishIntentsSchema.Table + " SET " + set + ", last_update_utc = @now WHERE id = @id AND " + condition + ";", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                    bind(cmd);
                }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return changed > 0;
        }

        private async Task<List<PublishIntent>> SelectAsync(string clause, Action<DbCommand> bind, CancellationToken token)
        {
            List<PublishIntent> intents = await _Sql.QueryAsync("SELECT * FROM " + PublishIntentsSchema.Table + " " + clause + ";", bind, ReadPublishIntent, token).ConfigureAwait(false);
            foreach (PublishIntent intent in intents)
            {
                intent.Parts = await _Sql.QueryAsync("SELECT * FROM " + PublishIntentsSchema.PartsTable + " WHERE intent_id = @id ORDER BY ordinal;",
                    cmd => _Sql.Add(cmd, "@id", intent.Id), ReadPublishIntentPart, token).ConfigureAwait(false);
            }

            return intents;
        }

        private async Task WritePartsAsync(DbConnection conn, DbTransaction tx, string intentId, List<PublishIntentPart> parts, CancellationToken token)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                parts[i].IntentId = intentId;
                parts[i].Ordinal = i;
                SqlRow row = RowOf(parts[i]);
                await _Sql.ExecuteAsync(conn, tx, row.Insert(PublishIntentsSchema.PartsTable), cmd => row.Bind(_Sql, cmd), token).ConfigureAwait(false);
            }
        }

        private static SqlRow RowOf(PublishIntent intent)
        {
            return new SqlRow()
                .Value("id", intent.Id)
                .Value("tenant_id", intent.TenantId)
                .Value("registry_id", intent.RegistryId)
                .Value("vessel_id", intent.VesselId)
                .Value("package", intent.Package)
                .Value("version", intent.Version)
                .Value("claim_key", intent.ClaimKey)
                .Value("release_id", intent.ReleaseId)
                .Value("lineage_id", intent.LineageId)
                .Value("employee_id", intent.EmployeeId)
                .Value("mission_id", intent.MissionId)
                .Value("state", intent.State.ToString())
                .Flag("already_published", intent.AlreadyPublished)
                .Value("expected_digest", intent.ExpectedDigest)
                .Value("registry_digest", intent.RegistryDigest)
                .Date("push_started_utc", intent.PushStartedUtc)
                .Date("pushed_utc", intent.PushedUtc)
                .Date("confirmed_utc", intent.ConfirmedUtc)
                .Value("attempts", intent.Attempts)
                .Value("reason", intent.Reason)
                .Date("created_utc", intent.CreatedUtc)
                .Date("last_update_utc", intent.LastUpdateUtc);
        }

        private PublishIntent ReadPublishIntent(DbDataReader reader)
        {
            return new PublishIntent
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"]) ?? "",
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? "",
                RegistryId = BlackBoxSqlDialect.ReadString(reader["registry_id"]) ?? "",
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                Package = BlackBoxSqlDialect.ReadString(reader["package"]) ?? "",
                Version = BlackBoxSqlDialect.ReadString(reader["version"]) ?? "",
                ClaimKey = BlackBoxSqlDialect.ReadString(reader["claim_key"]),
                ReleaseId = BlackBoxSqlDialect.ReadString(reader["release_id"]) ?? "",
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], PublishIntentStateEnum.Intent),
                AlreadyPublished = BlackBoxSqlDialect.ReadBool(reader["already_published"], false),
                ExpectedDigest = BlackBoxSqlDialect.ReadString(reader["expected_digest"]),
                RegistryDigest = BlackBoxSqlDialect.ReadString(reader["registry_digest"]),
                PushStartedUtc = _Sql.ReadDate(reader["push_started_utc"]),
                PushedUtc = _Sql.ReadDate(reader["pushed_utc"]),
                ConfirmedUtc = _Sql.ReadDate(reader["confirmed_utc"]),
                Attempts = (int)BlackBoxSqlDialect.ReadLong(reader["attempts"], 0),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }

        private static SqlRow RowOf(PublishIntentPart part)
        {
            return new SqlRow()
                .Value("intent_id", part.IntentId)
                .Value("ordinal", part.Ordinal)
                .Value("name", part.Name)
                .Value("state", part.State.ToString())
                .Value("digest", part.Digest)
                .Date("pushed_utc", part.PushedUtc);
        }

        private PublishIntentPart ReadPublishIntentPart(DbDataReader reader)
        {
            return new PublishIntentPart
            {
                IntentId = BlackBoxSqlDialect.ReadString(reader["intent_id"]) ?? "",
                Ordinal = (int)BlackBoxSqlDialect.ReadLong(reader["ordinal"], 0),
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? "",
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], PublishIntentPartStateEnum.Waiting),
                Digest = BlackBoxSqlDialect.ReadString(reader["digest"]),
                PushedUtc = _Sql.ReadDate(reader["pushed_utc"])
            };
        }
    }
}
