namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using static Armada.Core.Database.CaptainSelectionSql;

    /// <summary>Selection decision rows: insert and map.</summary>
    internal static class CaptainSelectionDecisionRows
    {
        internal static async Task InsertCaptainSelectionDecisionAsync(DbConnection connection, DbTransaction transaction, CaptainSelectionDecision row, CancellationToken token)
        {
            using DbCommand command = Command(connection, transaction, "INSERT INTO captain_selection_decisions(id,tenant_id,user_id,created_utc,last_update_utc,active,mission_id,voyage_id,execution_attempt_id,trigger_kind,mode,outcome,selected_captain_id,selected_provider,selected_model,hypothetical_captain_id,hypothetical_outcome,algorithm_version,policy_revision_id,routing_revision,evidence_fingerprint,previous_decision_id,evaluated_utc,next_reconsider_utc,primary_reason_code,override_actor_id,override_reason,candidate_count,target_kind,target_captain_id,target_login_id,target_runtime,target_model,target_strict,target_source,effective_strategy,strategy_source,selected_login_id,selected_band,selected_available_percent,selected_routing_bucket,chooser,fit_result,selected_tier,size_band" + AttributionColumns.Names(AttributionColumns.All, AttributionColumns.DecisionTriggerColumn) + ") VALUES(@id,@tenant_id,@user_id,@created_utc,@last_update_utc,@active,@mission_id,@voyage_id,@execution_attempt_id,@trigger_kind,@mode,@outcome,@selected_captain_id,@selected_provider,@selected_model,@hypothetical_captain_id,@hypothetical_outcome,@algorithm_version,@policy_revision_id,@routing_revision,@evidence_fingerprint,@previous_decision_id,@evaluated_utc,@next_reconsider_utc,@primary_reason_code,@override_actor_id,@override_reason,@candidate_count,@target_kind,@target_captain_id,@target_login_id,@target_runtime,@target_model,@target_strict,@target_source,@effective_strategy,@strategy_source,@selected_login_id,@selected_band,@selected_available_percent,@selected_routing_bucket,@chooser,@fit_result,@selected_tier,@size_band" + AttributionColumns.Values(AttributionColumns.All) + ");");
            AttributionColumns.Bind(command, AttributionColumns.All, row, row.MissionId, row.SelectedCaptainId);
            Add(command, "@id", row.Id);
            Add(command, "@tenant_id", row.TenantId);
            Add(command, "@user_id", row.UserId);
            Add(command, "@created_utc", Utc(row.CreatedUtc));
            Add(command, "@last_update_utc", Utc(row.LastUpdateUtc));
            Add(command, "@active", row.Active ? 1 : 0);
            Add(command, "@mission_id", row.MissionId);
            Add(command, "@voyage_id", row.VoyageId);
            Add(command, "@execution_attempt_id", row.ExecutionAttemptId);
            Add(command, "@trigger_kind", row.Trigger);
            Add(command, "@mode", row.Mode.ToString());
            Add(command, "@outcome", row.Outcome);
            Add(command, "@selected_captain_id", row.SelectedCaptainId);
            Add(command, "@selected_provider", row.SelectedProvider);
            Add(command, "@selected_model", row.SelectedModel);
            Add(command, "@hypothetical_captain_id", row.HypotheticalCaptainId);
            Add(command, "@hypothetical_outcome", row.HypotheticalOutcome);
            Add(command, "@algorithm_version", row.AlgorithmVersion);
            Add(command, "@policy_revision_id", row.PolicyRevisionId);
            Add(command, "@routing_revision", row.RoutingRevision);
            Add(command, "@evidence_fingerprint", row.EvidenceFingerprint);
            Add(command, "@previous_decision_id", row.PreviousDecisionId);
            Add(command, "@evaluated_utc", Utc(row.EvaluatedUtc));
            Add(command, "@next_reconsider_utc", row.NextReconsiderUtc.HasValue ? Utc(row.NextReconsiderUtc.Value) : null);
            Add(command, "@primary_reason_code", row.PrimaryReasonCode);
            Add(command, "@override_actor_id", row.OverrideActorId);
            Add(command, "@override_reason", row.OverrideReason);
            Add(command, "@candidate_count", row.CandidateCount);
            Add(command, "@target_kind", row.Target?.Kind.ToString());
            Add(command, "@target_captain_id", row.Target?.CaptainId);
            Add(command, "@target_login_id", row.Target?.LoginId);
            Add(command, "@target_runtime", row.Target?.Runtime?.ToString());
            Add(command, "@target_model", row.Target?.Model);
            Add(command, "@target_strict", row.Target == null ? null : (object)(row.Target.Strict ? 1 : 0));
            Add(command, "@target_source", row.TargetSource?.ToString());
            Add(command, "@effective_strategy", row.EffectiveStrategy?.ToString());
            Add(command, "@strategy_source", row.StrategySource?.ToString());
            Add(command, "@selected_login_id", row.SelectedLoginId);
            Add(command, "@selected_band", row.SelectedBand?.ToString());
            Add(command, "@selected_available_percent", row.SelectedAvailablePercent);
            Add(command, "@selected_routing_bucket", row.SelectedRoutingBucket);
            Add(command, "@chooser", row.Chooser?.ToString());
            Add(command, "@fit_result", row.FitResult);
            Add(command, "@selected_tier", row.SelectedTier?.ToString());
            Add(command, "@size_band", row.SizeBand?.ToString());
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        internal static CaptainSelectionDecision MapCaptainSelectionDecision(DbDataReader reader)
        {
            CaptainSelectionDecision decision = new CaptainSelectionDecision
            {
                Id = Convert.ToString(reader["id"], System.Globalization.CultureInfo.InvariantCulture)!,
                TenantId = Convert.ToString(reader["tenant_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                UserId = reader["user_id"] == DBNull.Value ? null : Convert.ToString(reader["user_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                CreatedUtc = ParseUtc(reader["created_utc"]),
                LastUpdateUtc = ParseUtc(reader["last_update_utc"]),
                Active = Convert.ToInt32(reader["active"], System.Globalization.CultureInfo.InvariantCulture) != 0,
                MissionId = Convert.ToString(reader["mission_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                VoyageId = reader["voyage_id"] == DBNull.Value ? null : Convert.ToString(reader["voyage_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                ExecutionAttemptId = Convert.ToString(reader["execution_attempt_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                Trigger = Convert.ToString(reader["trigger_kind"], System.Globalization.CultureInfo.InvariantCulture)!,
                Mode = Enum.Parse<UsageSelectionModeEnum>(Convert.ToString(reader["mode"], System.Globalization.CultureInfo.InvariantCulture)!, false),
                Outcome = Convert.ToString(reader["outcome"], System.Globalization.CultureInfo.InvariantCulture)!,
                SelectedCaptainId = reader["selected_captain_id"] == DBNull.Value ? null : Convert.ToString(reader["selected_captain_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                SelectedProvider = reader["selected_provider"] == DBNull.Value ? null : Convert.ToString(reader["selected_provider"], System.Globalization.CultureInfo.InvariantCulture)!,
                SelectedModel = reader["selected_model"] == DBNull.Value ? null : Convert.ToString(reader["selected_model"], System.Globalization.CultureInfo.InvariantCulture)!,
                HypotheticalCaptainId = reader["hypothetical_captain_id"] == DBNull.Value ? null : Convert.ToString(reader["hypothetical_captain_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                HypotheticalOutcome = reader["hypothetical_outcome"] == DBNull.Value ? null : Convert.ToString(reader["hypothetical_outcome"], System.Globalization.CultureInfo.InvariantCulture)!,
                AlgorithmVersion = Convert.ToString(reader["algorithm_version"], System.Globalization.CultureInfo.InvariantCulture)!,
                PolicyRevisionId = Convert.ToString(reader["policy_revision_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                RoutingRevision = reader["routing_revision"] == DBNull.Value ? null : Convert.ToString(reader["routing_revision"], System.Globalization.CultureInfo.InvariantCulture)!,
                EvidenceFingerprint = Convert.ToString(reader["evidence_fingerprint"], System.Globalization.CultureInfo.InvariantCulture)!,
                PreviousDecisionId = reader["previous_decision_id"] == DBNull.Value ? null : Convert.ToString(reader["previous_decision_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                EvaluatedUtc = ParseUtc(reader["evaluated_utc"]),
                NextReconsiderUtc = reader["next_reconsider_utc"] == DBNull.Value ? null : ParseUtc(reader["next_reconsider_utc"]),
                PrimaryReasonCode = Convert.ToString(reader["primary_reason_code"], System.Globalization.CultureInfo.InvariantCulture)!,
                OverrideActorId = reader["override_actor_id"] == DBNull.Value ? null : Convert.ToString(reader["override_actor_id"], System.Globalization.CultureInfo.InvariantCulture)!,
                OverrideReason = reader["override_reason"] == DBNull.Value ? null : Convert.ToString(reader["override_reason"], System.Globalization.CultureInfo.InvariantCulture)!,
                CandidateCount = Convert.ToInt32(reader["candidate_count"], System.Globalization.CultureInfo.InvariantCulture),
            };
            ReadTargetColumns(reader, decision);
            AttributionColumns.Read(reader, AttributionColumns.All, decision, AttributionColumns.DecisionTriggerColumn);
            return decision;
        }

        internal static void ReadTargetColumns(DbDataReader reader, CaptainSelectionDecision decision)
        {
            CaptainTargetKindEnum? kind = CaptainTargetColumns.ParseEnum<CaptainTargetKindEnum>(CaptainTargetColumns.Text(reader, "target_kind"));
            decision.Target = kind == null ? null : CaptainTargetColumns.Target(kind.Value, CaptainTargetColumns.Text(reader, "target_captain_id"),
                CaptainTargetColumns.Text(reader, "target_login_id"), CaptainTargetColumns.Text(reader, "target_runtime"), CaptainTargetColumns.Text(reader, "target_model"),
                null, CaptainTargetColumns.Integer(reader, "target_strict"));
            decision.TargetSource = CaptainTargetColumns.ParseEnum<CaptainTargetSourceEnum>(CaptainTargetColumns.Text(reader, "target_source"));
            decision.EffectiveStrategy = CaptainTargetColumns.ParseEnum<CaptainSelectionStrategyEnum>(CaptainTargetColumns.Text(reader, "effective_strategy"));
            decision.StrategySource = CaptainTargetColumns.ParseEnum<CaptainTargetSourceEnum>(CaptainTargetColumns.Text(reader, "strategy_source"));
            decision.SelectedLoginId = CaptainTargetColumns.Text(reader, "selected_login_id");
            decision.SelectedBand = CaptainTargetColumns.ParseEnum<UsageSelectionBandEnum>(CaptainTargetColumns.Text(reader, "selected_band"));
            decision.SelectedAvailablePercent = CaptainTargetColumns.Number(reader, "selected_available_percent");
            decision.SelectedRoutingBucket = CaptainTargetColumns.Text(reader, "selected_routing_bucket");
            decision.Chooser = CaptainTargetColumns.ParseEnum<RoutingChooserEnum>(CaptainTargetColumns.Text(reader, "chooser"));
            decision.FitResult = CaptainTargetColumns.Text(reader, "fit_result");
            decision.SelectedTier = CaptainTargetColumns.ParseEnum<CaptainTierEnum>(CaptainTargetColumns.Text(reader, "selected_tier"));
            decision.SizeBand = CaptainTargetColumns.ParseEnum<SizeBandEnum>(CaptainTargetColumns.Text(reader, "size_band"));
        }
    }
}
