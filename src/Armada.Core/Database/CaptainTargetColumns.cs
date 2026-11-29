namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Typed captain target columns shared by every provider (migrations 146, 148, 149): the mission columns
    /// (captain_target_* and escalated_from_login_id) and the parsing of target, strategy and enum columns read from
    /// pipeline stage and voyage assignment child rows. Values are stored as enum names; an unknown or missing value
    /// reads as no target. Stateless and thread safe.
    /// </summary>
    internal static class CaptainTargetColumns
    {
        internal static void AddMissionParameters(DbCommand command, Mission mission)
        {
            CaptainTarget? target = mission.CaptainTarget;
            Add(command, "@captain_target_kind", target?.Kind.ToString());
            Add(command, "@captain_target_captain_id", target?.CaptainId);
            Add(command, "@captain_target_login_id", target?.LoginId);
            Add(command, "@captain_target_runtime", target?.Runtime?.ToString());
            Add(command, "@captain_target_model", target?.Model);
            Add(command, "@captain_target_strategy", target?.Strategy?.ToString());
            Add(command, "@captain_target_strict", target == null ? null : (object)(target.Strict ? 1 : 0));
            Add(command, "@captain_target_source", target == null ? null : (mission.CaptainTargetSource ?? CaptainTargetSourceEnum.Mission).ToString());
            Add(command, "@escalated_from_login_id", mission.EscalatedFromLoginId);
        }

        internal static void ReadMission(DbDataReader reader, Mission mission)
        {
            mission.EscalatedFromLoginId = Text(reader, "escalated_from_login_id");
            CaptainTargetKindEnum? kind = ParseEnum<CaptainTargetKindEnum>(Text(reader, "captain_target_kind"));
            if (kind == null)
            {
                mission.CaptainTarget = null;
                mission.CaptainTargetSource = null;
                return;
            }
            mission.CaptainTarget = Target(kind.Value, Text(reader, "captain_target_captain_id"), Text(reader, "captain_target_login_id"),
                Text(reader, "captain_target_runtime"), Text(reader, "captain_target_model"), Text(reader, "captain_target_strategy"), Integer(reader, "captain_target_strict"));
            mission.CaptainTargetSource = ParseEnum<CaptainTargetSourceEnum>(Text(reader, "captain_target_source")) ?? CaptainTargetSourceEnum.Mission;
        }

        internal const string StageSelectSql = "SELECT s.*, t.kind AS target_kind, t.captain_id AS target_captain_id, t.login_id AS target_login_id, "
            + "t.runtime AS target_runtime, t.model AS target_model, t.strategy AS target_strategy, t.strict_match AS target_strict "
            + "FROM pipeline_stages s LEFT JOIN pipeline_stage_captain_targets t ON t.stage_id = s.id "
            + "WHERE s.pipeline_id = @pipeline_id ORDER BY s.stage_order;";

        internal static async Task InsertStageTargetAsync(DbConnection connection, DbTransaction transaction, PipelineStage stage, CancellationToken token)
        {
            if (stage.CaptainTarget == null) return;
            CaptainTarget target = stage.CaptainTarget;
            using DbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "INSERT INTO pipeline_stage_captain_targets (stage_id, pipeline_id, kind, captain_id, login_id, runtime, model, strategy, strict_match) "
                + "VALUES (@stage_id, @pipeline_id, @kind, @captain_id, @login_id, @runtime, @model, @strategy, @strict_match);";
            Add(command, "@stage_id", stage.Id);
            Add(command, "@pipeline_id", stage.PipelineId);
            Add(command, "@kind", target.Kind.ToString());
            Add(command, "@captain_id", target.CaptainId);
            Add(command, "@login_id", target.LoginId);
            Add(command, "@runtime", target.Runtime?.ToString());
            Add(command, "@model", target.Model);
            Add(command, "@strategy", target.Strategy?.ToString());
            Add(command, "@strict_match", target.Strict ? 1 : 0);
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        internal static CaptainTarget? ReadStageTarget(DbDataReader reader)
        {
            CaptainTargetKindEnum? kind = ParseEnum<CaptainTargetKindEnum>(Text(reader, "target_kind"));
            if (kind == null) return null;
            return Target(kind.Value, Text(reader, "target_captain_id"), Text(reader, "target_login_id"), Text(reader, "target_runtime"),
                Text(reader, "target_model"), Text(reader, "target_strategy"), Integer(reader, "target_strict"));
        }

        internal static async Task SaveVoyageAssignmentsAsync(DbConnection connection, DbTransaction? transaction, Voyage voyage, CancellationToken token)
        {
            using (DbCommand delete = connection.CreateCommand())
            {
                delete.Transaction = transaction;
                delete.CommandText = "DELETE FROM voyage_captain_assignments WHERE voyage_id = @voyage_id;";
                Add(delete, "@voyage_id", voyage.Id);
                await delete.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
            for (int index = 0; index < voyage.CaptainAssignments.Count; index++)
            {
                CaptainAssignmentOverride assignment = voyage.CaptainAssignments[index];
                if (assignment == null) continue;
                using DbCommand command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "INSERT INTO voyage_captain_assignments (voyage_id, assignment_order, persona, captain_id, login_id, runtime, model, strategy, fallback_tier, strict_captain, prompt_variant) "
                    + "VALUES (@voyage_id, @assignment_order, @persona, @captain_id, @login_id, @runtime, @model, @strategy, @fallback_tier, @strict_captain, @prompt_variant);";
                Add(command, "@voyage_id", voyage.Id);
                Add(command, "@assignment_order", index);
                Add(command, "@persona", assignment.Persona);
                Add(command, "@captain_id", String.IsNullOrEmpty(assignment.CaptainId) ? null : assignment.CaptainId);
                Add(command, "@login_id", assignment.LoginId);
                Add(command, "@runtime", assignment.Runtime?.ToString());
                Add(command, "@model", assignment.Model);
                Add(command, "@strategy", assignment.Strategy?.ToString());
                Add(command, "@fallback_tier", assignment.FallbackTier?.ToString());
                Add(command, "@strict_captain", assignment.StrictCaptain ? 1 : 0);
                Add(command, "@prompt_variant", assignment.PromptVariant?.ToString());
                await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        internal static async Task<List<CaptainAssignmentOverride>> ReadVoyageAssignmentsAsync(DbConnection connection, string voyageId, CancellationToken token)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT * FROM voyage_captain_assignments WHERE voyage_id = @voyage_id ORDER BY assignment_order;";
            Add(command, "@voyage_id", voyageId);
            List<CaptainAssignmentOverride> assignments = new List<CaptainAssignmentOverride>();
            using (DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(token).ConfigureAwait(false))
                {
                    string? persona = Text(reader, "persona");
                    CaptainAssignmentOverride assignment = new CaptainAssignmentOverride
                    {
                        Persona = String.IsNullOrEmpty(persona) ? "*" : persona,
                        CaptainId = Text(reader, "captain_id"),
                        LoginId = Text(reader, "login_id"),
                        Runtime = ParseEnum<AgentRuntimeEnum>(Text(reader, "runtime")),
                        Model = Text(reader, "model"),
                        Strategy = ParseEnum<CaptainSelectionStrategyEnum>(Text(reader, "strategy")),
                        FallbackTier = ParseEnum<CaptainTierEnum>(Text(reader, "fallback_tier")),
                        StrictCaptain = Integer(reader, "strict_captain").GetValueOrDefault() != 0,
                        PromptVariant = ParseEnum<PromptVariantEnum>(Text(reader, "prompt_variant"))
                    };
                    assignments.Add(assignment);
                }
            }
            return assignments;
        }

        // The relational rows, else the legacy captain_overrides_json column of a voyage written before 1.6.0, on one
        // connection: admission reads this several times per attempt, and a second connection per read doubled its cost.
        internal static async Task<List<CaptainAssignmentOverride>> ReadEffectiveVoyageAssignmentsAsync(DbConnection connection, string voyageId, CancellationToken token)
        {
            List<CaptainAssignmentOverride> rows = await ReadVoyageAssignmentsAsync(connection, voyageId, token).ConfigureAwait(false);
            if (rows.Count > 0) return rows;
            using DbCommand command = connection.CreateCommand();
            command.CommandText = "SELECT captain_overrides_json FROM voyages WHERE id = @id;";
            Add(command, "@id", voyageId);
            object? value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
            string? json = value == null || value == DBNull.Value ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
            return Armada.Core.Services.MissionCaptainRouter.DeserializeCaptainOverrides(json);
        }

        internal static CaptainTarget Target(CaptainTargetKindEnum kind, string? captainId, string? loginId, string? runtime, string? model, string? strategy, int? strict)
        {
            return new CaptainTarget
            {
                Kind = kind,
                CaptainId = captainId,
                LoginId = loginId,
                Runtime = ParseEnum<AgentRuntimeEnum>(runtime),
                Model = model,
                Strategy = ParseEnum<CaptainSelectionStrategyEnum>(strategy),
                Strict = strict.GetValueOrDefault() != 0
            };
        }

        internal static TEnum? ParseEnum<TEnum>(string? value) where TEnum : struct, Enum
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            if (Enum.TryParse<TEnum>(value.Trim(), true, out TEnum parsed) && Enum.IsDefined(parsed)) return parsed;
            return null;
        }

        internal static string? Text(DbDataReader reader, string column)
        {
            int ordinal = Ordinal(reader, column);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return null;
            return Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        internal static int? Integer(DbDataReader reader, string column)
        {
            int ordinal = Ordinal(reader, column);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return null;
            object value = reader.GetValue(ordinal);
            if (value is bool flag) return flag ? 1 : 0;
            return Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        internal static double? Number(DbDataReader reader, string column)
        {
            int ordinal = Ordinal(reader, column);
            if (ordinal < 0 || reader.IsDBNull(ordinal)) return null;
            return Convert.ToDouble(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        internal static void Add(DbCommand command, string name, object? value)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        // A projection that does not select a column (or a database not yet migrated) reads as null.
        private static int Ordinal(DbDataReader reader, string column)
        {
            for (int index = 0; index < reader.FieldCount; index++)
                if (String.Equals(reader.GetName(index), column, StringComparison.OrdinalIgnoreCase)) return index;
            return -1;
        }
    }
}
