namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Data.Common;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The attribution columns, as SQL for an insert and as parameters. A value comes from the first that has it: the row
    /// itself, its mission, the captain (for the login), and the <see cref="WorkContext"/>. The lookups run inside the
    /// insert, so a row costs no further round trip and records what held at that moment.
    /// </summary>
    internal static class AttributionColumns
    {
        #region Internal-Members

        /// <summary>
        /// Column of the trigger kind on every table but captain_selection_decisions.
        /// </summary>
        internal const string TriggerColumn = "trigger_kind";

        /// <summary>
        /// Column of the trigger kind on captain_selection_decisions, whose trigger_kind already says why the choice was made.
        /// </summary>
        internal const string DecisionTriggerColumn = "work_trigger_kind";

        /// <summary>
        /// Every column, in order.
        /// </summary>
        internal static readonly IReadOnlyList<string> All = new[]
        {
            "employee_id", "revision_id", "executive_id", "lineage_id", "objective_id", "duty", TriggerColumn, "login_id"
        };

        /// <summary>
        /// The columns stage_outcomes did not have before.
        /// </summary>
        internal static readonly IReadOnlyList<string> AddedToStageOutcomes = new[]
        {
            "executive_id", "lineage_id", "objective_id", TriggerColumn, "login_id"
        };

        /// <summary>
        /// The columns a mission holds for the rows written about it.
        /// </summary>
        internal static readonly IReadOnlyList<string> OnMission = new[]
        {
            "employee_id", "revision_id", "duty", "executive_id", "objective_id", "lineage_id"
        };

        /// <summary>
        /// Tenant and user of a record about a mission, as insert values: what the record says, else the mission's. Without them
        /// the people of the tenant would not see it.
        /// </summary>
        internal const string OwnerValues = "COALESCE(@own_tenant, (SELECT tenant_id FROM missions WHERE id = @attr_mission)), COALESCE(@own_user, (SELECT user_id FROM missions WHERE id = @attr_mission))";

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Adds the parameters of <see cref="OwnerValues"/>, beside those of <see cref="Bind"/>.
        /// </summary>
        internal static void BindOwner(DbCommand command, string? tenantId, string? userId)
        {
            AddText(command, "@own_tenant", tenantId);
            AddText(command, "@own_user", userId);
        }

        /// <summary>
        /// The columns as the tail of an insert's column list, with a leading comma.
        /// </summary>
        internal static string Names(IReadOnlyList<string> columns, string triggerColumn = TriggerColumn)
        {
            return String.Concat(columns.Select(c => ", " + (c == TriggerColumn ? triggerColumn : c)));
        }

        /// <summary>
        /// The values as the tail of an insert's value list, with a leading comma.
        /// </summary>
        /// <param name="columns">Columns, as for <see cref="Names"/>.</param>
        /// <param name="lineageFallback">SQL for the lineage when neither the record nor its mission has one, or null.</param>
        internal static string Values(IReadOnlyList<string> columns, string? lineageFallback = null)
        {
            return String.Concat(columns.Select(c => ", COALESCE(@attr_" + c + ", " + Lookup(c) + (c == "lineage_id" && lineageFallback != null ? lineageFallback + ", " : String.Empty) + "@ctx_" + c + ")"));
        }

        /// <summary>
        /// Adds the parameters of <see cref="Values"/>.
        /// </summary>
        internal static void Bind(DbCommand command, IReadOnlyList<string> columns, IAttributedRecord record, string? missionId, string? captainId)
        {
            AddText(command, "@attr_mission", missionId);
            AddText(command, "@attr_captain", captainId);
            WorkAttribution? context = WorkContext.Current;
            foreach (string column in columns)
            {
                AddText(command, "@attr_" + column, ValueOf(record, column));
                string? ambient = context == null ? null : ValueOf(context, column);
                AddText(command, "@ctx_" + column, column == TriggerColumn ? ambient ?? WorkTriggerKindEnum.System.ToString() : ambient);
            }
        }

        /// <summary>
        /// Reads the columns of a row.
        /// </summary>
        internal static void Read(DbDataReader reader, IReadOnlyList<string> columns, IAttributedRecord record, string triggerColumn = TriggerColumn)
        {
            foreach (string column in columns)
            {
                string? text = CaptainTargetColumns.Text(reader, column == TriggerColumn ? triggerColumn : column);
                switch (column)
                {
                    case "employee_id": record.EmployeeId = text; break;
                    case "revision_id": record.RevisionId = text; break;
                    case "executive_id": record.ExecutiveId = text; break;
                    case "lineage_id": record.LineageId = text; break;
                    case "objective_id": record.ObjectiveId = text; break;
                    case "duty": record.Duty = CaptainTargetColumns.ParseEnum<DutyEnum>(text); break;
                    case TriggerColumn: record.TriggerKind = CaptainTargetColumns.ParseEnum<WorkTriggerKindEnum>(text); break;
                    case "login_id": record.LoginId = text; break;
                }
            }
        }

        /// <summary>
        /// Adds to the insert of a mission a statement that writes who started it, when the current flow says so. A mission
        /// without it was started by a person.
        /// </summary>
        internal static void StampMission(DbCommand command)
        {
            WorkAttribution? context = WorkContext.Current;
            if (context == null || (context.ExecutiveId == null && context.ObjectiveId == null && context.TriggerKind == null)) return;
            command.CommandText += " UPDATE missions SET executive_id = @ctx_executive_id, objective_id = @ctx_objective_id, trigger_kind = @ctx_trigger_kind WHERE id = @id;";
            AddText(command, "@ctx_executive_id", context.ExecutiveId);
            AddText(command, "@ctx_objective_id", context.ObjectiveId);
            AddText(command, "@ctx_trigger_kind", context.TriggerKind?.ToString());
        }

        #endregion

        #region Private-Methods

        private static string Lookup(string column)
        {
            if (column == TriggerColumn) return "(SELECT COALESCE(trigger_kind, 'Person') FROM missions WHERE id = @attr_mission), ";
            if (column == "login_id") return "(SELECT login_id FROM captains WHERE id = @attr_captain), ";
            return OnMission.Contains(column) ? "(SELECT " + column + " FROM missions WHERE id = @attr_mission), " : String.Empty;
        }

        private static string? ValueOf(IAttributedRecord record, string column)
        {
            switch (column)
            {
                case "employee_id": return record.EmployeeId;
                case "revision_id": return record.RevisionId;
                case "executive_id": return record.ExecutiveId;
                case "lineage_id": return record.LineageId;
                case "objective_id": return record.ObjectiveId;
                case "duty": return record.Duty?.ToString();
                case TriggerColumn: return record.TriggerKind?.ToString();
                case "login_id": return record.LoginId;
                default: throw new ArgumentOutOfRangeException(nameof(column), column, "Not an attribution column.");
            }
        }

        private static void AddText(DbCommand command, string name, string? value)
        {
            // PostgreSQL cannot infer the type of a null inside COALESCE.
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.DbType = DbType.String;
            parameter.Value = String.IsNullOrEmpty(value) ? DBNull.Value : value;
            command.Parameters.Add(parameter);
        }

        #endregion
    }
}
