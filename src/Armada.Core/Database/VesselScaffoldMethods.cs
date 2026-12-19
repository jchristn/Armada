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
    /// Vessel scaffolds on either provider, the same SQL for both. Thread safe.
    /// </summary>
    internal sealed class VesselScaffoldMethods : IVesselScaffoldMethods
    {
        private const string _Columns = "id, tenant_id, user_id, employee_id, lineage_id, name, account, visibility, fleet_id, template, description, instructions, default_branch, state, directory, mission_id, remote_url, web_url, vessel_id, authority_item_id, error_text, created_utc, last_update_utc, completed_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal VesselScaffoldMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<VesselScaffold> CreateAsync(VesselScaffold scaffold, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(scaffold);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "INSERT INTO vessel_scaffolds (" + _Columns + ") VALUES (@id, @tenant, @user, @employee, @lineage, @name, @account, @visibility, @fleet, @template, @description, @instructions, @branch, @state, @directory, @mission, @remote, @web, @vessel, @item, @error, @created, @updated, @completed);", cmd =>
                {
                    _Sql.Add(cmd, "@id", scaffold.Id);
                    _Sql.Add(cmd, "@tenant", scaffold.TenantId);
                    _Sql.Add(cmd, "@user", scaffold.UserId);
                    _Sql.Add(cmd, "@employee", scaffold.EmployeeId);
                    _Sql.Add(cmd, "@lineage", scaffold.LineageId);
                    _Sql.Add(cmd, "@name", scaffold.Name);
                    _Sql.Add(cmd, "@account", scaffold.Account);
                    _Sql.Add(cmd, "@visibility", scaffold.Visibility.ToString());
                    _Sql.Add(cmd, "@fleet", scaffold.FleetId);
                    _Sql.Add(cmd, "@template", scaffold.Template);
                    _Sql.Add(cmd, "@description", scaffold.Description);
                    _Sql.Add(cmd, "@instructions", scaffold.Instructions);
                    _Sql.Add(cmd, "@branch", scaffold.DefaultBranch);
                    BindChanges(cmd, scaffold);
                    _Sql.AddDate(cmd, "@created", scaffold.CreatedUtc);
                }, token), token).ConfigureAwait(false);
            return scaffold;
        }

        /// <inheritdoc />
        public async Task<VesselScaffold?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM vessel_scaffolds WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<VesselScaffold?> ReadByMissionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM vessel_scaffolds WHERE mission_id = @mission ORDER BY created_utc, id " + _Sql.Page(0, 1) + ";", cmd => _Sql.Add(cmd, "@mission", missionId), Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<List<string>> EnumerateWaitingMissionsAsync(DateTime beforeUtc, int limit, CancellationToken token = default)
        {
            return await _Sql.QueryAsync("SELECT mission_id FROM vessel_scaffolds WHERE state = @state AND mission_id IS NOT NULL AND last_update_utc < @before ORDER BY created_utc, id " + _Sql.Page(0, Math.Max(1, limit)) + ";",
                cmd =>
                {
                    _Sql.Add(cmd, "@state", VesselScaffoldStateEnum.Scaffolding.ToString());
                    _Sql.AddDate(cmd, "@before", beforeUtc);
                }, reader => BlackBoxSqlDialect.ReadString(reader["mission_id"])!, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task UpdateAsync(VesselScaffold scaffold, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(scaffold);
            scaffold.LastUpdateUtc = DateTime.UtcNow;
            if ((scaffold.State == VesselScaffoldStateEnum.Registered || scaffold.State == VesselScaffoldStateEnum.Failed) && scaffold.CompletedUtc == null) scaffold.CompletedUtc = scaffold.LastUpdateUtc;
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx,
                "UPDATE vessel_scaffolds SET state = @state, directory = @directory, mission_id = @mission, remote_url = @remote, web_url = @web, vessel_id = @vessel, authority_item_id = @item, error_text = @error, last_update_utc = @updated, completed_utc = @completed WHERE id = @id;", cmd =>
                {
                    _Sql.Add(cmd, "@id", scaffold.Id);
                    BindChanges(cmd, scaffold);
                }, token), token);
        }

        /// <inheritdoc />
        public async Task<bool> TryStartPublishingAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE vessel_scaffolds SET state = @publishing, last_update_utc = @now WHERE id = @id AND state = @scaffolding;", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@publishing", VesselScaffoldStateEnum.Publishing.ToString());
                    _Sql.Add(cmd, "@scaffolding", VesselScaffoldStateEnum.Scaffolding.ToString());
                    _Sql.AddDate(cmd, "@now", DateTime.UtcNow);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed == 1;
        }

        private void BindChanges(DbCommand cmd, VesselScaffold scaffold)
        {
            _Sql.Add(cmd, "@state", scaffold.State.ToString());
            _Sql.Add(cmd, "@directory", scaffold.Directory);
            _Sql.Add(cmd, "@mission", scaffold.MissionId);
            _Sql.Add(cmd, "@remote", scaffold.RemoteUrl);
            _Sql.Add(cmd, "@web", scaffold.WebUrl);
            _Sql.Add(cmd, "@vessel", scaffold.VesselId);
            _Sql.Add(cmd, "@item", scaffold.AuthorityItemId);
            _Sql.Add(cmd, "@error", scaffold.ErrorText);
            _Sql.AddDate(cmd, "@updated", scaffold.LastUpdateUtc);
            _Sql.AddDate(cmd, "@completed", scaffold.CompletedUtc);
        }

        private VesselScaffold Map(DbDataReader reader)
        {
            return new VesselScaffold
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                UserId = BlackBoxSqlDialect.ReadString(reader["user_id"]),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                Name = BlackBoxSqlDialect.ReadString(reader["name"]) ?? String.Empty,
                Account = BlackBoxSqlDialect.ReadString(reader["account"]) ?? String.Empty,
                Visibility = BlackBoxSqlDialect.ReadEnum(reader["visibility"], RepositoryVisibilityEnum.Private),
                FleetId = BlackBoxSqlDialect.ReadString(reader["fleet_id"]) ?? String.Empty,
                Template = BlackBoxSqlDialect.ReadString(reader["template"]),
                Description = BlackBoxSqlDialect.ReadString(reader["description"]),
                Instructions = BlackBoxSqlDialect.ReadString(reader["instructions"]),
                DefaultBranch = BlackBoxSqlDialect.ReadString(reader["default_branch"]) ?? "main",
                State = BlackBoxSqlDialect.ReadEnum(reader["state"], VesselScaffoldStateEnum.Failed),
                Directory = BlackBoxSqlDialect.ReadString(reader["directory"]),
                MissionId = BlackBoxSqlDialect.ReadString(reader["mission_id"]),
                RemoteUrl = BlackBoxSqlDialect.ReadString(reader["remote_url"]),
                WebUrl = BlackBoxSqlDialect.ReadString(reader["web_url"]),
                VesselId = BlackBoxSqlDialect.ReadString(reader["vessel_id"]),
                AuthorityItemId = BlackBoxSqlDialect.ReadString(reader["authority_item_id"]),
                ErrorText = BlackBoxSqlDialect.ReadString(reader["error_text"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.MinValue,
                CompletedUtc = _Sql.ReadDate(reader["completed_utc"])
            };
        }
    }
}
