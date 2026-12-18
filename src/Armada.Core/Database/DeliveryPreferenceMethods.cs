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
    /// Delivery preferences and quiet hours, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class DeliveryPreferenceMethods : IDeliveryPreferenceMethods
    {
        private const string _Table = DeliveryPreferencesSchema.PreferencesTable;
        private const string _Quiet = DeliveryPreferencesSchema.QuietHoursTable;
        private readonly BlackBoxSqlDialect _Sql;

        internal DeliveryPreferenceMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<DeliveryPreferences> ReadAsync(string userId, CancellationToken token = default)
        {
            DeliveryPreferences result = new DeliveryPreferences { UserId = userId ?? String.Empty };
            if (String.IsNullOrEmpty(userId)) return result;
            List<string[]> rows = await _Sql.QueryAsync("SELECT subject_kind, subject, mode FROM " + _Table + " WHERE user_id = @user ORDER BY subject_kind, subject;", cmd => _Sql.Add(cmd, "@user", userId),
                reader => new[] { BlackBoxSqlDialect.ReadString(reader["subject_kind"]) ?? "", BlackBoxSqlDialect.ReadString(reader["subject"]) ?? "", BlackBoxSqlDialect.ReadString(reader["mode"]) ?? "" }, token).ConfigureAwait(false);
            foreach (string[] row in rows)
            {
                if (!Enum.TryParse(row[2], out DeliveryModeEnum mode)) continue;
                if (row[0] == nameof(DeliveryPreferenceSubjectEnum.Tier) && Enum.TryParse(row[1], out InboxTierEnum tier))
                    result.Tiers.Add(new DeliveryTierPreference { Tier = tier, Mode = mode });
                else if (row[0] == nameof(DeliveryPreferenceSubjectEnum.Kind))
                    result.Kinds.Add(new DeliveryKindPreference { Kind = row[1], Mode = mode });
            }

            result.QuietHours = (await _Sql.QueryAsync("SELECT time_zone, start_minute, end_minute, first_tier_breaks FROM " + _Quiet + " WHERE user_id = @user;", cmd => _Sql.Add(cmd, "@user", userId), reader => new QuietHours
            {
                TimeZone = BlackBoxSqlDialect.ReadString(reader["time_zone"]) ?? "UTC",
                Start = Clock(BlackBoxSqlDialect.ReadNullableInt(reader["start_minute"]) ?? 0),
                End = Clock(BlackBoxSqlDialect.ReadNullableInt(reader["end_minute"]) ?? 0),
                FirstTierBreaks = BlackBoxSqlDialect.ReadBool(reader["first_tier_breaks"], false)
            }, token).ConfigureAwait(false)).FirstOrDefault();
            return result;
        }

        /// <inheritdoc />
        public async Task ReplaceAsync(string tenantId, DeliveryPreferences preferences, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            ArgumentNullException.ThrowIfNull(preferences);
            DateTime now = DateTime.UtcNow;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE user_id = @user;", cmd => _Sql.Add(cmd, "@user", preferences.UserId), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Quiet + " WHERE user_id = @user;", cmd => _Sql.Add(cmd, "@user", preferences.UserId), token).ConfigureAwait(false);
                foreach (DeliveryTierPreference tier in preferences.Tiers.Where(t => !t.IsDefault))
                    await InsertAsync(conn, tx, tenantId, preferences.UserId, DeliveryPreferenceSubjectEnum.Tier, tier.Tier.ToString(), tier.Mode, now, token).ConfigureAwait(false);
                foreach (DeliveryKindPreference kind in preferences.Kinds)
                    await InsertAsync(conn, tx, tenantId, preferences.UserId, DeliveryPreferenceSubjectEnum.Kind, kind.Kind, kind.Mode, now, token).ConfigureAwait(false);
                QuietHours? quiet = preferences.QuietHours;
                if (quiet != null)
                {
                    await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Quiet + " (user_id, tenant_id, time_zone, start_minute, end_minute, first_tier_breaks, last_update_utc) VALUES (@user, @tenant, @zone, @start, @end, @breaks, @now);", cmd =>
                    {
                        _Sql.Add(cmd, "@user", preferences.UserId);
                        _Sql.Add(cmd, "@tenant", tenantId);
                        _Sql.Add(cmd, "@zone", quiet.TimeZone);
                        _Sql.Add(cmd, "@start", Minutes(quiet.Start));
                        _Sql.Add(cmd, "@end", Minutes(quiet.End));
                        _Sql.Add(cmd, "@breaks", quiet.FirstTierBreaks ? 1 : 0);
                        _Sql.AddDate(cmd, "@now", now);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
        }

        private Task<int> InsertAsync(DbConnection conn, DbTransaction tx, string tenantId, string userId, DeliveryPreferenceSubjectEnum kind, string subject, DeliveryModeEnum mode, DateTime now, CancellationToken token)
        {
            return _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (user_id, subject_kind, subject, tenant_id, mode, last_update_utc) VALUES (@user, @kind, @subject, @tenant, @mode, @now);", cmd =>
            {
                _Sql.Add(cmd, "@user", userId);
                _Sql.Add(cmd, "@kind", kind.ToString());
                _Sql.Add(cmd, "@subject", subject);
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@mode", mode.ToString());
                _Sql.AddDate(cmd, "@now", now);
            }, token);
        }

        private static int Minutes(string clock)
        {
            string[] parts = (clock ?? "0:0").Split(':');
            return Int32.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture) * 60 + Int32.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string Clock(int minutes)
        {
            return (minutes / 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ":" + (minutes % 60).ToString("00", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
