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
    /// The attention ledger on either provider.
    /// </summary>
    internal sealed class AttentionEventMethods : IAttentionEventMethods
    {
        #region Private-Members

        private static readonly string[] _Columns = new[]
        {
            "id", "tenant_id", "user_id", "act_class", "act", "item_kind", "item_id", "mission_id", "employee_id", "executive_id", "lineage_id", "objective_id",
            "waited_ms", "open_ms", "followed_link", "client", "credential_kind", "credential_id", "counts_as_attention", "created_utc"
        };

        private static readonly string _Insert = "INSERT INTO " + AttentionEventsSchema.Table + " (" + String.Join(", ", _Columns) + ") VALUES (" + String.Join(", ", _Columns.Select(ValueOf)) + ");";

        private readonly BlackBoxSqlDialect _Sql;

        #endregion

        #region Constructors-and-Factories

        internal AttentionEventMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<AttentionEvent> CreateAsync(AttentionEvent attention, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(attention);
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, _Insert, cmd => Bind(cmd, attention), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return attention;
        }

        /// <inheritdoc />
        public async Task<List<AttentionEvent>> EnumerateAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return await _Sql.QueryAsync("SELECT * FROM " + AttentionEventsSchema.Table + " WHERE tenant_id = @tenant_id AND created_utc >= @from_utc AND created_utc < @to_utc ORDER BY created_utc, id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.AddDate(cmd, "@from_utc", fromUtc);
                _Sql.AddDate(cmd, "@to_utc", toUtc);
            }, FromReader, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        // What the act does not know about its work is taken from the mission, at this moment.
        private static string ValueOf(string column)
        {
            bool onMission = column == "employee_id" || column == "executive_id" || column == "objective_id" || column == "lineage_id";
            return onMission ? "COALESCE(CAST(@" + column + " AS TEXT), (SELECT " + column + " FROM missions WHERE id = @mission_id))" : "@" + column;
        }

        private void Bind(DbCommand cmd, AttentionEvent attention)
        {
            _Sql.Add(cmd, "@id", attention.Id);
            _Sql.Add(cmd, "@tenant_id", attention.TenantId);
            _Sql.Add(cmd, "@user_id", attention.UserId);
            _Sql.Add(cmd, "@act_class", attention.Class.ToString());
            _Sql.Add(cmd, "@act", attention.Act.ToString());
            _Sql.Add(cmd, "@item_kind", attention.ItemKind.ToString());
            _Sql.Add(cmd, "@item_id", attention.ItemId);
            _Sql.Add(cmd, "@mission_id", attention.MissionId);
            _Sql.Add(cmd, "@employee_id", attention.EmployeeId);
            _Sql.Add(cmd, "@executive_id", attention.ExecutiveId);
            _Sql.Add(cmd, "@lineage_id", attention.LineageId);
            _Sql.Add(cmd, "@objective_id", attention.ObjectiveId);
            _Sql.Add(cmd, "@waited_ms", attention.WaitedMs);
            _Sql.Add(cmd, "@open_ms", attention.OpenMs);
            _Sql.Add(cmd, "@followed_link", attention.FollowedLink.HasValue ? (attention.FollowedLink.Value ? 1 : 0) : null);
            _Sql.Add(cmd, "@client", attention.Client.ToString());
            _Sql.Add(cmd, "@credential_kind", attention.CredentialKind?.ToString());
            _Sql.Add(cmd, "@credential_id", attention.CredentialId);
            _Sql.Add(cmd, "@counts_as_attention", attention.CountsAsAttention ? 1 : 0);
            _Sql.AddDate(cmd, "@created_utc", attention.CreatedUtc);
        }

        private AttentionEvent FromReader(DbDataReader reader)
        {
            return new AttentionEvent
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                Class = BlackBoxSqlDialect.ReadEnum(reader["act_class"], AttentionClassEnum.Intervention),
                Act = BlackBoxSqlDialect.ReadEnum(reader["act"], AttentionActEnum.Edited),
                ItemKind = BlackBoxSqlDialect.ReadEnum(reader["item_kind"], AttentionItemKindEnum.Mission),
                ItemId = BlackBoxSqlDialect.ReadString(reader["item_id"]) ?? String.Empty,
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                ObjectiveId = BlackBoxSqlDialect.ReadString(reader["objective_id"]),
                WaitedMs = ReadLong(reader["waited_ms"]),
                OpenMs = ReadLong(reader["open_ms"]),
                FollowedLink = reader["followed_link"] == DBNull.Value ? null : BlackBoxSqlDialect.ReadBool(reader["followed_link"], false),
                Client = BlackBoxSqlDialect.ReadEnum(reader["client"], AttentionClientEnum.Unknown),
                CredentialKind = BlackBoxSqlDialect.ReadNullableEnum<CredentialKindEnum>(reader["credential_kind"]),
                CredentialId = BlackBoxSqlDialect.ReadString(reader["credential_id"]),
                CountsAsAttention = BlackBoxSqlDialect.ReadBool(reader["counts_as_attention"], true),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UnixEpoch
            };
        }

        private static long? ReadLong(object value)
        {
            return value == DBNull.Value ? null : BlackBoxSqlDialect.ReadLong(value, 0);
        }

        #endregion
    }
}
