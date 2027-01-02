from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_target_source_enum import CaptainTargetSourceEnum
from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.mission_branch_strategy_enum import MissionBranchStrategyEnum
from ..models.mission_failure_kind_enum import MissionFailureKindEnum
from ..models.mission_mode_enum import MissionModeEnum
from ..models.mission_status_enum import MissionStatusEnum
from ..models.review_deny_action_enum import ReviewDenyActionEnum
from ..models.stage_overrun_action_enum import StageOverrunActionEnum
from ..models.workspace_kind_enum import WorkspaceKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.brief_lint_finding_input import BriefLintFindingInput
    from ..models.captain_target_input import CaptainTargetInput
    from ..models.mission_assignment_blocker_input import MissionAssignmentBlockerInput
    from ..models.mission_note_input import MissionNoteInput
    from ..models.mission_overlap_warning_input import MissionOverlapWarningInput
    from ..models.mission_playbook_snapshot_input import MissionPlaybookSnapshotInput
    from ..models.mission_standing_input import MissionStandingInput
    from ..models.mission_wait_interval_input import MissionWaitIntervalInput
    from ..models.routing_advice_input import RoutingAdviceInput
    from ..models.runtime_activity_input import RuntimeActivityInput
    from ..models.scratch_workspace_request_input import ScratchWorkspaceRequestInput
    from ..models.selected_playbook_input import SelectedPlaybookInput
    from ..models.worker_envelope_input import WorkerEnvelopeInput


T = TypeVar("T", bound="MissionInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "VoyageId",
    "VesselId",
    "CaptainId",
    "RequestedCaptainId",
    "CaptainTarget",
    "CaptainTargetSource",
    "AssignedHarborId",
    "Title",
    "Description",
    "Status",
    "Mode",
    "WorkspaceKind",
    "Workspace",
    "Priority",
    "RedispatchAttempts",
    "OutputRepairAttempts",
    "NoOpRedispatchAttempts",
    "ModelTimeoutRecoveries",
    "ProcessExitRecoveries",
    "AdmiralRestartRecoveries",
    "HostLostRecoveries",
    "StageFirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "StageOverrunAction",
    "StageElapsedMs",
    "StageSegmentStartedUtc",
    "FirstResponseTimeouts",
    "StageReroutes",
    "FirstOutputUtc",
    "PromptChars",
    "PromptTokens",
    "IsRescue",
    "IsEvaluation",
    "WorkerEnvelope",
    "ReworkRound",
    "ReworkTieredUp",
    "Tier",
    "ParentMissionId",
    "RescueOfMissionId",
    "TierUpCount",
    "TieredUpFromCaptainId",
    "TieredUpFromModel",
    "TieredUpFromLoginId",
    "FanOutCompletedUtc",
    "ArchitectSourceMissionId",
    "ArchitectPlanIndex",
    "LaunchIntentUtc",
    "LaunchJobId",
    "Notes",
    "BranchStrategy",
    "BaseBranchName",
    "ReadyUtc",
    "AssignedUtc",
    "Depth",
    "OwnedPathsJson",
    "ReadsPathsJson",
    "BranchName",
    "DockId",
    "ProcessId",
    "LastHeartbeatUtc",
    "StallRecoveryAttempts",
    "PrUrl",
    "CommitHash",
    "DiffSnapshot",
    "AgentOutput",
    "EmployeeName",
    "Duty",
    "EmployeeId",
    "RevisionId",
    "LineageId",
    "Hop",
    "LineageDepth",
    "RequestedByEmployeeId",
    "AllowedCaptainSetId",
    "LandingHeld",
    "LandingReleasedUtc",
    "LandingReleasedBy",
    "LandingProposedUtc",
    "DependsOnMissionId",
    "FailureReason",
    "FailureKind",
    "LastBlackBoxEntryId",
    "OverlapWarnings",
    "BriefLintWarnings",
    "RoutingAdvice",
    "StartCommit",
    "WaitForVoyageWorkers",
    "RequiresReview",
    "ReviewDenyAction",
    "ReviewComment",
    "ReviewedByUserId",
    "ReviewRequestedUtc",
    "ReviewDeadlineUtc",
    "ReviewedUtc",
    "SelectedPlaybooks",
    "PlaybookSnapshots",
    "AssignmentBlocker",
    "Standing",
    "Activity",
    "Waits",
    "RestoredMissionIds",
    "CreatedUtc",
    "StartedUtc",
    "CompletedUtc",
    "TotalRuntimeMs",
    "LastUpdateUtc",
)


@_attrs_define
class MissionInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        voyage_id (None | str | Unset):
        vessel_id (None | str | Unset):
        captain_id (None | str | Unset):
        requested_captain_id (None | str | Unset):
        captain_target (CaptainTargetInput | None | Unset):
        captain_target_source (CaptainTargetSourceEnum | None | Unset):
        assigned_harbor_id (None | str | Unset):
        title (str | Unset):
        description (None | str | Unset):
        status (MissionStatusEnum | Unset):
        mode (MissionModeEnum | Unset):
        workspace_kind (WorkspaceKindEnum | Unset):
        workspace (None | ScratchWorkspaceRequestInput | Unset):
        priority (int | Unset):
        redispatch_attempts (int | Unset):
        output_repair_attempts (int | Unset):
        no_op_redispatch_attempts (int | Unset):
        model_timeout_recoveries (int | Unset):
        process_exit_recoveries (int | Unset):
        admiral_restart_recoveries (int | Unset):
        host_lost_recoveries (int | Unset):
        stage_first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        stage_overrun_action (None | StageOverrunActionEnum | Unset):
        stage_elapsed_ms (int | Unset):
        stage_segment_started_utc (datetime.datetime | None | Unset):
        first_response_timeouts (int | Unset):
        stage_reroutes (int | Unset):
        first_output_utc (datetime.datetime | None | Unset):
        prompt_chars (int | None | Unset):
        prompt_tokens (int | None | Unset):
        is_rescue (bool | Unset):
        is_evaluation (bool | Unset):
        worker_envelope (None | Unset | WorkerEnvelopeInput):
        rework_round (int | Unset):
        rework_tiered_up (bool | Unset):
        tier (CaptainTierEnum | None | Unset):
        parent_mission_id (None | str | Unset):
        rescue_of_mission_id (None | str | Unset):
        tier_up_count (int | Unset):
        tiered_up_from_captain_id (None | str | Unset):
        tiered_up_from_model (None | str | Unset):
        tiered_up_from_login_id (None | str | Unset):
        fan_out_completed_utc (datetime.datetime | None | Unset):
        architect_source_mission_id (None | str | Unset):
        architect_plan_index (int | None | Unset):
        launch_intent_utc (datetime.datetime | None | Unset):
        launch_job_id (None | str | Unset):
        notes (list[MissionNoteInput] | Unset):
        branch_strategy (MissionBranchStrategyEnum | Unset):
        base_branch_name (None | str | Unset):
        ready_utc (datetime.datetime | None | Unset):
        assigned_utc (datetime.datetime | None | Unset):
        depth (int | Unset):
        owned_paths_json (None | str | Unset):
        reads_paths_json (None | str | Unset):
        branch_name (None | str | Unset):
        dock_id (None | str | Unset):
        process_id (int | None | Unset):
        last_heartbeat_utc (datetime.datetime | None | Unset):
        stall_recovery_attempts (int | Unset):
        pr_url (None | str | Unset):
        commit_hash (None | str | Unset):
        diff_snapshot (None | str | Unset):
        agent_output (None | str | Unset):
        employee_name (None | str | Unset):
        duty (DutyEnum | None | Unset):
        employee_id (None | str | Unset):
        revision_id (None | str | Unset):
        lineage_id (None | str | Unset):
        hop (int | Unset):
        lineage_depth (int | Unset):
        requested_by_employee_id (None | str | Unset):
        allowed_captain_set_id (None | str | Unset):
        landing_held (bool | Unset):
        landing_released_utc (datetime.datetime | None | Unset):
        landing_released_by (None | str | Unset):
        landing_proposed_utc (datetime.datetime | None | Unset):
        depends_on_mission_id (None | str | Unset):
        failure_reason (None | str | Unset):
        failure_kind (MissionFailureKindEnum | None | Unset):
        last_black_box_entry_id (None | str | Unset):
        overlap_warnings (list[MissionOverlapWarningInput] | None | Unset):
        brief_lint_warnings (list[BriefLintFindingInput] | None | Unset):
        routing_advice (None | RoutingAdviceInput | Unset):
        start_commit (None | str | Unset):
        wait_for_voyage_workers (bool | Unset):
        requires_review (bool | Unset):
        review_deny_action (ReviewDenyActionEnum | Unset):
        review_comment (None | str | Unset):
        reviewed_by_user_id (None | str | Unset):
        review_requested_utc (datetime.datetime | None | Unset):
        review_deadline_utc (datetime.datetime | None | Unset):
        reviewed_utc (datetime.datetime | None | Unset):
        selected_playbooks (list[SelectedPlaybookInput] | Unset):
        playbook_snapshots (list[MissionPlaybookSnapshotInput] | Unset):
        assignment_blocker (MissionAssignmentBlockerInput | None | Unset):
        standing (MissionStandingInput | None | Unset):
        activity (None | RuntimeActivityInput | Unset):
        waits (list[MissionWaitIntervalInput] | None | Unset):
        restored_mission_ids (list[str] | None | Unset):
        created_utc (datetime.datetime | Unset):
        started_utc (datetime.datetime | None | Unset):
        completed_utc (datetime.datetime | None | Unset):
        total_runtime_ms (int | None | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    voyage_id: None | str | Unset = UNSET
    vessel_id: None | str | Unset = UNSET
    captain_id: None | str | Unset = UNSET
    requested_captain_id: None | str | Unset = UNSET
    captain_target: CaptainTargetInput | None | Unset = UNSET
    captain_target_source: CaptainTargetSourceEnum | None | Unset = UNSET
    assigned_harbor_id: None | str | Unset = UNSET
    title: str | Unset = UNSET
    description: None | str | Unset = UNSET
    status: MissionStatusEnum | Unset = UNSET
    mode: MissionModeEnum | Unset = UNSET
    workspace_kind: WorkspaceKindEnum | Unset = UNSET
    workspace: None | ScratchWorkspaceRequestInput | Unset = UNSET
    priority: int | Unset = UNSET
    redispatch_attempts: int | Unset = UNSET
    output_repair_attempts: int | Unset = UNSET
    no_op_redispatch_attempts: int | Unset = UNSET
    model_timeout_recoveries: int | Unset = UNSET
    process_exit_recoveries: int | Unset = UNSET
    admiral_restart_recoveries: int | Unset = UNSET
    host_lost_recoveries: int | Unset = UNSET
    stage_first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    stage_overrun_action: None | StageOverrunActionEnum | Unset = UNSET
    stage_elapsed_ms: int | Unset = UNSET
    stage_segment_started_utc: datetime.datetime | None | Unset = UNSET
    first_response_timeouts: int | Unset = UNSET
    stage_reroutes: int | Unset = UNSET
    first_output_utc: datetime.datetime | None | Unset = UNSET
    prompt_chars: int | None | Unset = UNSET
    prompt_tokens: int | None | Unset = UNSET
    is_rescue: bool | Unset = UNSET
    is_evaluation: bool | Unset = UNSET
    worker_envelope: None | Unset | WorkerEnvelopeInput = UNSET
    rework_round: int | Unset = UNSET
    rework_tiered_up: bool | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    parent_mission_id: None | str | Unset = UNSET
    rescue_of_mission_id: None | str | Unset = UNSET
    tier_up_count: int | Unset = UNSET
    tiered_up_from_captain_id: None | str | Unset = UNSET
    tiered_up_from_model: None | str | Unset = UNSET
    tiered_up_from_login_id: None | str | Unset = UNSET
    fan_out_completed_utc: datetime.datetime | None | Unset = UNSET
    architect_source_mission_id: None | str | Unset = UNSET
    architect_plan_index: int | None | Unset = UNSET
    launch_intent_utc: datetime.datetime | None | Unset = UNSET
    launch_job_id: None | str | Unset = UNSET
    notes: list[MissionNoteInput] | Unset = UNSET
    branch_strategy: MissionBranchStrategyEnum | Unset = UNSET
    base_branch_name: None | str | Unset = UNSET
    ready_utc: datetime.datetime | None | Unset = UNSET
    assigned_utc: datetime.datetime | None | Unset = UNSET
    depth: int | Unset = UNSET
    owned_paths_json: None | str | Unset = UNSET
    reads_paths_json: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    dock_id: None | str | Unset = UNSET
    process_id: int | None | Unset = UNSET
    last_heartbeat_utc: datetime.datetime | None | Unset = UNSET
    stall_recovery_attempts: int | Unset = UNSET
    pr_url: None | str | Unset = UNSET
    commit_hash: None | str | Unset = UNSET
    diff_snapshot: None | str | Unset = UNSET
    agent_output: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    revision_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    hop: int | Unset = UNSET
    lineage_depth: int | Unset = UNSET
    requested_by_employee_id: None | str | Unset = UNSET
    allowed_captain_set_id: None | str | Unset = UNSET
    landing_held: bool | Unset = UNSET
    landing_released_utc: datetime.datetime | None | Unset = UNSET
    landing_released_by: None | str | Unset = UNSET
    landing_proposed_utc: datetime.datetime | None | Unset = UNSET
    depends_on_mission_id: None | str | Unset = UNSET
    failure_reason: None | str | Unset = UNSET
    failure_kind: MissionFailureKindEnum | None | Unset = UNSET
    last_black_box_entry_id: None | str | Unset = UNSET
    overlap_warnings: list[MissionOverlapWarningInput] | None | Unset = UNSET
    brief_lint_warnings: list[BriefLintFindingInput] | None | Unset = UNSET
    routing_advice: None | RoutingAdviceInput | Unset = UNSET
    start_commit: None | str | Unset = UNSET
    wait_for_voyage_workers: bool | Unset = UNSET
    requires_review: bool | Unset = UNSET
    review_deny_action: ReviewDenyActionEnum | Unset = UNSET
    review_comment: None | str | Unset = UNSET
    reviewed_by_user_id: None | str | Unset = UNSET
    review_requested_utc: datetime.datetime | None | Unset = UNSET
    review_deadline_utc: datetime.datetime | None | Unset = UNSET
    reviewed_utc: datetime.datetime | None | Unset = UNSET
    selected_playbooks: list[SelectedPlaybookInput] | Unset = UNSET
    playbook_snapshots: list[MissionPlaybookSnapshotInput] | Unset = UNSET
    assignment_blocker: MissionAssignmentBlockerInput | None | Unset = UNSET
    standing: MissionStandingInput | None | Unset = UNSET
    activity: None | RuntimeActivityInput | Unset = UNSET
    waits: list[MissionWaitIntervalInput] | None | Unset = UNSET
    restored_mission_ids: list[str] | None | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    started_utc: datetime.datetime | None | Unset = UNSET
    completed_utc: datetime.datetime | None | Unset = UNSET
    total_runtime_ms: int | None | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.mission_assignment_blocker_input import MissionAssignmentBlockerInput  # noqa: PLC0415
        from ..models.mission_standing_input import MissionStandingInput  # noqa: PLC0415
        from ..models.routing_advice_input import RoutingAdviceInput  # noqa: PLC0415
        from ..models.runtime_activity_input import RuntimeActivityInput  # noqa: PLC0415
        from ..models.scratch_workspace_request_input import ScratchWorkspaceRequestInput  # noqa: PLC0415
        from ..models.worker_envelope_input import WorkerEnvelopeInput  # noqa: PLC0415

        id = self.id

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

        requested_captain_id: None | str | Unset
        if isinstance(self.requested_captain_id, Unset):
            requested_captain_id = UNSET
        else:
            requested_captain_id = self.requested_captain_id

        captain_target: dict[str, Any] | None | Unset
        if isinstance(self.captain_target, Unset):
            captain_target = UNSET
        elif isinstance(self.captain_target, CaptainTargetInput):
            captain_target = self.captain_target.to_dict()
        else:
            captain_target = self.captain_target

        captain_target_source: None | str | Unset
        if isinstance(self.captain_target_source, Unset):
            captain_target_source = UNSET
        elif isinstance(self.captain_target_source, CaptainTargetSourceEnum):
            captain_target_source = self.captain_target_source.value
        else:
            captain_target_source = self.captain_target_source

        assigned_harbor_id: None | str | Unset
        if isinstance(self.assigned_harbor_id, Unset):
            assigned_harbor_id = UNSET
        else:
            assigned_harbor_id = self.assigned_harbor_id

        title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        status: str | Unset = UNSET
        if not isinstance(self.status, Unset):
            status = self.status.value

        mode: str | Unset = UNSET
        if not isinstance(self.mode, Unset):
            mode = self.mode.value

        workspace_kind: str | Unset = UNSET
        if not isinstance(self.workspace_kind, Unset):
            workspace_kind = self.workspace_kind.value

        workspace: dict[str, Any] | None | Unset
        if isinstance(self.workspace, Unset):
            workspace = UNSET
        elif isinstance(self.workspace, ScratchWorkspaceRequestInput):
            workspace = self.workspace.to_dict()
        else:
            workspace = self.workspace

        priority = self.priority

        redispatch_attempts = self.redispatch_attempts

        output_repair_attempts = self.output_repair_attempts

        no_op_redispatch_attempts = self.no_op_redispatch_attempts

        model_timeout_recoveries = self.model_timeout_recoveries

        process_exit_recoveries = self.process_exit_recoveries

        admiral_restart_recoveries = self.admiral_restart_recoveries

        host_lost_recoveries = self.host_lost_recoveries

        stage_first_response_timeout_ms: int | None | Unset
        if isinstance(self.stage_first_response_timeout_ms, Unset):
            stage_first_response_timeout_ms = UNSET
        else:
            stage_first_response_timeout_ms = self.stage_first_response_timeout_ms

        stage_budget_minutes: int | None | Unset
        if isinstance(self.stage_budget_minutes, Unset):
            stage_budget_minutes = UNSET
        else:
            stage_budget_minutes = self.stage_budget_minutes

        stage_overrun_action: None | str | Unset
        if isinstance(self.stage_overrun_action, Unset):
            stage_overrun_action = UNSET
        elif isinstance(self.stage_overrun_action, StageOverrunActionEnum):
            stage_overrun_action = self.stage_overrun_action.value
        else:
            stage_overrun_action = self.stage_overrun_action

        stage_elapsed_ms = self.stage_elapsed_ms

        stage_segment_started_utc: None | str | Unset
        if isinstance(self.stage_segment_started_utc, Unset):
            stage_segment_started_utc = UNSET
        elif isinstance(self.stage_segment_started_utc, datetime.datetime):
            stage_segment_started_utc = utc_text(self.stage_segment_started_utc)
        else:
            stage_segment_started_utc = self.stage_segment_started_utc

        first_response_timeouts = self.first_response_timeouts

        stage_reroutes = self.stage_reroutes

        first_output_utc: None | str | Unset
        if isinstance(self.first_output_utc, Unset):
            first_output_utc = UNSET
        elif isinstance(self.first_output_utc, datetime.datetime):
            first_output_utc = utc_text(self.first_output_utc)
        else:
            first_output_utc = self.first_output_utc

        prompt_chars: int | None | Unset
        if isinstance(self.prompt_chars, Unset):
            prompt_chars = UNSET
        else:
            prompt_chars = self.prompt_chars

        prompt_tokens: int | None | Unset
        if isinstance(self.prompt_tokens, Unset):
            prompt_tokens = UNSET
        else:
            prompt_tokens = self.prompt_tokens

        is_rescue = self.is_rescue

        is_evaluation = self.is_evaluation

        worker_envelope: dict[str, Any] | None | Unset
        if isinstance(self.worker_envelope, Unset):
            worker_envelope = UNSET
        elif isinstance(self.worker_envelope, WorkerEnvelopeInput):
            worker_envelope = self.worker_envelope.to_dict()
        else:
            worker_envelope = self.worker_envelope

        rework_round = self.rework_round

        rework_tiered_up = self.rework_tiered_up

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        parent_mission_id: None | str | Unset
        if isinstance(self.parent_mission_id, Unset):
            parent_mission_id = UNSET
        else:
            parent_mission_id = self.parent_mission_id

        rescue_of_mission_id: None | str | Unset
        if isinstance(self.rescue_of_mission_id, Unset):
            rescue_of_mission_id = UNSET
        else:
            rescue_of_mission_id = self.rescue_of_mission_id

        tier_up_count = self.tier_up_count

        tiered_up_from_captain_id: None | str | Unset
        if isinstance(self.tiered_up_from_captain_id, Unset):
            tiered_up_from_captain_id = UNSET
        else:
            tiered_up_from_captain_id = self.tiered_up_from_captain_id

        tiered_up_from_model: None | str | Unset
        if isinstance(self.tiered_up_from_model, Unset):
            tiered_up_from_model = UNSET
        else:
            tiered_up_from_model = self.tiered_up_from_model

        tiered_up_from_login_id: None | str | Unset
        if isinstance(self.tiered_up_from_login_id, Unset):
            tiered_up_from_login_id = UNSET
        else:
            tiered_up_from_login_id = self.tiered_up_from_login_id

        fan_out_completed_utc: None | str | Unset
        if isinstance(self.fan_out_completed_utc, Unset):
            fan_out_completed_utc = UNSET
        elif isinstance(self.fan_out_completed_utc, datetime.datetime):
            fan_out_completed_utc = utc_text(self.fan_out_completed_utc)
        else:
            fan_out_completed_utc = self.fan_out_completed_utc

        architect_source_mission_id: None | str | Unset
        if isinstance(self.architect_source_mission_id, Unset):
            architect_source_mission_id = UNSET
        else:
            architect_source_mission_id = self.architect_source_mission_id

        architect_plan_index: int | None | Unset
        if isinstance(self.architect_plan_index, Unset):
            architect_plan_index = UNSET
        else:
            architect_plan_index = self.architect_plan_index

        launch_intent_utc: None | str | Unset
        if isinstance(self.launch_intent_utc, Unset):
            launch_intent_utc = UNSET
        elif isinstance(self.launch_intent_utc, datetime.datetime):
            launch_intent_utc = utc_text(self.launch_intent_utc)
        else:
            launch_intent_utc = self.launch_intent_utc

        launch_job_id: None | str | Unset
        if isinstance(self.launch_job_id, Unset):
            launch_job_id = UNSET
        else:
            launch_job_id = self.launch_job_id

        notes: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.notes, Unset):
            notes = []
            for notes_item_data in self.notes:
                notes_item = notes_item_data.to_dict()
                notes.append(notes_item)

        branch_strategy: str | Unset = UNSET
        if not isinstance(self.branch_strategy, Unset):
            branch_strategy = self.branch_strategy.value

        base_branch_name: None | str | Unset
        if isinstance(self.base_branch_name, Unset):
            base_branch_name = UNSET
        else:
            base_branch_name = self.base_branch_name

        ready_utc: None | str | Unset
        if isinstance(self.ready_utc, Unset):
            ready_utc = UNSET
        elif isinstance(self.ready_utc, datetime.datetime):
            ready_utc = utc_text(self.ready_utc)
        else:
            ready_utc = self.ready_utc

        assigned_utc: None | str | Unset
        if isinstance(self.assigned_utc, Unset):
            assigned_utc = UNSET
        elif isinstance(self.assigned_utc, datetime.datetime):
            assigned_utc = utc_text(self.assigned_utc)
        else:
            assigned_utc = self.assigned_utc

        depth = self.depth

        owned_paths_json: None | str | Unset
        if isinstance(self.owned_paths_json, Unset):
            owned_paths_json = UNSET
        else:
            owned_paths_json = self.owned_paths_json

        reads_paths_json: None | str | Unset
        if isinstance(self.reads_paths_json, Unset):
            reads_paths_json = UNSET
        else:
            reads_paths_json = self.reads_paths_json

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        process_id: int | None | Unset
        if isinstance(self.process_id, Unset):
            process_id = UNSET
        else:
            process_id = self.process_id

        last_heartbeat_utc: None | str | Unset
        if isinstance(self.last_heartbeat_utc, Unset):
            last_heartbeat_utc = UNSET
        elif isinstance(self.last_heartbeat_utc, datetime.datetime):
            last_heartbeat_utc = utc_text(self.last_heartbeat_utc)
        else:
            last_heartbeat_utc = self.last_heartbeat_utc

        stall_recovery_attempts = self.stall_recovery_attempts

        pr_url: None | str | Unset
        if isinstance(self.pr_url, Unset):
            pr_url = UNSET
        else:
            pr_url = self.pr_url

        commit_hash: None | str | Unset
        if isinstance(self.commit_hash, Unset):
            commit_hash = UNSET
        else:
            commit_hash = self.commit_hash

        diff_snapshot: None | str | Unset
        if isinstance(self.diff_snapshot, Unset):
            diff_snapshot = UNSET
        else:
            diff_snapshot = self.diff_snapshot

        agent_output: None | str | Unset
        if isinstance(self.agent_output, Unset):
            agent_output = UNSET
        else:
            agent_output = self.agent_output

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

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

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        hop = self.hop

        lineage_depth = self.lineage_depth

        requested_by_employee_id: None | str | Unset
        if isinstance(self.requested_by_employee_id, Unset):
            requested_by_employee_id = UNSET
        else:
            requested_by_employee_id = self.requested_by_employee_id

        allowed_captain_set_id: None | str | Unset
        if isinstance(self.allowed_captain_set_id, Unset):
            allowed_captain_set_id = UNSET
        else:
            allowed_captain_set_id = self.allowed_captain_set_id

        landing_held = self.landing_held

        landing_released_utc: None | str | Unset
        if isinstance(self.landing_released_utc, Unset):
            landing_released_utc = UNSET
        elif isinstance(self.landing_released_utc, datetime.datetime):
            landing_released_utc = utc_text(self.landing_released_utc)
        else:
            landing_released_utc = self.landing_released_utc

        landing_released_by: None | str | Unset
        if isinstance(self.landing_released_by, Unset):
            landing_released_by = UNSET
        else:
            landing_released_by = self.landing_released_by

        landing_proposed_utc: None | str | Unset
        if isinstance(self.landing_proposed_utc, Unset):
            landing_proposed_utc = UNSET
        elif isinstance(self.landing_proposed_utc, datetime.datetime):
            landing_proposed_utc = utc_text(self.landing_proposed_utc)
        else:
            landing_proposed_utc = self.landing_proposed_utc

        depends_on_mission_id: None | str | Unset
        if isinstance(self.depends_on_mission_id, Unset):
            depends_on_mission_id = UNSET
        else:
            depends_on_mission_id = self.depends_on_mission_id

        failure_reason: None | str | Unset
        if isinstance(self.failure_reason, Unset):
            failure_reason = UNSET
        else:
            failure_reason = self.failure_reason

        failure_kind: None | str | Unset
        if isinstance(self.failure_kind, Unset):
            failure_kind = UNSET
        elif isinstance(self.failure_kind, MissionFailureKindEnum):
            failure_kind = self.failure_kind.value
        else:
            failure_kind = self.failure_kind

        last_black_box_entry_id: None | str | Unset
        if isinstance(self.last_black_box_entry_id, Unset):
            last_black_box_entry_id = UNSET
        else:
            last_black_box_entry_id = self.last_black_box_entry_id

        overlap_warnings: list[dict[str, Any]] | None | Unset
        if isinstance(self.overlap_warnings, Unset):
            overlap_warnings = UNSET
        elif isinstance(self.overlap_warnings, list):
            overlap_warnings = []
            for overlap_warnings_type_0_item_data in self.overlap_warnings:
                overlap_warnings_type_0_item = overlap_warnings_type_0_item_data.to_dict()
                overlap_warnings.append(overlap_warnings_type_0_item)

        else:
            overlap_warnings = self.overlap_warnings

        brief_lint_warnings: list[dict[str, Any]] | None | Unset
        if isinstance(self.brief_lint_warnings, Unset):
            brief_lint_warnings = UNSET
        elif isinstance(self.brief_lint_warnings, list):
            brief_lint_warnings = []
            for brief_lint_warnings_type_0_item_data in self.brief_lint_warnings:
                brief_lint_warnings_type_0_item = brief_lint_warnings_type_0_item_data.to_dict()
                brief_lint_warnings.append(brief_lint_warnings_type_0_item)

        else:
            brief_lint_warnings = self.brief_lint_warnings

        routing_advice: dict[str, Any] | None | Unset
        if isinstance(self.routing_advice, Unset):
            routing_advice = UNSET
        elif isinstance(self.routing_advice, RoutingAdviceInput):
            routing_advice = self.routing_advice.to_dict()
        else:
            routing_advice = self.routing_advice

        start_commit: None | str | Unset
        if isinstance(self.start_commit, Unset):
            start_commit = UNSET
        else:
            start_commit = self.start_commit

        wait_for_voyage_workers = self.wait_for_voyage_workers

        requires_review = self.requires_review

        review_deny_action: str | Unset = UNSET
        if not isinstance(self.review_deny_action, Unset):
            review_deny_action = self.review_deny_action.value

        review_comment: None | str | Unset
        if isinstance(self.review_comment, Unset):
            review_comment = UNSET
        else:
            review_comment = self.review_comment

        reviewed_by_user_id: None | str | Unset
        if isinstance(self.reviewed_by_user_id, Unset):
            reviewed_by_user_id = UNSET
        else:
            reviewed_by_user_id = self.reviewed_by_user_id

        review_requested_utc: None | str | Unset
        if isinstance(self.review_requested_utc, Unset):
            review_requested_utc = UNSET
        elif isinstance(self.review_requested_utc, datetime.datetime):
            review_requested_utc = utc_text(self.review_requested_utc)
        else:
            review_requested_utc = self.review_requested_utc

        review_deadline_utc: None | str | Unset
        if isinstance(self.review_deadline_utc, Unset):
            review_deadline_utc = UNSET
        elif isinstance(self.review_deadline_utc, datetime.datetime):
            review_deadline_utc = utc_text(self.review_deadline_utc)
        else:
            review_deadline_utc = self.review_deadline_utc

        reviewed_utc: None | str | Unset
        if isinstance(self.reviewed_utc, Unset):
            reviewed_utc = UNSET
        elif isinstance(self.reviewed_utc, datetime.datetime):
            reviewed_utc = utc_text(self.reviewed_utc)
        else:
            reviewed_utc = self.reviewed_utc

        selected_playbooks: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.selected_playbooks, Unset):
            selected_playbooks = []
            for selected_playbooks_item_data in self.selected_playbooks:
                selected_playbooks_item = selected_playbooks_item_data.to_dict()
                selected_playbooks.append(selected_playbooks_item)

        playbook_snapshots: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.playbook_snapshots, Unset):
            playbook_snapshots = []
            for playbook_snapshots_item_data in self.playbook_snapshots:
                playbook_snapshots_item = playbook_snapshots_item_data.to_dict()
                playbook_snapshots.append(playbook_snapshots_item)

        assignment_blocker: dict[str, Any] | None | Unset
        if isinstance(self.assignment_blocker, Unset):
            assignment_blocker = UNSET
        elif isinstance(self.assignment_blocker, MissionAssignmentBlockerInput):
            assignment_blocker = self.assignment_blocker.to_dict()
        else:
            assignment_blocker = self.assignment_blocker

        standing: dict[str, Any] | None | Unset
        if isinstance(self.standing, Unset):
            standing = UNSET
        elif isinstance(self.standing, MissionStandingInput):
            standing = self.standing.to_dict()
        else:
            standing = self.standing

        activity: dict[str, Any] | None | Unset
        if isinstance(self.activity, Unset):
            activity = UNSET
        elif isinstance(self.activity, RuntimeActivityInput):
            activity = self.activity.to_dict()
        else:
            activity = self.activity

        waits: list[dict[str, Any]] | None | Unset
        if isinstance(self.waits, Unset):
            waits = UNSET
        elif isinstance(self.waits, list):
            waits = []
            for waits_type_0_item_data in self.waits:
                waits_type_0_item = waits_type_0_item_data.to_dict()
                waits.append(waits_type_0_item)

        else:
            waits = self.waits

        restored_mission_ids: list[str] | None | Unset
        if isinstance(self.restored_mission_ids, Unset):
            restored_mission_ids = UNSET
        elif isinstance(self.restored_mission_ids, list):
            restored_mission_ids = self.restored_mission_ids

        else:
            restored_mission_ids = self.restored_mission_ids

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        started_utc: None | str | Unset
        if isinstance(self.started_utc, Unset):
            started_utc = UNSET
        elif isinstance(self.started_utc, datetime.datetime):
            started_utc = utc_text(self.started_utc)
        else:
            started_utc = self.started_utc

        completed_utc: None | str | Unset
        if isinstance(self.completed_utc, Unset):
            completed_utc = UNSET
        elif isinstance(self.completed_utc, datetime.datetime):
            completed_utc = utc_text(self.completed_utc)
        else:
            completed_utc = self.completed_utc

        total_runtime_ms: int | None | Unset
        if isinstance(self.total_runtime_ms, Unset):
            total_runtime_ms = UNSET
        else:
            total_runtime_ms = self.total_runtime_ms

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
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
        if requested_captain_id is not UNSET:
            field_dict["RequestedCaptainId"] = requested_captain_id
        if captain_target is not UNSET:
            field_dict["CaptainTarget"] = captain_target
        if captain_target_source is not UNSET:
            field_dict["CaptainTargetSource"] = captain_target_source
        if assigned_harbor_id is not UNSET:
            field_dict["AssignedHarborId"] = assigned_harbor_id
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if status is not UNSET:
            field_dict["Status"] = status
        if mode is not UNSET:
            field_dict["Mode"] = mode
        if workspace_kind is not UNSET:
            field_dict["WorkspaceKind"] = workspace_kind
        if workspace is not UNSET:
            field_dict["Workspace"] = workspace
        if priority is not UNSET:
            field_dict["Priority"] = priority
        if redispatch_attempts is not UNSET:
            field_dict["RedispatchAttempts"] = redispatch_attempts
        if output_repair_attempts is not UNSET:
            field_dict["OutputRepairAttempts"] = output_repair_attempts
        if no_op_redispatch_attempts is not UNSET:
            field_dict["NoOpRedispatchAttempts"] = no_op_redispatch_attempts
        if model_timeout_recoveries is not UNSET:
            field_dict["ModelTimeoutRecoveries"] = model_timeout_recoveries
        if process_exit_recoveries is not UNSET:
            field_dict["ProcessExitRecoveries"] = process_exit_recoveries
        if admiral_restart_recoveries is not UNSET:
            field_dict["AdmiralRestartRecoveries"] = admiral_restart_recoveries
        if host_lost_recoveries is not UNSET:
            field_dict["HostLostRecoveries"] = host_lost_recoveries
        if stage_first_response_timeout_ms is not UNSET:
            field_dict["StageFirstResponseTimeoutMs"] = stage_first_response_timeout_ms
        if stage_budget_minutes is not UNSET:
            field_dict["StageBudgetMinutes"] = stage_budget_minutes
        if stage_overrun_action is not UNSET:
            field_dict["StageOverrunAction"] = stage_overrun_action
        if stage_elapsed_ms is not UNSET:
            field_dict["StageElapsedMs"] = stage_elapsed_ms
        if stage_segment_started_utc is not UNSET:
            field_dict["StageSegmentStartedUtc"] = stage_segment_started_utc
        if first_response_timeouts is not UNSET:
            field_dict["FirstResponseTimeouts"] = first_response_timeouts
        if stage_reroutes is not UNSET:
            field_dict["StageReroutes"] = stage_reroutes
        if first_output_utc is not UNSET:
            field_dict["FirstOutputUtc"] = first_output_utc
        if prompt_chars is not UNSET:
            field_dict["PromptChars"] = prompt_chars
        if prompt_tokens is not UNSET:
            field_dict["PromptTokens"] = prompt_tokens
        if is_rescue is not UNSET:
            field_dict["IsRescue"] = is_rescue
        if is_evaluation is not UNSET:
            field_dict["IsEvaluation"] = is_evaluation
        if worker_envelope is not UNSET:
            field_dict["WorkerEnvelope"] = worker_envelope
        if rework_round is not UNSET:
            field_dict["ReworkRound"] = rework_round
        if rework_tiered_up is not UNSET:
            field_dict["ReworkTieredUp"] = rework_tiered_up
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if parent_mission_id is not UNSET:
            field_dict["ParentMissionId"] = parent_mission_id
        if rescue_of_mission_id is not UNSET:
            field_dict["RescueOfMissionId"] = rescue_of_mission_id
        if tier_up_count is not UNSET:
            field_dict["TierUpCount"] = tier_up_count
        if tiered_up_from_captain_id is not UNSET:
            field_dict["TieredUpFromCaptainId"] = tiered_up_from_captain_id
        if tiered_up_from_model is not UNSET:
            field_dict["TieredUpFromModel"] = tiered_up_from_model
        if tiered_up_from_login_id is not UNSET:
            field_dict["TieredUpFromLoginId"] = tiered_up_from_login_id
        if fan_out_completed_utc is not UNSET:
            field_dict["FanOutCompletedUtc"] = fan_out_completed_utc
        if architect_source_mission_id is not UNSET:
            field_dict["ArchitectSourceMissionId"] = architect_source_mission_id
        if architect_plan_index is not UNSET:
            field_dict["ArchitectPlanIndex"] = architect_plan_index
        if launch_intent_utc is not UNSET:
            field_dict["LaunchIntentUtc"] = launch_intent_utc
        if launch_job_id is not UNSET:
            field_dict["LaunchJobId"] = launch_job_id
        if notes is not UNSET:
            field_dict["Notes"] = notes
        if branch_strategy is not UNSET:
            field_dict["BranchStrategy"] = branch_strategy
        if base_branch_name is not UNSET:
            field_dict["BaseBranchName"] = base_branch_name
        if ready_utc is not UNSET:
            field_dict["ReadyUtc"] = ready_utc
        if assigned_utc is not UNSET:
            field_dict["AssignedUtc"] = assigned_utc
        if depth is not UNSET:
            field_dict["Depth"] = depth
        if owned_paths_json is not UNSET:
            field_dict["OwnedPathsJson"] = owned_paths_json
        if reads_paths_json is not UNSET:
            field_dict["ReadsPathsJson"] = reads_paths_json
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if process_id is not UNSET:
            field_dict["ProcessId"] = process_id
        if last_heartbeat_utc is not UNSET:
            field_dict["LastHeartbeatUtc"] = last_heartbeat_utc
        if stall_recovery_attempts is not UNSET:
            field_dict["StallRecoveryAttempts"] = stall_recovery_attempts
        if pr_url is not UNSET:
            field_dict["PrUrl"] = pr_url
        if commit_hash is not UNSET:
            field_dict["CommitHash"] = commit_hash
        if diff_snapshot is not UNSET:
            field_dict["DiffSnapshot"] = diff_snapshot
        if agent_output is not UNSET:
            field_dict["AgentOutput"] = agent_output
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if revision_id is not UNSET:
            field_dict["RevisionId"] = revision_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if hop is not UNSET:
            field_dict["Hop"] = hop
        if lineage_depth is not UNSET:
            field_dict["LineageDepth"] = lineage_depth
        if requested_by_employee_id is not UNSET:
            field_dict["RequestedByEmployeeId"] = requested_by_employee_id
        if allowed_captain_set_id is not UNSET:
            field_dict["AllowedCaptainSetId"] = allowed_captain_set_id
        if landing_held is not UNSET:
            field_dict["LandingHeld"] = landing_held
        if landing_released_utc is not UNSET:
            field_dict["LandingReleasedUtc"] = landing_released_utc
        if landing_released_by is not UNSET:
            field_dict["LandingReleasedBy"] = landing_released_by
        if landing_proposed_utc is not UNSET:
            field_dict["LandingProposedUtc"] = landing_proposed_utc
        if depends_on_mission_id is not UNSET:
            field_dict["DependsOnMissionId"] = depends_on_mission_id
        if failure_reason is not UNSET:
            field_dict["FailureReason"] = failure_reason
        if failure_kind is not UNSET:
            field_dict["FailureKind"] = failure_kind
        if last_black_box_entry_id is not UNSET:
            field_dict["LastBlackBoxEntryId"] = last_black_box_entry_id
        if overlap_warnings is not UNSET:
            field_dict["OverlapWarnings"] = overlap_warnings
        if brief_lint_warnings is not UNSET:
            field_dict["BriefLintWarnings"] = brief_lint_warnings
        if routing_advice is not UNSET:
            field_dict["RoutingAdvice"] = routing_advice
        if start_commit is not UNSET:
            field_dict["StartCommit"] = start_commit
        if wait_for_voyage_workers is not UNSET:
            field_dict["WaitForVoyageWorkers"] = wait_for_voyage_workers
        if requires_review is not UNSET:
            field_dict["RequiresReview"] = requires_review
        if review_deny_action is not UNSET:
            field_dict["ReviewDenyAction"] = review_deny_action
        if review_comment is not UNSET:
            field_dict["ReviewComment"] = review_comment
        if reviewed_by_user_id is not UNSET:
            field_dict["ReviewedByUserId"] = reviewed_by_user_id
        if review_requested_utc is not UNSET:
            field_dict["ReviewRequestedUtc"] = review_requested_utc
        if review_deadline_utc is not UNSET:
            field_dict["ReviewDeadlineUtc"] = review_deadline_utc
        if reviewed_utc is not UNSET:
            field_dict["ReviewedUtc"] = reviewed_utc
        if selected_playbooks is not UNSET:
            field_dict["SelectedPlaybooks"] = selected_playbooks
        if playbook_snapshots is not UNSET:
            field_dict["PlaybookSnapshots"] = playbook_snapshots
        if assignment_blocker is not UNSET:
            field_dict["AssignmentBlocker"] = assignment_blocker
        if standing is not UNSET:
            field_dict["Standing"] = standing
        if activity is not UNSET:
            field_dict["Activity"] = activity
        if waits is not UNSET:
            field_dict["Waits"] = waits
        if restored_mission_ids is not UNSET:
            field_dict["RestoredMissionIds"] = restored_mission_ids
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if started_utc is not UNSET:
            field_dict["StartedUtc"] = started_utc
        if completed_utc is not UNSET:
            field_dict["CompletedUtc"] = completed_utc
        if total_runtime_ms is not UNSET:
            field_dict["TotalRuntimeMs"] = total_runtime_ms
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.brief_lint_finding_input import BriefLintFindingInput  # noqa: PLC0415
        from ..models.captain_target_input import CaptainTargetInput  # noqa: PLC0415
        from ..models.mission_assignment_blocker_input import MissionAssignmentBlockerInput  # noqa: PLC0415
        from ..models.mission_note_input import MissionNoteInput  # noqa: PLC0415
        from ..models.mission_overlap_warning_input import MissionOverlapWarningInput  # noqa: PLC0415
        from ..models.mission_playbook_snapshot_input import MissionPlaybookSnapshotInput  # noqa: PLC0415
        from ..models.mission_standing_input import MissionStandingInput  # noqa: PLC0415
        from ..models.mission_wait_interval_input import MissionWaitIntervalInput  # noqa: PLC0415
        from ..models.routing_advice_input import RoutingAdviceInput  # noqa: PLC0415
        from ..models.runtime_activity_input import RuntimeActivityInput  # noqa: PLC0415
        from ..models.scratch_workspace_request_input import ScratchWorkspaceRequestInput  # noqa: PLC0415
        from ..models.selected_playbook_input import SelectedPlaybookInput  # noqa: PLC0415
        from ..models.worker_envelope_input import WorkerEnvelopeInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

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

        def _parse_requested_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_captain_id = _parse_requested_captain_id(d.pop("RequestedCaptainId", UNSET))

        def _parse_captain_target(data: object) -> CaptainTargetInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                captain_target_type_0 = CaptainTargetInput.from_dict(data)

                return captain_target_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetInput | None | Unset, data)

        captain_target = _parse_captain_target(d.pop("CaptainTarget", UNSET))

        def _parse_captain_target_source(data: object) -> CaptainTargetSourceEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                captain_target_source_type_0 = CaptainTargetSourceEnum(data)

                return captain_target_source_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTargetSourceEnum | None | Unset, data)

        captain_target_source = _parse_captain_target_source(d.pop("CaptainTargetSource", UNSET))

        def _parse_assigned_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        assigned_harbor_id = _parse_assigned_harbor_id(d.pop("AssignedHarborId", UNSET))

        title = d.pop("Title", UNSET)

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        _status = d.pop("Status", UNSET)
        status: MissionStatusEnum | Unset
        if isinstance(_status, Unset):
            status = UNSET
        else:
            status = MissionStatusEnum(_status)

        _mode = d.pop("Mode", UNSET)
        mode: MissionModeEnum | Unset
        if isinstance(_mode, Unset):
            mode = UNSET
        else:
            mode = MissionModeEnum(_mode)

        _workspace_kind = d.pop("WorkspaceKind", UNSET)
        workspace_kind: WorkspaceKindEnum | Unset
        if isinstance(_workspace_kind, Unset):
            workspace_kind = UNSET
        else:
            workspace_kind = WorkspaceKindEnum(_workspace_kind)

        def _parse_workspace(data: object) -> None | ScratchWorkspaceRequestInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                workspace_type_0 = ScratchWorkspaceRequestInput.from_dict(data)

                return workspace_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ScratchWorkspaceRequestInput | Unset, data)

        workspace = _parse_workspace(d.pop("Workspace", UNSET))

        priority = d.pop("Priority", UNSET)

        redispatch_attempts = d.pop("RedispatchAttempts", UNSET)

        output_repair_attempts = d.pop("OutputRepairAttempts", UNSET)

        no_op_redispatch_attempts = d.pop("NoOpRedispatchAttempts", UNSET)

        model_timeout_recoveries = d.pop("ModelTimeoutRecoveries", UNSET)

        process_exit_recoveries = d.pop("ProcessExitRecoveries", UNSET)

        admiral_restart_recoveries = d.pop("AdmiralRestartRecoveries", UNSET)

        host_lost_recoveries = d.pop("HostLostRecoveries", UNSET)

        def _parse_stage_first_response_timeout_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stage_first_response_timeout_ms = _parse_stage_first_response_timeout_ms(
            d.pop("StageFirstResponseTimeoutMs", UNSET)
        )

        def _parse_stage_budget_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stage_budget_minutes = _parse_stage_budget_minutes(d.pop("StageBudgetMinutes", UNSET))

        def _parse_stage_overrun_action(data: object) -> None | StageOverrunActionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                stage_overrun_action_type_0 = StageOverrunActionEnum(data)

                return stage_overrun_action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageOverrunActionEnum | Unset, data)

        stage_overrun_action = _parse_stage_overrun_action(d.pop("StageOverrunAction", UNSET))

        stage_elapsed_ms = d.pop("StageElapsedMs", UNSET)

        def _parse_stage_segment_started_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                stage_segment_started_utc_type_0 = datetime.datetime.fromisoformat(data)

                return stage_segment_started_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        stage_segment_started_utc = _parse_stage_segment_started_utc(d.pop("StageSegmentStartedUtc", UNSET))

        first_response_timeouts = d.pop("FirstResponseTimeouts", UNSET)

        stage_reroutes = d.pop("StageReroutes", UNSET)

        def _parse_first_output_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                first_output_utc_type_0 = datetime.datetime.fromisoformat(data)

                return first_output_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        first_output_utc = _parse_first_output_utc(d.pop("FirstOutputUtc", UNSET))

        def _parse_prompt_chars(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        prompt_chars = _parse_prompt_chars(d.pop("PromptChars", UNSET))

        def _parse_prompt_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        prompt_tokens = _parse_prompt_tokens(d.pop("PromptTokens", UNSET))

        is_rescue = d.pop("IsRescue", UNSET)

        is_evaluation = d.pop("IsEvaluation", UNSET)

        def _parse_worker_envelope(data: object) -> None | Unset | WorkerEnvelopeInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                worker_envelope_type_0 = WorkerEnvelopeInput.from_dict(data)

                return worker_envelope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WorkerEnvelopeInput, data)

        worker_envelope = _parse_worker_envelope(d.pop("WorkerEnvelope", UNSET))

        rework_round = d.pop("ReworkRound", UNSET)

        rework_tiered_up = d.pop("ReworkTieredUp", UNSET)

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        def _parse_parent_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_mission_id = _parse_parent_mission_id(d.pop("ParentMissionId", UNSET))

        def _parse_rescue_of_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rescue_of_mission_id = _parse_rescue_of_mission_id(d.pop("RescueOfMissionId", UNSET))

        tier_up_count = d.pop("TierUpCount", UNSET)

        def _parse_tiered_up_from_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tiered_up_from_captain_id = _parse_tiered_up_from_captain_id(d.pop("TieredUpFromCaptainId", UNSET))

        def _parse_tiered_up_from_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tiered_up_from_model = _parse_tiered_up_from_model(d.pop("TieredUpFromModel", UNSET))

        def _parse_tiered_up_from_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tiered_up_from_login_id = _parse_tiered_up_from_login_id(d.pop("TieredUpFromLoginId", UNSET))

        def _parse_fan_out_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                fan_out_completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return fan_out_completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        fan_out_completed_utc = _parse_fan_out_completed_utc(d.pop("FanOutCompletedUtc", UNSET))

        def _parse_architect_source_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        architect_source_mission_id = _parse_architect_source_mission_id(d.pop("ArchitectSourceMissionId", UNSET))

        def _parse_architect_plan_index(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        architect_plan_index = _parse_architect_plan_index(d.pop("ArchitectPlanIndex", UNSET))

        def _parse_launch_intent_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                launch_intent_utc_type_0 = datetime.datetime.fromisoformat(data)

                return launch_intent_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        launch_intent_utc = _parse_launch_intent_utc(d.pop("LaunchIntentUtc", UNSET))

        def _parse_launch_job_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        launch_job_id = _parse_launch_job_id(d.pop("LaunchJobId", UNSET))

        _notes = d.pop("Notes", UNSET)
        notes: list[MissionNoteInput] | Unset = UNSET
        if _notes is not UNSET:
            notes = []
            for notes_item_data in _notes:
                notes_item = MissionNoteInput.from_dict(notes_item_data)

                notes.append(notes_item)

        _branch_strategy = d.pop("BranchStrategy", UNSET)
        branch_strategy: MissionBranchStrategyEnum | Unset
        if isinstance(_branch_strategy, Unset):
            branch_strategy = UNSET
        else:
            branch_strategy = MissionBranchStrategyEnum(_branch_strategy)

        def _parse_base_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        base_branch_name = _parse_base_branch_name(d.pop("BaseBranchName", UNSET))

        def _parse_ready_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                ready_utc_type_0 = datetime.datetime.fromisoformat(data)

                return ready_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        ready_utc = _parse_ready_utc(d.pop("ReadyUtc", UNSET))

        def _parse_assigned_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                assigned_utc_type_0 = datetime.datetime.fromisoformat(data)

                return assigned_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        assigned_utc = _parse_assigned_utc(d.pop("AssignedUtc", UNSET))

        depth = d.pop("Depth", UNSET)

        def _parse_owned_paths_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owned_paths_json = _parse_owned_paths_json(d.pop("OwnedPathsJson", UNSET))

        def _parse_reads_paths_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reads_paths_json = _parse_reads_paths_json(d.pop("ReadsPathsJson", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_process_id(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        process_id = _parse_process_id(d.pop("ProcessId", UNSET))

        def _parse_last_heartbeat_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_heartbeat_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_heartbeat_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_heartbeat_utc = _parse_last_heartbeat_utc(d.pop("LastHeartbeatUtc", UNSET))

        stall_recovery_attempts = d.pop("StallRecoveryAttempts", UNSET)

        def _parse_pr_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pr_url = _parse_pr_url(d.pop("PrUrl", UNSET))

        def _parse_commit_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        commit_hash = _parse_commit_hash(d.pop("CommitHash", UNSET))

        def _parse_diff_snapshot(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        diff_snapshot = _parse_diff_snapshot(d.pop("DiffSnapshot", UNSET))

        def _parse_agent_output(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        agent_output = _parse_agent_output(d.pop("AgentOutput", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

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

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        hop = d.pop("Hop", UNSET)

        lineage_depth = d.pop("LineageDepth", UNSET)

        def _parse_requested_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        requested_by_employee_id = _parse_requested_by_employee_id(d.pop("RequestedByEmployeeId", UNSET))

        def _parse_allowed_captain_set_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        allowed_captain_set_id = _parse_allowed_captain_set_id(d.pop("AllowedCaptainSetId", UNSET))

        landing_held = d.pop("LandingHeld", UNSET)

        def _parse_landing_released_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                landing_released_utc_type_0 = datetime.datetime.fromisoformat(data)

                return landing_released_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        landing_released_utc = _parse_landing_released_utc(d.pop("LandingReleasedUtc", UNSET))

        def _parse_landing_released_by(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        landing_released_by = _parse_landing_released_by(d.pop("LandingReleasedBy", UNSET))

        def _parse_landing_proposed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                landing_proposed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return landing_proposed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        landing_proposed_utc = _parse_landing_proposed_utc(d.pop("LandingProposedUtc", UNSET))

        def _parse_depends_on_mission_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        depends_on_mission_id = _parse_depends_on_mission_id(d.pop("DependsOnMissionId", UNSET))

        def _parse_failure_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        failure_reason = _parse_failure_reason(d.pop("FailureReason", UNSET))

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

        def _parse_last_black_box_entry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_black_box_entry_id = _parse_last_black_box_entry_id(d.pop("LastBlackBoxEntryId", UNSET))

        def _parse_overlap_warnings(data: object) -> list[MissionOverlapWarningInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                overlap_warnings_type_0 = []
                _overlap_warnings_type_0 = data
                for overlap_warnings_type_0_item_data in _overlap_warnings_type_0:
                    overlap_warnings_type_0_item = MissionOverlapWarningInput.from_dict(
                        overlap_warnings_type_0_item_data
                    )

                    overlap_warnings_type_0.append(overlap_warnings_type_0_item)

                return overlap_warnings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[MissionOverlapWarningInput] | None | Unset, data)

        overlap_warnings = _parse_overlap_warnings(d.pop("OverlapWarnings", UNSET))

        def _parse_brief_lint_warnings(data: object) -> list[BriefLintFindingInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                brief_lint_warnings_type_0 = []
                _brief_lint_warnings_type_0 = data
                for brief_lint_warnings_type_0_item_data in _brief_lint_warnings_type_0:
                    brief_lint_warnings_type_0_item = BriefLintFindingInput.from_dict(
                        brief_lint_warnings_type_0_item_data
                    )

                    brief_lint_warnings_type_0.append(brief_lint_warnings_type_0_item)

                return brief_lint_warnings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[BriefLintFindingInput] | None | Unset, data)

        brief_lint_warnings = _parse_brief_lint_warnings(d.pop("BriefLintWarnings", UNSET))

        def _parse_routing_advice(data: object) -> None | RoutingAdviceInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                routing_advice_type_0 = RoutingAdviceInput.from_dict(data)

                return routing_advice_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RoutingAdviceInput | Unset, data)

        routing_advice = _parse_routing_advice(d.pop("RoutingAdvice", UNSET))

        def _parse_start_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        start_commit = _parse_start_commit(d.pop("StartCommit", UNSET))

        wait_for_voyage_workers = d.pop("WaitForVoyageWorkers", UNSET)

        requires_review = d.pop("RequiresReview", UNSET)

        _review_deny_action = d.pop("ReviewDenyAction", UNSET)
        review_deny_action: ReviewDenyActionEnum | Unset
        if isinstance(_review_deny_action, Unset):
            review_deny_action = UNSET
        else:
            review_deny_action = ReviewDenyActionEnum(_review_deny_action)

        def _parse_review_comment(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        review_comment = _parse_review_comment(d.pop("ReviewComment", UNSET))

        def _parse_reviewed_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reviewed_by_user_id = _parse_reviewed_by_user_id(d.pop("ReviewedByUserId", UNSET))

        def _parse_review_requested_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                review_requested_utc_type_0 = datetime.datetime.fromisoformat(data)

                return review_requested_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        review_requested_utc = _parse_review_requested_utc(d.pop("ReviewRequestedUtc", UNSET))

        def _parse_review_deadline_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                review_deadline_utc_type_0 = datetime.datetime.fromisoformat(data)

                return review_deadline_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        review_deadline_utc = _parse_review_deadline_utc(d.pop("ReviewDeadlineUtc", UNSET))

        def _parse_reviewed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                reviewed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return reviewed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        reviewed_utc = _parse_reviewed_utc(d.pop("ReviewedUtc", UNSET))

        _selected_playbooks = d.pop("SelectedPlaybooks", UNSET)
        selected_playbooks: list[SelectedPlaybookInput] | Unset = UNSET
        if _selected_playbooks is not UNSET:
            selected_playbooks = []
            for selected_playbooks_item_data in _selected_playbooks:
                selected_playbooks_item = SelectedPlaybookInput.from_dict(selected_playbooks_item_data)

                selected_playbooks.append(selected_playbooks_item)

        _playbook_snapshots = d.pop("PlaybookSnapshots", UNSET)
        playbook_snapshots: list[MissionPlaybookSnapshotInput] | Unset = UNSET
        if _playbook_snapshots is not UNSET:
            playbook_snapshots = []
            for playbook_snapshots_item_data in _playbook_snapshots:
                playbook_snapshots_item = MissionPlaybookSnapshotInput.from_dict(playbook_snapshots_item_data)

                playbook_snapshots.append(playbook_snapshots_item)

        def _parse_assignment_blocker(data: object) -> MissionAssignmentBlockerInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                assignment_blocker_type_0 = MissionAssignmentBlockerInput.from_dict(data)

                return assignment_blocker_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionAssignmentBlockerInput | None | Unset, data)

        assignment_blocker = _parse_assignment_blocker(d.pop("AssignmentBlocker", UNSET))

        def _parse_standing(data: object) -> MissionStandingInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                standing_type_0 = MissionStandingInput.from_dict(data)

                return standing_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(MissionStandingInput | None | Unset, data)

        standing = _parse_standing(d.pop("Standing", UNSET))

        def _parse_activity(data: object) -> None | RuntimeActivityInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                activity_type_0 = RuntimeActivityInput.from_dict(data)

                return activity_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeActivityInput | Unset, data)

        activity = _parse_activity(d.pop("Activity", UNSET))

        def _parse_waits(data: object) -> list[MissionWaitIntervalInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                waits_type_0 = []
                _waits_type_0 = data
                for waits_type_0_item_data in _waits_type_0:
                    waits_type_0_item = MissionWaitIntervalInput.from_dict(waits_type_0_item_data)

                    waits_type_0.append(waits_type_0_item)

                return waits_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[MissionWaitIntervalInput] | None | Unset, data)

        waits = _parse_waits(d.pop("Waits", UNSET))

        def _parse_restored_mission_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                restored_mission_ids_type_0 = cast(list[str], data)

                return restored_mission_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        restored_mission_ids = _parse_restored_mission_ids(d.pop("RestoredMissionIds", UNSET))

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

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

        def _parse_completed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                completed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return completed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        completed_utc = _parse_completed_utc(d.pop("CompletedUtc", UNSET))

        def _parse_total_runtime_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        total_runtime_ms = _parse_total_runtime_ms(d.pop("TotalRuntimeMs", UNSET))

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        mission_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            voyage_id=voyage_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            requested_captain_id=requested_captain_id,
            captain_target=captain_target,
            captain_target_source=captain_target_source,
            assigned_harbor_id=assigned_harbor_id,
            title=title,
            description=description,
            status=status,
            mode=mode,
            workspace_kind=workspace_kind,
            workspace=workspace,
            priority=priority,
            redispatch_attempts=redispatch_attempts,
            output_repair_attempts=output_repair_attempts,
            no_op_redispatch_attempts=no_op_redispatch_attempts,
            model_timeout_recoveries=model_timeout_recoveries,
            process_exit_recoveries=process_exit_recoveries,
            admiral_restart_recoveries=admiral_restart_recoveries,
            host_lost_recoveries=host_lost_recoveries,
            stage_first_response_timeout_ms=stage_first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            stage_overrun_action=stage_overrun_action,
            stage_elapsed_ms=stage_elapsed_ms,
            stage_segment_started_utc=stage_segment_started_utc,
            first_response_timeouts=first_response_timeouts,
            stage_reroutes=stage_reroutes,
            first_output_utc=first_output_utc,
            prompt_chars=prompt_chars,
            prompt_tokens=prompt_tokens,
            is_rescue=is_rescue,
            is_evaluation=is_evaluation,
            worker_envelope=worker_envelope,
            rework_round=rework_round,
            rework_tiered_up=rework_tiered_up,
            tier=tier,
            parent_mission_id=parent_mission_id,
            rescue_of_mission_id=rescue_of_mission_id,
            tier_up_count=tier_up_count,
            tiered_up_from_captain_id=tiered_up_from_captain_id,
            tiered_up_from_model=tiered_up_from_model,
            tiered_up_from_login_id=tiered_up_from_login_id,
            fan_out_completed_utc=fan_out_completed_utc,
            architect_source_mission_id=architect_source_mission_id,
            architect_plan_index=architect_plan_index,
            launch_intent_utc=launch_intent_utc,
            launch_job_id=launch_job_id,
            notes=notes,
            branch_strategy=branch_strategy,
            base_branch_name=base_branch_name,
            ready_utc=ready_utc,
            assigned_utc=assigned_utc,
            depth=depth,
            owned_paths_json=owned_paths_json,
            reads_paths_json=reads_paths_json,
            branch_name=branch_name,
            dock_id=dock_id,
            process_id=process_id,
            last_heartbeat_utc=last_heartbeat_utc,
            stall_recovery_attempts=stall_recovery_attempts,
            pr_url=pr_url,
            commit_hash=commit_hash,
            diff_snapshot=diff_snapshot,
            agent_output=agent_output,
            employee_name=employee_name,
            duty=duty,
            employee_id=employee_id,
            revision_id=revision_id,
            lineage_id=lineage_id,
            hop=hop,
            lineage_depth=lineage_depth,
            requested_by_employee_id=requested_by_employee_id,
            allowed_captain_set_id=allowed_captain_set_id,
            landing_held=landing_held,
            landing_released_utc=landing_released_utc,
            landing_released_by=landing_released_by,
            landing_proposed_utc=landing_proposed_utc,
            depends_on_mission_id=depends_on_mission_id,
            failure_reason=failure_reason,
            failure_kind=failure_kind,
            last_black_box_entry_id=last_black_box_entry_id,
            overlap_warnings=overlap_warnings,
            brief_lint_warnings=brief_lint_warnings,
            routing_advice=routing_advice,
            start_commit=start_commit,
            wait_for_voyage_workers=wait_for_voyage_workers,
            requires_review=requires_review,
            review_deny_action=review_deny_action,
            review_comment=review_comment,
            reviewed_by_user_id=reviewed_by_user_id,
            review_requested_utc=review_requested_utc,
            review_deadline_utc=review_deadline_utc,
            reviewed_utc=reviewed_utc,
            selected_playbooks=selected_playbooks,
            playbook_snapshots=playbook_snapshots,
            assignment_blocker=assignment_blocker,
            standing=standing,
            activity=activity,
            waits=waits,
            restored_mission_ids=restored_mission_ids,
            created_utc=created_utc,
            started_utc=started_utc,
            completed_utc=completed_utc,
            total_runtime_ms=total_runtime_ms,
            last_update_utc=last_update_utc,
        )

        mission_input.additional_properties = d
        return mission_input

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
