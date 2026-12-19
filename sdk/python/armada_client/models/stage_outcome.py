from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.captain_tier_enum import CaptainTierEnum
from ..models.contract_repair_kind_enum import ContractRepairKindEnum
from ..models.duty_enum import DutyEnum
from ..models.failure_cause_enum import FailureCauseEnum
from ..models.failure_cause_source_enum import FailureCauseSourceEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.runtime_failure_kind_enum import RuntimeFailureKindEnum
from ..models.size_band_enum import SizeBandEnum
from ..models.stage_check_reason_enum import StageCheckReasonEnum
from ..models.stage_check_status_enum import StageCheckStatusEnum
from ..models.stage_disposition_enum import StageDispositionEnum
from ..models.work_trigger_kind_enum import WorkTriggerKindEnum
from ..models.workspace_kind_enum import WorkspaceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="StageOutcome")

_WIRE_NAMES = camel_names(
    "Id",
    "MissionId",
    "Attempt",
    "ReworkRound",
    "Disposition",
    "SuspectedCause",
    "CauseSource",
    "IsEvaluation",
    "WorkspaceKind",
    "EndedUtc",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "VoyageId",
    "VesselId",
    "CaptainId",
    "CaptainName",
    "EmployeeName",
    "Runtime",
    "Model",
    "ModelProvider",
    "ModelEndpointId",
    "HarborId",
    "ContextTokens",
    "Temperature",
    "TopP",
    "ToolsEnabled",
    "McpToolsEnabled",
    "ReasoningEffort",
    "RuntimeVersion",
    "ModelDigest",
    "PromptVersion",
    "ArmadaVersion",
    "ExitCode",
    "RuntimeFailureKind",
    "StageCheckStatus",
    "StageCheckReason",
    "FailureKind",
    "FailureReason",
    "JudgeVerdict",
    "ReviewedMissionId",
    "NextCaptainId",
    "CommitHash",
    "FinishedByOutcomeId",
    "FinishedByCaptainId",
    "PriorWorkKept",
    "ContractRepairKind",
    "CauseRuleId",
    "CauseNote",
    "ClassifiedByUserId",
    "ClassifiedUtc",
    "StartedUtc",
    "DurationMs",
    "FirstResponseMs",
    "CaptainTier",
    "SizeBand",
    "EmployeeId",
    "RevisionId",
    "ExecutiveId",
    "LineageId",
    "ObjectiveId",
    "Duty",
    "TriggerKind",
    "LoginId",
)


@_attrs_define
class StageOutcome:
    """
    Attributes:
        id (str):
        mission_id (str):
        attempt (int):
        rework_round (int):
        disposition (StageDispositionEnum):
        suspected_cause (FailureCauseEnum):
        cause_source (FailureCauseSourceEnum):
        is_evaluation (bool):
        workspace_kind (WorkspaceKindEnum):
        ended_utc (datetime.datetime):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        employee_name (None | str | Unset):
        runtime (AgentRuntimeEnum | None | Unset):
        model (None | str | Unset):
        model_provider (None | str | Unset):
        model_endpoint_id (None | str | Unset):
        harbor_id (None | str | Unset):
        context_tokens (int | None | Unset):
        temperature (float | None | Unset):
        top_p (float | None | Unset):
        tools_enabled (bool | None | Unset):
        mcp_tools_enabled (bool | None | Unset):
        reasoning_effort (None | str | Unset):
        runtime_version (None | str | Unset):
        model_digest (None | str | Unset):
        prompt_version (None | str | Unset):
        armada_version (None | str | Unset):
        exit_code (int | None | Unset):
        runtime_failure_kind (None | RuntimeFailureKindEnum | Unset):
        stage_check_status (None | StageCheckStatusEnum | Unset):
        stage_check_reason (None | StageCheckReasonEnum | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        failure_reason (None | str | Unset):
        judge_verdict (None | str | Unset):
        reviewed_mission_id (None | str | Unset):
        next_captain_id (None | str | Unset):
        commit_hash (None | str | Unset):
        finished_by_outcome_id (None | str | Unset):
        finished_by_captain_id (None | str | Unset):
        prior_work_kept (bool | None | Unset):
        contract_repair_kind (ContractRepairKindEnum | None | Unset):
        cause_rule_id (None | str | Unset):
        cause_note (None | str | Unset):
        classified_by_user_id (None | str | Unset):
        classified_utc (datetime.datetime | None | Unset):
        started_utc (datetime.datetime | None | Unset):
        duration_ms (int | None | Unset):
        first_response_ms (int | None | Unset):
        captain_tier (CaptainTierEnum | None | Unset):
        size_band (None | SizeBandEnum | Unset):
        employee_id (None | str | Unset):
        revision_id (None | str | Unset):
        executive_id (None | str | Unset):
        lineage_id (None | str | Unset):
        objective_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        trigger_kind (None | Unset | WorkTriggerKindEnum):
        login_id (None | str | Unset):
    """

    id: str
    mission_id: str
    attempt: int
    rework_round: int
    disposition: StageDispositionEnum
    suspected_cause: FailureCauseEnum
    cause_source: FailureCauseSourceEnum
    is_evaluation: bool
    workspace_kind: WorkspaceKindEnum
    ended_utc: datetime.datetime
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    runtime: AgentRuntimeEnum | None | Unset = UNSET
    model: None | str | Unset = UNSET
    model_provider: None | str | Unset = UNSET
    model_endpoint_id: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    context_tokens: int | None | Unset = UNSET
    temperature: float | None | Unset = UNSET
    top_p: float | None | Unset = UNSET
    tools_enabled: bool | None | Unset = UNSET
    mcp_tools_enabled: bool | None | Unset = UNSET
    reasoning_effort: None | str | Unset = UNSET
    runtime_version: None | str | Unset = UNSET
    model_digest: None | str | Unset = UNSET
    prompt_version: None | str | Unset = UNSET
    armada_version: None | str | Unset = UNSET
    exit_code: int | None | Unset = UNSET
    runtime_failure_kind: None | RuntimeFailureKindEnum | Unset = UNSET
    stage_check_status: None | StageCheckStatusEnum | Unset = UNSET
    stage_check_reason: None | StageCheckReasonEnum | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    judge_verdict: None | str | Unset = UNSET
    reviewed_mission_id: None | str | Unset = UNSET
    next_captain_id: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    finished_by_outcome_id: None | str | Unset = UNSET
    finished_by_captain_id: None | str | Unset = UNSET
    prior_work_kept: bool | None | Unset = UNSET
    contract_repair_kind: ContractRepairKindEnum | None | Unset = UNSET
    cause_rule_id: None | str | Unset = UNSET
    cause_note: None | str | Unset = UNSET
    classified_by_user_id: None | str | Unset = UNSET
    classified_utc: datetime.datetime | None | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    duration_ms: int | None | Unset = UNSET
    first_response_ms: int | None | Unset = UNSET
    captain_tier: CaptainTierEnum | None | Unset = UNSET
    size_band: None | SizeBandEnum | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    executive_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    objective_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    trigger_kind: None | Unset | WorkTriggerKindEnum = UNSET
    login_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        mission_id = self.mission_id

        attempt = self.attempt

        rework_round = self.rework_round

        disposition = self.disposition.value

        suspected_cause = self.suspected_cause.value

        cause_source = self.cause_source.value

        is_evaluation = self.is_evaluation

        workspace_kind = self.workspace_kind.value

        ended_utc = utc_text(self.ended_utc)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        voyage_id: None | str | Unset
        if isinstance(self.voyage_id, Unset):
            voyage_id = UNSET
        else:
            voyage_id = self.voyage_id

        vessel_id: None | str | Unset
        if isinstance(self.vessel_id, Unset):
            vessel_id = UNSET
        else:
            vessel_id = self.vessel_id

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        runtime: None | str | Unset
        if isinstance(self.runtime, Unset):
            runtime = UNSET
        elif isinstance(self.runtime, AgentRuntimeEnum):
            runtime = self.runtime.value
        else:
            runtime = self.runtime

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        model_provider: None | str | Unset
        if isinstance(self.model_provider, Unset):
            model_provider = UNSET
        else:
            model_provider = self.model_provider

        model_endpoint_id: None | str | Unset
        if isinstance(self.model_endpoint_id, Unset):
            model_endpoint_id = UNSET
        else:
            model_endpoint_id = self.model_endpoint_id

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        context_tokens: int | None | Unset
        if isinstance(self.context_tokens, Unset):
            context_tokens = UNSET
        else:
            context_tokens = self.context_tokens

        temperature: float | None | Unset
        if isinstance(self.temperature, Unset):
            temperature = UNSET
        else:
            temperature = self.temperature

        top_p: float | None | Unset
        if isinstance(self.top_p, Unset):
            top_p = UNSET
        else:
            top_p = self.top_p

        tools_enabled: bool | None | Unset
        if isinstance(self.tools_enabled, Unset):
            tools_enabled = UNSET
        else:
            tools_enabled = self.tools_enabled

        mcp_tools_enabled: bool | None | Unset
        if isinstance(self.mcp_tools_enabled, Unset):
            mcp_tools_enabled = UNSET
        else:
            mcp_tools_enabled = self.mcp_tools_enabled

        reasoning_effort: None | str | Unset
        if isinstance(self.reasoning_effort, Unset):
            reasoning_effort = UNSET
        else:
            reasoning_effort = self.reasoning_effort

        runtime_version: None | str | Unset
        if isinstance(self.runtime_version, Unset):
            runtime_version = UNSET
        else:
            runtime_version = self.runtime_version

        model_digest: None | str | Unset
        if isinstance(self.model_digest, Unset):
            model_digest = UNSET
        else:
            model_digest = self.model_digest

        prompt_version: None | str | Unset
        if isinstance(self.prompt_version, Unset):
            prompt_version = UNSET
        else:
            prompt_version = self.prompt_version

        armada_version: None | str | Unset
        if isinstance(self.armada_version, Unset):
            armada_version = UNSET
        else:
            armada_version = self.armada_version

        exit_code: int | None | Unset
        if isinstance(self.exit_code, Unset):
            exit_code = UNSET
        else:
            exit_code = self.exit_code

        runtime_failure_kind: None | str | Unset
        if isinstance(self.runtime_failure_kind, Unset):
            runtime_failure_kind = UNSET
        elif isinstance(self.runtime_failure_kind, RuntimeFailureKindEnum):
            runtime_failure_kind = self.runtime_failure_kind.value
        else:
            runtime_failure_kind = self.runtime_failure_kind

        stage_check_status: None | str | Unset
        if isinstance(self.stage_check_status, Unset):
            stage_check_status = UNSET
        elif isinstance(self.stage_check_status, StageCheckStatusEnum):
            stage_check_status = self.stage_check_status.value
        else:
            stage_check_status = self.stage_check_status

        stage_check_reason: None | str | Unset
        if isinstance(self.stage_check_reason, Unset):
            stage_check_reason = UNSET
        elif isinstance(self.stage_check_reason, StageCheckReasonEnum):
            stage_check_reason = self.stage_check_reason.value
        else:
            stage_check_reason = self.stage_check_reason

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        judge_verdict: None | str | Unset
        if isinstance(self.judge_verdict, Unset):
            judge_verdict = UNSET
        else:
            judge_verdict = self.judge_verdict

        reviewed_mission_id: None | str | Unset
        if isinstance(self.reviewed_mission_id, Unset):
            reviewed_mission_id = UNSET
        else:
            reviewed_mission_id = self.reviewed_mission_id

        next_captain_id: None | str | Unset
        if isinstance(self.next_captain_id, Unset):
            next_captain_id = UNSET
        else:
            next_captain_id = self.next_captain_id

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        finished_by_outcome_id: None | str | Unset
        if isinstance(self.finished_by_outcome_id, Unset):
            finished_by_outcome_id = UNSET
        else:
            finished_by_outcome_id = self.finished_by_outcome_id

        finished_by_captain_id: None | str | Unset
        if isinstance(self.finished_by_captain_id, Unset):
            finished_by_captain_id = UNSET
        else:
            finished_by_captain_id = self.finished_by_captain_id

        prior_work_kept: bool | None | Unset
        if isinstance(self.prior_work_kept, Unset):
            prior_work_kept = UNSET
        else:
            prior_work_kept = self.prior_work_kept

        contract_repair_kind: None | str | Unset
        if isinstance(self.contract_repair_kind, Unset):
            contract_repair_kind = UNSET
        elif isinstance(self.contract_repair_kind, ContractRepairKindEnum):
            contract_repair_kind = self.contract_repair_kind.value
        else:
            contract_repair_kind = self.contract_repair_kind

        cause_rule_id: None | str | Unset
        if isinstance(self.cause_rule_id, Unset):
            cause_rule_id = UNSET
        else:
            cause_rule_id = self.cause_rule_id

        cause_note: None | str | Unset
        if isinstance(self.cause_note, Unset):
            cause_note = UNSET
        else:
            cause_note = self.cause_note

        classified_by_user_id: None | str | Unset
        if isinstance(self.classified_by_user_id, Unset):
            classified_by_user_id = UNSET
        else:
            classified_by_user_id = self.classified_by_user_id

        classified_utc: None | str | Unset
        if isinstance(self.classified_utc, Unset):
            classified_utc = UNSET
        elif isinstance(self.classified_utc, datetime.datetime):
            classified_utc = utc_text(self.classified_utc)
        else:
            classified_utc = self.classified_utc

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        duration_ms: int | None | Unset
        if isinstance(self.duration_ms, Unset):
            duration_ms = UNSET
        else:
            duration_ms = self.duration_ms

        first_response_ms: int | None | Unset
        if isinstance(self.first_response_ms, Unset):
            first_response_ms = UNSET
        else:
            first_response_ms = self.first_response_ms

        captain_tier: None | str | Unset
        if isinstance(self.captain_tier, Unset):
            captain_tier = UNSET
        elif isinstance(self.captain_tier, CaptainTierEnum):
            captain_tier = self.captain_tier.value
        else:
            captain_tier = self.captain_tier

        size_band: None | str | Unset
        if isinstance(self.size_band, Unset):
            size_band = UNSET
        elif isinstance(self.size_band, SizeBandEnum):
            size_band = self.size_band.value
        else:
            size_band = self.size_band

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        revision_id: None | str | Unset
        if isinstance(self.revision_id, Unset):
            revision_id = UNSET
        else:
            revision_id = self.revision_id

        executive_id: None | str | Unset
        if isinstance(self.executive_id, Unset):
            executive_id = UNSET
        else:
            executive_id = self.executive_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        objective_id: None | str | Unset
        if isinstance(self.objective_id, Unset):
            objective_id = UNSET
        else:
            objective_id = self.objective_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        trigger_kind: None | str | Unset
        if isinstance(self.trigger_kind, Unset):
            trigger_kind = UNSET
        elif isinstance(self.trigger_kind, WorkTriggerKindEnum):
            trigger_kind = self.trigger_kind.value
        else:
            trigger_kind = self.trigger_kind

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "MissionId": mission_id,
                "Attempt": attempt,
                "ReworkRound": rework_round,
                "Disposition": disposition,
                "SuspectedCause": suspected_cause,
                "CauseSource": cause_source,
                "IsEvaluation": is_evaluation,
                "WorkspaceKind": workspace_kind,
                "EndedUtc": ended_utc,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if voyage_id is not UNSET:
            field_dict["VoyageId"] = voyage_id
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if runtime is not UNSET:
            field_dict["Runtime"] = runtime
        if model is not UNSET:
            field_dict["Model"] = model
        if model_provider is not UNSET:
            field_dict["ModelProvider"] = model_provider
        if model_endpoint_id is not UNSET:
            field_dict["ModelEndpointId"] = model_endpoint_id
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if context_tokens is not UNSET:
            field_dict["ContextTokens"] = context_tokens
        if temperature is not UNSET:
            field_dict["Temperature"] = temperature
        if top_p is not UNSET:
            field_dict["TopP"] = top_p
        if tools_enabled is not UNSET:
            field_dict["ToolsEnabled"] = tools_enabled
        if mcp_tools_enabled is not UNSET:
            field_dict["McpToolsEnabled"] = mcp_tools_enabled
        if reasoning_effort is not UNSET:
            field_dict["ReasoningEffort"] = reasoning_effort
        if runtime_version is not UNSET:
            field_dict["RuntimeVersion"] = runtime_version
        if model_digest is not UNSET:
            field_dict["ModelDigest"] = model_digest
        if prompt_version is not UNSET:
            field_dict["PromptVersion"] = prompt_version
        if armada_version is not UNSET:
            field_dict["ArmadaVersion"] = armada_version
        if exit_code is not UNSET:
            field_dict["ExitCode"] = exit_code
        if runtime_failure_kind is not UNSET:
            field_dict["RuntimeFailureKind"] = runtime_failure_kind
        if stage_check_status is not UNSET:
            field_dict["StageCheckStatus"] = stage_check_status
        if stage_check_reason is not UNSET:
            field_dict["StageCheckReason"] = stage_check_reason
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if judge_verdict is not UNSET:
            field_dict["JudgeVerdict"] = judge_verdict
        if reviewed_mission_id is not UNSET:
            field_dict["ReviewedMissionId"] = reviewed_mission_id
        if next_captain_id is not UNSET:
            field_dict["NextCaptainId"] = next_captain_id
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if finished_by_outcome_id is not UNSET:
            field_dict["FinishedByOutcomeId"] = finished_by_outcome_id
        if finished_by_captain_id is not UNSET:
            field_dict["FinishedByCaptainId"] = finished_by_captain_id
        if prior_work_kept is not UNSET:
            field_dict["PriorWorkKept"] = prior_work_kept
        if contract_repair_kind is not UNSET:
            field_dict["ContractRepairKind"] = contract_repair_kind
        if cause_rule_id is not UNSET:
            field_dict["CauseRuleId"] = cause_rule_id
        if cause_note is not UNSET:
            field_dict["CauseNote"] = cause_note
        if classified_by_user_id is not UNSET:
            field_dict["ClassifiedByUserId"] = classified_by_user_id
        if classified_utc is not UNSET:
            field_dict["ClassifiedUtc"] = classified_utc
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if duration_ms is not UNSET:
            field_dict["DurationMs"] = duration_ms
        if first_response_ms is not UNSET:
            field_dict["FirstResponseMs"] = first_response_ms
        if captain_tier is not UNSET:
            field_dict["CaptainTier"] = captain_tier
        if size_band is not UNSET:
            field_dict["SizeBand"] = size_band
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if executive_id is not UNSET:
            field_dict["ExecutiveId"] = executive_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if objective_id is not UNSET:
            field_dict["ObjectiveId"] = objective_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if trigger_kind is not UNSET:
            field_dict["TriggerKind"] = trigger_kind
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        mission_id = d.pop("MissionId")

        attempt = d.pop("Attempt")

        rework_round = d.pop("ReworkRound")

        disposition = StageDispositionEnum(d.pop("Disposition"))

        suspected_cause = FailureCauseEnum(d.pop("SuspectedCause"))

        cause_source = FailureCauseSourceEnum(d.pop("CauseSource"))

        is_evaluation = d.pop("IsEvaluation")

        workspace_kind = WorkspaceKindEnum(d.pop("WorkspaceKind"))

        ended_utc = datetime.datetime.fromisoformat(d.pop("EndedUtc"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        voyage_id = _parse_voyage_id(d.pop("VoyageId", UNSET))

        def _parse_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        vessel_id = _parse_vessel_id(d.pop("VesselId", UNSET))

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_runtime(data: object) -> AgentRuntimeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_type_0 = AgentRuntimeEnum(data)

                return runtime_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(AgentRuntimeEnum | None | Unset, data)

        runtime = _parse_runtime(d.pop("Runtime", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_model_provider(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_provider = _parse_model_provider(d.pop("ModelProvider", UNSET))

        def _parse_model_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_endpoint_id = _parse_model_endpoint_id(d.pop("ModelEndpointId", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        context_tokens = _parse_context_tokens(d.pop("ContextTokens", UNSET))

        def _parse_temperature(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        temperature = _parse_temperature(d.pop("Temperature", UNSET))

        def _parse_top_p(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        top_p = _parse_top_p(d.pop("TopP", UNSET))

        def _parse_tools_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        tools_enabled = _parse_tools_enabled(d.pop("ToolsEnabled", UNSET))

        def _parse_mcp_tools_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        mcp_tools_enabled = _parse_mcp_tools_enabled(d.pop("McpToolsEnabled", UNSET))

        def _parse_reasoning_effort(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reasoning_effort = _parse_reasoning_effort(d.pop("ReasoningEffort", UNSET))

        def _parse_runtime_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime_version = _parse_runtime_version(d.pop("RuntimeVersion", UNSET))

        def _parse_model_digest(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_digest = _parse_model_digest(d.pop("ModelDigest", UNSET))

        def _parse_prompt_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_version = _parse_prompt_version(d.pop("PromptVersion", UNSET))

        def _parse_armada_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_version = _parse_armada_version(d.pop("ArmadaVersion", UNSET))

        def _parse_exit_code(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        exit_code = _parse_exit_code(d.pop("ExitCode", UNSET))

        def _parse_runtime_failure_kind(data: object) -> None | RuntimeFailureKindEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                runtime_failure_kind_type_0 = RuntimeFailureKindEnum(data)

                return runtime_failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeFailureKindEnum | Unset, data)

        runtime_failure_kind = _parse_runtime_failure_kind(d.pop("RuntimeFailureKind", UNSET))

        def _parse_stage_check_status(data: object) -> None | StageCheckStatusEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                stage_check_status_type_0 = StageCheckStatusEnum(data)

                return stage_check_status_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageCheckStatusEnum | Unset, data)

        stage_check_status = _parse_stage_check_status(d.pop("StageCheckStatus", UNSET))

        def _parse_stage_check_reason(data: object) -> None | StageCheckReasonEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                stage_check_reason_type_0 = StageCheckReasonEnum(data)

                return stage_check_reason_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageCheckReasonEnum | Unset, data)

        stage_check_reason = _parse_stage_check_reason(d.pop("StageCheckReason", UNSET))

        def _parse_failure_kind(data: object) -> MissionFailureKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                failure_kind_type_0 = MissionFailureKindEnum(data)

                return failure_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionFailureKindEnum | None | Unset, data)

        failure_kind = _parse_failure_kind(d.pop("FailureKind", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

        def _parse_judge_verdict(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        judge_verdict = _parse_judge_verdict(d.pop("JudgeVerdict", UNSET))

        def _parse_reviewed_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reviewed_mission_id = _parse_reviewed_mission_id(d.pop("ReviewedMissionId", UNSET))

        def _parse_next_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        next_captain_id = _parse_next_captain_id(d.pop("NextCaptainId", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_finished_by_outcome_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        finished_by_outcome_id = _parse_finished_by_outcome_id(d.pop("FinishedByOutcomeId", UNSET))

        def _parse_finished_by_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        finished_by_captain_id = _parse_finished_by_captain_id(d.pop("FinishedByCaptainId", UNSET))

        def _parse_prior_work_kept(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        prior_work_kept = _parse_prior_work_kept(d.pop("PriorWorkKept", UNSET))

        def _parse_contract_repair_kind(data: object) -> ContractRepairKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                contract_repair_kind_type_0 = ContractRepairKindEnum(data)

                return contract_repair_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ContractRepairKindEnum | None | Unset, data)

        contract_repair_kind = _parse_contract_repair_kind(d.pop("ContractRepairKind", UNSET))

        def _parse_cause_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cause_rule_id = _parse_cause_rule_id(d.pop("CauseRuleId", UNSET))

        def _parse_cause_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        cause_note = _parse_cause_note(d.pop("CauseNote", UNSET))

        def _parse_classified_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        classified_by_user_id = _parse_classified_by_user_id(d.pop("ClassifiedByUserId", UNSET))

        def _parse_classified_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                classified_utc_type_0 = datetime.datetime.fromisoformat(data)

                return classified_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        classified_utc = _parse_classified_utc(d.pop("ClassifiedUtc", UNSET))

        def _parse_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        started_utc = _parse_started_utc(d.pop("StartedUtc", UNSET))

        def _parse_duration_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_ms = _parse_duration_ms(d.pop("DurationMs", UNSET))

        def _parse_first_response_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_response_ms = _parse_first_response_ms(d.pop("FirstResponseMs", UNSET))

        def _parse_captain_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                captain_tier_type_0 = CaptainTierEnum(data)

                return captain_tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        captain_tier = _parse_captain_tier(d.pop("CaptainTier", UNSET))

        def _parse_size_band(data: object) -> None | SizeBandEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                size_band_type_0 = SizeBandEnum(data)

                return size_band_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SizeBandEnum | Unset, data)

        size_band = _parse_size_band(d.pop("SizeBand", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revision_id = _parse_revision_id(d.pop("RevisionId", UNSET))

        def _parse_executive_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_id = _parse_executive_id(d.pop("ExecutiveId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_objective_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        objective_id = _parse_objective_id(d.pop("ObjectiveId", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_trigger_kind(data: object) -> None | Unset | WorkTriggerKindEnum:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                trigger_kind_type_0 = WorkTriggerKindEnum(data)

                return trigger_kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkTriggerKindEnum, data)

        trigger_kind = _parse_trigger_kind(d.pop("TriggerKind", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        stage_outcome = cls(
            id=id,
            mission_id=mission_id,
            attempt=attempt,
            rework_round=rework_round,
            disposition=disposition,
            suspected_cause=suspected_cause,
            cause_source=cause_source,
            is_evaluation=is_evaluation,
            workspace_kind=workspace_kind,
            ended_utc=ended_utc,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            captain_name=captain_name,
            employee_name=employee_name,
            runtime=runtime,
            model=model,
            model_provider=model_provider,
            model_endpoint_id=model_endpoint_id,
            harbor_id=harbor_id,
            context_tokens=context_tokens,
            temperature=temperature,
            top_p=top_p,
            tools_enabled=tools_enabled,
            mcp_tools_enabled=mcp_tools_enabled,
            reasoning_effort=reasoning_effort,
            runtime_version=runtime_version,
            model_digest=model_digest,
            prompt_version=prompt_version,
            armada_version=armada_version,
            exit_code=exit_code,
            runtime_failure_kind=runtime_failure_kind,
            stage_check_status=stage_check_status,
            stage_check_reason=stage_check_reason,
            failure_kind=failure_kind,
            failure_reason=failure_reason,
            judge_verdict=judge_verdict,
            reviewed_mission_id=reviewed_mission_id,
            next_captain_id=next_captain_id,
            commit_hash=commit_hash,
            finished_by_outcome_id=finished_by_outcome_id,
            finished_by_captain_id=finished_by_captain_id,
            prior_work_kept=prior_work_kept,
            contract_repair_kind=contract_repair_kind,
            cause_rule_id=cause_rule_id,
            cause_note=cause_note,
            classified_by_user_id=classified_by_user_id,
            classified_utc=classified_utc,
            started_utc=started_utc,
            duration_ms=duration_ms,
            first_response_ms=first_response_ms,
            captain_tier=captain_tier,
            size_band=size_band,
            employee_id=employee_id,
            revision_id=revision_id,
            executive_id=executive_id,
            lineage_id=lineage_id,
            objective_id=objective_id,
            duty=duty,
            trigger_kind=trigger_kind,
            login_id=login_id,
        )

        stage_outcome.additional_properties = d
        return stage_outcome

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
