namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The captain target columns of employee_envelopes and plan_slices: target_kind, target_captain_id, target_login_id,
    /// target_runtime and target_model.
    /// </summary>
    internal static class SliceTargetColumns
    {
        internal const string Names = "target_kind, target_captain_id, target_login_id, target_runtime, target_model";

        internal const string Parameters = "@target_kind, @target_captain_id, @target_login_id, @target_runtime, @target_model";

        internal const string Updates = "target_kind = @target_kind, target_captain_id = @target_captain_id, target_login_id = @target_login_id, "
            + "target_runtime = @target_runtime, target_model = @target_model";

        internal static void Add(BlackBoxSqlDialect sql, DbCommand cmd, CaptainTarget? target)
        {
            sql.Add(cmd, "@target_kind", target?.Kind.ToString());
            sql.Add(cmd, "@target_captain_id", target?.CaptainId);
            sql.Add(cmd, "@target_login_id", target?.LoginId);
            sql.Add(cmd, "@target_runtime", target?.Runtime?.ToString());
            sql.Add(cmd, "@target_model", target?.Model);
        }

        internal static CaptainTarget? Read(DbDataReader reader)
        {
            CaptainTargetKindEnum? kind = BlackBoxSqlDialect.ReadNullableEnum<CaptainTargetKindEnum>(reader["target_kind"]);
            if (!kind.HasValue) return null;
            return new CaptainTarget
            {
                Kind = kind.Value,
                CaptainId = BlackBoxSqlDialect.ReadString(reader["target_captain_id"]),
                LoginId = BlackBoxSqlDialect.ReadString(reader["target_login_id"]),
                Runtime = BlackBoxSqlDialect.ReadNullableEnum<AgentRuntimeEnum>(reader["target_runtime"]),
                Model = BlackBoxSqlDialect.ReadString(reader["target_model"])
            };
        }
    }
}
