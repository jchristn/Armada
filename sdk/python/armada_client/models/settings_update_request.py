from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.dispatch_routing_mode_enum import DispatchRoutingModeEnum
from ..models.landing_mode_enum import LandingModeEnum
from ..models.stage_overrun_action_enum import StageOverrunActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_settings_input import BlackBoxSettingsInput
    from ..models.cli_permission_settings_input import CliPermissionSettingsInput
    from ..models.concurrency_patch import ConcurrencyPatch
    from ..models.conversation_settings_input import ConversationSettingsInput
    from ..models.executive_settings_input import ExecutiveSettingsInput
    from ..models.fleet_action_settings_input import FleetActionSettingsInput
    from ..models.push_settings_input import PushSettingsInput
    from ..models.remote_control_settings_input import RemoteControlSettingsInput
    from ..models.repository_health_settings_input import RepositoryHealthSettingsInput
    from ..models.retention_settings_input import RetentionSettingsInput
    from ..models.routing_data_settings_input import RoutingDataSettingsInput
    from ..models.runtime_login_settings_input import RuntimeLoginSettingsInput
    from ..models.storage_settings_input import StorageSettingsInput
    from ..models.usage_capture_settings_input import UsageCaptureSettingsInput
    from ..models.usage_selection_settings_input import UsageSelectionSettingsInput
    from ..models.verification_settings_input import VerificationSettingsInput
    from ..models.vessel_import_settings_input import VesselImportSettingsInput
    from ..models.weathertop_settings_input import WeathertopSettingsInput


T = TypeVar("T", bound="SettingsUpdateRequest")

_WIRE_NAMES = camel_names(
    "UsageCapture",
    "UsageSelection",
    "ExpectedUsageSelectionRevision",
    "Concurrency",
    "ExpectedConcurrencyRevision",
    "DataRetentionDays",
    "RequestHistoryRetentionDays",
    "AdmiralPort",
    "McpPort",
    "MaxCaptains",
    "HeartbeatIntervalSeconds",
    "StallThresholdMinutes",
    "StageCheckTimeoutMinutes",
    "LandingMode",
    "SelfVesselId",
    "RebuildSlotRetentionCount",
    "RequireHarborForLaunch",
    "BlockDependentsOfFailedStages",
    "OutputRepairNormalizerCaptainId",
    "RemoteControl",
    "Import",
    "FleetActions",
    "RepositoryHealth",
    "Retention",
    "Storage",
    "BlackBox",
    "Permissions",
    "Executives",
    "Conversations",
    "Push",
    "Weathertop",
    "TimeoutScaleReferenceTokensPerSecond",
    "PromptVariantCompactMaxContextTokens",
    "PromptVariantLeanMaxContextTokens",
    "MergeQueueRequeueLimit",
    "MergeQueueBatchSize",
    "MergeQueueLeaseSeconds",
    "UnclassifiedResumeLimit",
    "JudgeReworkRounds",
    "MaxTierUps",
    "MaxModelTimeoutRecoveries",
    "MaxProcessExitRecoveries",
    "MaxAdmiralRestartRecoveries",
    "MaxHostLostRecoveries",
    "FirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "StageOverrunAction",
    "DispatchRouting",
    "FirstResponseTimeoutsPerOverrun",
    "FirstResponseObservationWindow",
    "StageDurationObservationWindow",
    "ArchitectSliceCapSmall",
    "ArchitectSliceCapMedium",
    "ArchitectSliceCapLarge",
    "StageInstructionsByReference",
    "MaxParallelSlices",
    "TierUpOnOpenEndpointBreaker",
    "RoutingData",
    "Verification",
    "RuntimeLogins",
)


@_attrs_define
class SettingsUpdateRequest:
    """
    Attributes:
        usage_capture (None | Unset | UsageCaptureSettingsInput):
        usage_selection (None | Unset | UsageSelectionSettingsInput):
        expected_usage_selection_revision (int | None | Unset):
        concurrency (ConcurrencyPatch | None | Unset):
        expected_concurrency_revision (int | None | Unset):
        data_retention_days (int | None | Unset):
        request_history_retention_days (int | None | Unset):
        admiral_port (int | None | Unset):
        mcp_port (int | None | Unset):
        max_captains (int | None | Unset):
        heartbeat_interval_seconds (int | None | Unset):
        stall_threshold_minutes (int | None | Unset):
        stage_check_timeout_minutes (int | None | Unset):
        landing_mode (LandingModeEnum | None | Unset):
        self_vessel_id (None | str | Unset):
        rebuild_slot_retention_count (int | None | Unset):
        require_harbor_for_launch (bool | None | Unset):
        block_dependents_of_failed_stages (bool | None | Unset):
        output_repair_normalizer_captain_id (None | str | Unset):
        remote_control (None | RemoteControlSettingsInput | Unset):
        import_ (None | Unset | VesselImportSettingsInput):
        fleet_actions (FleetActionSettingsInput | None | Unset):
        repository_health (None | RepositoryHealthSettingsInput | Unset):
        retention (None | RetentionSettingsInput | Unset):
        storage (None | StorageSettingsInput | Unset):
        black_box (BlackBoxSettingsInput | None | Unset):
        permissions (CliPermissionSettingsInput | None | Unset):
        executives (ExecutiveSettingsInput | None | Unset):
        conversations (ConversationSettingsInput | None | Unset):
        push (None | PushSettingsInput | Unset):
        weathertop (None | Unset | WeathertopSettingsInput):
        timeout_scale_reference_tokens_per_second (int | None | Unset):
        prompt_variant_compact_max_context_tokens (int | None | Unset):
        prompt_variant_lean_max_context_tokens (int | None | Unset):
        merge_queue_requeue_limit (int | None | Unset):
        merge_queue_batch_size (int | None | Unset):
        merge_queue_lease_seconds (int | None | Unset):
        unclassified_resume_limit (int | None | Unset):
        judge_rework_rounds (int | None | Unset):
        max_tier_ups (int | None | Unset):
        max_model_timeout_recoveries (int | None | Unset):
        max_process_exit_recoveries (int | None | Unset):
        max_admiral_restart_recoveries (int | None | Unset):
        max_host_lost_recoveries (int | None | Unset):
        first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        stage_overrun_action (None | StageOverrunActionEnum | Unset):
        dispatch_routing (DispatchRoutingModeEnum | None | Unset):
        first_response_timeouts_per_overrun (int | None | Unset):
        first_response_observation_window (int | None | Unset):
        stage_duration_observation_window (int | None | Unset):
        architect_slice_cap_small (int | None | Unset):
        architect_slice_cap_medium (int | None | Unset):
        architect_slice_cap_large (int | None | Unset):
        stage_instructions_by_reference (bool | None | Unset):
        max_parallel_slices (int | None | Unset):
        tier_up_on_open_endpoint_breaker (bool | None | Unset):
        routing_data (None | RoutingDataSettingsInput | Unset):
        verification (None | Unset | VerificationSettingsInput):
        runtime_logins (None | RuntimeLoginSettingsInput | Unset):
    """

    usage_capture: None | Unset | UsageCaptureSettingsInput = UNSET
    usage_selection: None | Unset | UsageSelectionSettingsInput = UNSET
    expected_usage_selection_revision: int | None | Unset = UNSET
    concurrency: ConcurrencyPatch | None | Unset = UNSET
    expected_concurrency_revision: int | None | Unset = UNSET
    data_retention_days: int | None | Unset = UNSET
    request_history_retention_days: int | None | Unset = UNSET
    admiral_port: int | None | Unset = UNSET
    mcp_port: int | None | Unset = UNSET
    max_captains: int | None | Unset = UNSET
    heartbeat_interval_seconds: int | None | Unset = UNSET
    stall_threshold_minutes: int | None | Unset = UNSET
    stage_check_timeout_minutes: int | None | Unset = UNSET
    landing_mode: LandingModeEnum | None | Unset = UNSET
    self_vessel_id: None | str | Unset = UNSET
    rebuild_slot_retention_count: int | None | Unset = UNSET
    require_harbor_for_launch: bool | None | Unset = UNSET
    block_dependents_of_failed_stages: bool | None | Unset = UNSET
    output_repair_normalizer_captain_id: None | str | Unset = UNSET
    remote_control: None | RemoteControlSettingsInput | Unset = UNSET
    import_: None | Unset | VesselImportSettingsInput = UNSET
    fleet_actions: FleetActionSettingsInput | None | Unset = UNSET
    repository_health: None | RepositoryHealthSettingsInput | Unset = UNSET
    retention: None | RetentionSettingsInput | Unset = UNSET
    storage: None | StorageSettingsInput | Unset = UNSET
    black_box: BlackBoxSettingsInput | None | Unset = UNSET
    permissions: CliPermissionSettingsInput | None | Unset = UNSET
    executives: ExecutiveSettingsInput | None | Unset = UNSET
    conversations: ConversationSettingsInput | None | Unset = UNSET
    push: None | PushSettingsInput | Unset = UNSET
    weathertop: None | Unset | WeathertopSettingsInput = UNSET
    timeout_scale_reference_tokens_per_second: int | None | Unset = UNSET
    prompt_variant_compact_max_context_tokens: int | None | Unset = UNSET
    prompt_variant_lean_max_context_tokens: int | None | Unset = UNSET
    merge_queue_requeue_limit: int | None | Unset = UNSET
    merge_queue_batch_size: int | None | Unset = UNSET
    merge_queue_lease_seconds: int | None | Unset = UNSET
    unclassified_resume_limit: int | None | Unset = UNSET
    judge_rework_rounds: int | None | Unset = UNSET
    max_tier_ups: int | None | Unset = UNSET
    max_model_timeout_recoveries: int | None | Unset = UNSET
    max_process_exit_recoveries: int | None | Unset = UNSET
    max_admiral_restart_recoveries: int | None | Unset = UNSET
    max_host_lost_recoveries: int | None | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    stage_overrun_action: None | StageOverrunActionEnum | Unset = UNSET
    dispatch_routing: DispatchRoutingModeEnum | None | Unset = UNSET
    first_response_timeouts_per_overrun: int | None | Unset = UNSET
    first_response_observation_window: int | None | Unset = UNSET
    stage_duration_observation_window: int | None | Unset = UNSET
    architect_slice_cap_small: int | None | Unset = UNSET
    architect_slice_cap_medium: int | None | Unset = UNSET
    architect_slice_cap_large: int | None | Unset = UNSET
    stage_instructions_by_reference: bool | None | Unset = UNSET
    max_parallel_slices: int | None | Unset = UNSET
    tier_up_on_open_endpoint_breaker: bool | None | Unset = UNSET
    routing_data: None | RoutingDataSettingsInput | Unset = UNSET
    verification: None | Unset | VerificationSettingsInput = UNSET
    runtime_logins: None | RuntimeLoginSettingsInput | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.black_box_settings_input import BlackBoxSettingsInput  # noqa: PLC0415
        from ..models.cli_permission_settings_input import CliPermissionSettingsInput  # noqa: PLC0415
        from ..models.concurrency_patch import ConcurrencyPatch  # noqa: PLC0415
        from ..models.conversation_settings_input import ConversationSettingsInput  # noqa: PLC0415
        from ..models.executive_settings_input import ExecutiveSettingsInput  # noqa: PLC0415
        from ..models.fleet_action_settings_input import FleetActionSettingsInput  # noqa: PLC0415
        from ..models.push_settings_input import PushSettingsInput  # noqa: PLC0415
        from ..models.remote_control_settings_input import RemoteControlSettingsInput  # noqa: PLC0415
        from ..models.repository_health_settings_input import RepositoryHealthSettingsInput  # noqa: PLC0415
        from ..models.retention_settings_input import RetentionSettingsInput  # noqa: PLC0415
        from ..models.routing_data_settings_input import RoutingDataSettingsInput  # noqa: PLC0415
        from ..models.runtime_login_settings_input import RuntimeLoginSettingsInput  # noqa: PLC0415
        from ..models.storage_settings_input import StorageSettingsInput  # noqa: PLC0415
        from ..models.usage_capture_settings_input import UsageCaptureSettingsInput  # noqa: PLC0415
        from ..models.usage_selection_settings_input import UsageSelectionSettingsInput  # noqa: PLC0415
        from ..models.verification_settings_input import VerificationSettingsInput  # noqa: PLC0415
        from ..models.vessel_import_settings_input import VesselImportSettingsInput  # noqa: PLC0415
        from ..models.weathertop_settings_input import WeathertopSettingsInput  # noqa: PLC0415

        usage_capture: dict[str, Any] | None | Unset
        if isinstance(self.usage_capture, Unset):
            usage_capture = UNSET
        elif isinstance(self.usage_capture, UsageCaptureSettingsInput):
            usage_capture = self.usage_capture.to_dict()
        else:
            usage_capture = self.usage_capture

        usage_selection: dict[str, Any] | None | Unset
        if isinstance(self.usage_selection, Unset):
            usage_selection = UNSET
        elif isinstance(self.usage_selection, UsageSelectionSettingsInput):
            usage_selection = self.usage_selection.to_dict()
        else:
            usage_selection = self.usage_selection

        expected_usage_selection_revision: int | None | Unset
        if isinstance(self.expected_usage_selection_revision, Unset):
            expected_usage_selection_revision = UNSET
        else:
            expected_usage_selection_revision = self.expected_usage_selection_revision

        concurrency: dict[str, Any] | None | Unset
        if isinstance(self.concurrency, Unset):
            concurrency = UNSET
        elif isinstance(self.concurrency, ConcurrencyPatch):
            concurrency = self.concurrency.to_dict()
        else:
            concurrency = self.concurrency

        expected_concurrency_revision: int | None | Unset
        if isinstance(self.expected_concurrency_revision, Unset):
            expected_concurrency_revision = UNSET
        else:
            expected_concurrency_revision = self.expected_concurrency_revision

        data_retention_days: int | None | Unset
        if isinstance(self.data_retention_days, Unset):
            data_retention_days = UNSET
        else:
            data_retention_days = self.data_retention_days

        request_history_retention_days: int | None | Unset
        if isinstance(self.request_history_retention_days, Unset):
            request_history_retention_days = UNSET
        else:
            request_history_retention_days = self.request_history_retention_days

        admiral_port: int | None | Unset
        if isinstance(self.admiral_port, Unset):
            admiral_port = UNSET
        else:
            admiral_port = self.admiral_port

        mcp_port: int | None | Unset
        if isinstance(self.mcp_port, Unset):
            mcp_port = UNSET
        else:
            mcp_port = self.mcp_port

        max_captains: int | None | Unset
        if isinstance(self.max_captains, Unset):
            max_captains = UNSET
        else:
            max_captains = self.max_captains

        heartbeat_interval_seconds: int | None | Unset
        if isinstance(self.heartbeat_interval_seconds, Unset):
            heartbeat_interval_seconds = UNSET
        else:
            heartbeat_interval_seconds = self.heartbeat_interval_seconds

        stall_threshold_minutes: int | None | Unset
        if isinstance(self.stall_threshold_minutes, Unset):
            stall_threshold_minutes = UNSET
        else:
            stall_threshold_minutes = self.stall_threshold_minutes

        stage_check_timeout_minutes: int | None | Unset
        if isinstance(self.stage_check_timeout_minutes, Unset):
            stage_check_timeout_minutes = UNSET
        else:
            stage_check_timeout_minutes = self.stage_check_timeout_minutes

        landing_mode: None | str | Unset
        if isinstance(self.landing_mode, Unset):
            landing_mode = UNSET
        elif isinstance(self.landing_mode, LandingModeEnum):
            landing_mode = self.landing_mode.value
        else:
            landing_mode = self.landing_mode

        self_vessel_id: None | str | Unset
        if isinstance(self.self_vessel_id, Unset):
            self_vessel_id = UNSET
        else:
            self_vessel_id = self.self_vessel_id

        rebuild_slot_retention_count: int | None | Unset
        if isinstance(self.rebuild_slot_retention_count, Unset):
            rebuild_slot_retention_count = UNSET
        else:
            rebuild_slot_retention_count = self.rebuild_slot_retention_count

        require_harbor_for_launch: bool | None | Unset
        if isinstance(self.require_harbor_for_launch, Unset):
            require_harbor_for_launch = UNSET
        else:
            require_harbor_for_launch = self.require_harbor_for_launch

        block_dependents_of_failed_stages: bool | None | Unset
        if isinstance(self.block_dependents_of_failed_stages, Unset):
            block_dependents_of_failed_stages = UNSET
        else:
            block_dependents_of_failed_stages = self.block_dependents_of_failed_stages

        output_repair_normalizer_captain_id: None | str | Unset
        if isinstance(self.output_repair_normalizer_captain_id, Unset):
            output_repair_normalizer_captain_id = UNSET
        else:
            output_repair_normalizer_captain_id = self.output_repair_normalizer_captain_id

        remote_control: dict[str, Any] | None | Unset
        if isinstance(self.remote_control, Unset):
            remote_control = UNSET
        elif isinstance(self.remote_control, RemoteControlSettingsInput):
            remote_control = self.remote_control.to_dict()
        else:
            remote_control = self.remote_control

        import_: dict[str, Any] | None | Unset
        if isinstance(self.import_, Unset):
            import_ = UNSET
        elif isinstance(self.import_, VesselImportSettingsInput):
            import_ = self.import_.to_dict()
        else:
            import_ = self.import_

        fleet_actions: dict[str, Any] | None | Unset
        if isinstance(self.fleet_actions, Unset):
            fleet_actions = UNSET
        elif isinstance(self.fleet_actions, FleetActionSettingsInput):
            fleet_actions = self.fleet_actions.to_dict()
        else:
            fleet_actions = self.fleet_actions

        repository_health: dict[str, Any] | None | Unset
        if isinstance(self.repository_health, Unset):
            repository_health = UNSET
        elif isinstance(self.repository_health, RepositoryHealthSettingsInput):
            repository_health = self.repository_health.to_dict()
        else:
            repository_health = self.repository_health

        retention: dict[str, Any] | None | Unset
        if isinstance(self.retention, Unset):
            retention = UNSET
        elif isinstance(self.retention, RetentionSettingsInput):
            retention = self.retention.to_dict()
        else:
            retention = self.retention

        storage: dict[str, Any] | None | Unset
        if isinstance(self.storage, Unset):
            storage = UNSET
        elif isinstance(self.storage, StorageSettingsInput):
            storage = self.storage.to_dict()
        else:
            storage = self.storage

        black_box: dict[str, Any] | None | Unset
        if isinstance(self.black_box, Unset):
            black_box = UNSET
        elif isinstance(self.black_box, BlackBoxSettingsInput):
            black_box = self.black_box.to_dict()
        else:
            black_box = self.black_box

        permissions: dict[str, Any] | None | Unset
        if isinstance(self.permissions, Unset):
            permissions = UNSET
        elif isinstance(self.permissions, CliPermissionSettingsInput):
            permissions = self.permissions.to_dict()
        else:
            permissions = self.permissions

        executives: dict[str, Any] | None | Unset
        if isinstance(self.executives, Unset):
            executives = UNSET
        elif isinstance(self.executives, ExecutiveSettingsInput):
            executives = self.executives.to_dict()
        else:
            executives = self.executives

        conversations: dict[str, Any] | None | Unset
        if isinstance(self.conversations, Unset):
            conversations = UNSET
        elif isinstance(self.conversations, ConversationSettingsInput):
            conversations = self.conversations.to_dict()
        else:
            conversations = self.conversations

        push: dict[str, Any] | None | Unset
        if isinstance(self.push, Unset):
            push = UNSET
        elif isinstance(self.push, PushSettingsInput):
            push = self.push.to_dict()
        else:
            push = self.push

        weathertop: dict[str, Any] | None | Unset
        if isinstance(self.weathertop, Unset):
            weathertop = UNSET
        elif isinstance(self.weathertop, WeathertopSettingsInput):
            weathertop = self.weathertop.to_dict()
        else:
            weathertop = self.weathertop

        timeout_scale_reference_tokens_per_second: int | None | Unset
        if isinstance(self.timeout_scale_reference_tokens_per_second, Unset):
            timeout_scale_reference_tokens_per_second = UNSET
        else:
            timeout_scale_reference_tokens_per_second = self.timeout_scale_reference_tokens_per_second

        prompt_variant_compact_max_context_tokens: int | None | Unset
        if isinstance(self.prompt_variant_compact_max_context_tokens, Unset):
            prompt_variant_compact_max_context_tokens = UNSET
        else:
            prompt_variant_compact_max_context_tokens = self.prompt_variant_compact_max_context_tokens

        prompt_variant_lean_max_context_tokens: int | None | Unset
        if isinstance(self.prompt_variant_lean_max_context_tokens, Unset):
            prompt_variant_lean_max_context_tokens = UNSET
        else:
            prompt_variant_lean_max_context_tokens = self.prompt_variant_lean_max_context_tokens

        merge_queue_requeue_limit: int | None | Unset
        if isinstance(self.merge_queue_requeue_limit, Unset):
            merge_queue_requeue_limit = UNSET
        else:
            merge_queue_requeue_limit = self.merge_queue_requeue_limit

        merge_queue_batch_size: int | None | Unset
        if isinstance(self.merge_queue_batch_size, Unset):
            merge_queue_batch_size = UNSET
        else:
            merge_queue_batch_size = self.merge_queue_batch_size

        merge_queue_lease_seconds: int | None | Unset
        if isinstance(self.merge_queue_lease_seconds, Unset):
            merge_queue_lease_seconds = UNSET
        else:
            merge_queue_lease_seconds = self.merge_queue_lease_seconds

        unclassified_resume_limit: int | None | Unset
        if isinstance(self.unclassified_resume_limit, Unset):
            unclassified_resume_limit = UNSET
        else:
            unclassified_resume_limit = self.unclassified_resume_limit

        judge_rework_rounds: int | None | Unset
        if isinstance(self.judge_rework_rounds, Unset):
            judge_rework_rounds = UNSET
        else:
            judge_rework_rounds = self.judge_rework_rounds

        max_tier_ups: int | None | Unset
        if isinstance(self.max_tier_ups, Unset):
            max_tier_ups = UNSET
        else:
            max_tier_ups = self.max_tier_ups

        max_model_timeout_recoveries: int | None | Unset
        if isinstance(self.max_model_timeout_recoveries, Unset):
            max_model_timeout_recoveries = UNSET
        else:
            max_model_timeout_recoveries = self.max_model_timeout_recoveries

        max_process_exit_recoveries: int | None | Unset
        if isinstance(self.max_process_exit_recoveries, Unset):
            max_process_exit_recoveries = UNSET
        else:
            max_process_exit_recoveries = self.max_process_exit_recoveries

        max_admiral_restart_recoveries: int | None | Unset
        if isinstance(self.max_admiral_restart_recoveries, Unset):
            max_admiral_restart_recoveries = UNSET
        else:
            max_admiral_restart_recoveries = self.max_admiral_restart_recoveries

        max_host_lost_recoveries: int | None | Unset
        if isinstance(self.max_host_lost_recoveries, Unset):
            max_host_lost_recoveries = UNSET
        else:
            max_host_lost_recoveries = self.max_host_lost_recoveries

        first_response_timeout_ms: int | None | Unset
        if isinstance(self.first_response_timeout_ms, Unset):
            first_response_timeout_ms = UNSET
        else:
            first_response_timeout_ms = self.first_response_timeout_ms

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

        dispatch_routing: None | str | Unset
        if isinstance(self.dispatch_routing, Unset):
            dispatch_routing = UNSET
        elif isinstance(self.dispatch_routing, DispatchRoutingModeEnum):
            dispatch_routing = self.dispatch_routing.value
        else:
            dispatch_routing = self.dispatch_routing

        first_response_timeouts_per_overrun: int | None | Unset
        if isinstance(self.first_response_timeouts_per_overrun, Unset):
            first_response_timeouts_per_overrun = UNSET
        else:
            first_response_timeouts_per_overrun = self.first_response_timeouts_per_overrun

        first_response_observation_window: int | None | Unset
        if isinstance(self.first_response_observation_window, Unset):
            first_response_observation_window = UNSET
        else:
            first_response_observation_window = self.first_response_observation_window

        stage_duration_observation_window: int | None | Unset
        if isinstance(self.stage_duration_observation_window, Unset):
            stage_duration_observation_window = UNSET
        else:
            stage_duration_observation_window = self.stage_duration_observation_window

        architect_slice_cap_small: int | None | Unset
        if isinstance(self.architect_slice_cap_small, Unset):
            architect_slice_cap_small = UNSET
        else:
            architect_slice_cap_small = self.architect_slice_cap_small

        architect_slice_cap_medium: int | None | Unset
        if isinstance(self.architect_slice_cap_medium, Unset):
            architect_slice_cap_medium = UNSET
        else:
            architect_slice_cap_medium = self.architect_slice_cap_medium

        architect_slice_cap_large: int | None | Unset
        if isinstance(self.architect_slice_cap_large, Unset):
            architect_slice_cap_large = UNSET
        else:
            architect_slice_cap_large = self.architect_slice_cap_large

        stage_instructions_by_reference: bool | None | Unset
        if isinstance(self.stage_instructions_by_reference, Unset):
            stage_instructions_by_reference = UNSET
        else:
            stage_instructions_by_reference = self.stage_instructions_by_reference

        max_parallel_slices: int | None | Unset
        if isinstance(self.max_parallel_slices, Unset):
            max_parallel_slices = UNSET
        else:
            max_parallel_slices = self.max_parallel_slices

        tier_up_on_open_endpoint_breaker: bool | None | Unset
        if isinstance(self.tier_up_on_open_endpoint_breaker, Unset):
            tier_up_on_open_endpoint_breaker = UNSET
        else:
            tier_up_on_open_endpoint_breaker = self.tier_up_on_open_endpoint_breaker

        routing_data: dict[str, Any] | None | Unset
        if isinstance(self.routing_data, Unset):
            routing_data = UNSET
        elif isinstance(self.routing_data, RoutingDataSettingsInput):
            routing_data = self.routing_data.to_dict()
        else:
            routing_data = self.routing_data

        verification: dict[str, Any] | None | Unset
        if isinstance(self.verification, Unset):
            verification = UNSET
        elif isinstance(self.verification, VerificationSettingsInput):
            verification = self.verification.to_dict()
        else:
            verification = self.verification

        runtime_logins: dict[str, Any] | None | Unset
        if isinstance(self.runtime_logins, Unset):
            runtime_logins = UNSET
        elif isinstance(self.runtime_logins, RuntimeLoginSettingsInput):
            runtime_logins = self.runtime_logins.to_dict()
        else:
            runtime_logins = self.runtime_logins

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if usage_capture is not UNSET:
            field_dict["UsageCapture"] = usage_capture
        if usage_selection is not UNSET:
            field_dict["UsageSelection"] = usage_selection
        if expected_usage_selection_revision is not UNSET:
            field_dict["ExpectedUsageSelectionRevision"] = expected_usage_selection_revision
        if concurrency is not UNSET:
            field_dict["Concurrency"] = concurrency
        if expected_concurrency_revision is not UNSET:
            field_dict["ExpectedConcurrencyRevision"] = expected_concurrency_revision
        if data_retention_days is not UNSET:
            field_dict["DataRetentionDays"] = data_retention_days
        if request_history_retention_days is not UNSET:
            field_dict["RequestHistoryRetentionDays"] = request_history_retention_days
        if admiral_port is not UNSET:
            field_dict["AdmiralPort"] = admiral_port
        if mcp_port is not UNSET:
            field_dict["McpPort"] = mcp_port
        if max_captains is not UNSET:
            field_dict["MaxCaptains"] = max_captains
        if heartbeat_interval_seconds is not UNSET:
            field_dict["HeartbeatIntervalSeconds"] = heartbeat_interval_seconds
        if stall_threshold_minutes is not UNSET:
            field_dict["StallThresholdMinutes"] = stall_threshold_minutes
        if stage_check_timeout_minutes is not UNSET:
            field_dict["StageCheckTimeoutMinutes"] = stage_check_timeout_minutes
        if landing_mode is not UNSET:
            field_dict["LandingMode"] = landing_mode
        if self_vessel_id is not UNSET:
            field_dict["SelfVesselId"] = self_vessel_id
        if rebuild_slot_retention_count is not UNSET:
            field_dict["RebuildSlotRetentionCount"] = rebuild_slot_retention_count
        if require_harbor_for_launch is not UNSET:
            field_dict["RequireHarborForLaunch"] = require_harbor_for_launch
        if block_dependents_of_failed_stages is not UNSET:
            field_dict["BlockDependentsOfFailedStages"] = block_dependents_of_failed_stages
        if output_repair_normalizer_captain_id is not UNSET:
            field_dict["OutputRepairNormalizerCaptainId"] = output_repair_normalizer_captain_id
        if remote_control is not UNSET:
            field_dict["RemoteControl"] = remote_control
        if import_ is not UNSET:
            field_dict["Import"] = import_
        if fleet_actions is not UNSET:
            field_dict["FleetActions"] = fleet_actions
        if repository_health is not UNSET:
            field_dict["RepositoryHealth"] = repository_health
        if retention is not UNSET:
            field_dict["Retention"] = retention
        if storage is not UNSET:
            field_dict["Storage"] = storage
        if black_box is not UNSET:
            field_dict["BlackBox"] = black_box
        if permissions is not UNSET:
            field_dict["Permissions"] = permissions
        if executives is not UNSET:
            field_dict["Executives"] = executives
        if conversations is not UNSET:
            field_dict["Conversations"] = conversations
        if push is not UNSET:
            field_dict["Push"] = push
        if weathertop is not UNSET:
            field_dict["Weathertop"] = weathertop
        if timeout_scale_reference_tokens_per_second is not UNSET:
            field_dict["TimeoutScaleReferenceTokensPerSecond"] = timeout_scale_reference_tokens_per_second
        if prompt_variant_compact_max_context_tokens is not UNSET:
            field_dict["PromptVariantCompactMaxContextTokens"] = prompt_variant_compact_max_context_tokens
        if prompt_variant_lean_max_context_tokens is not UNSET:
            field_dict["PromptVariantLeanMaxContextTokens"] = prompt_variant_lean_max_context_tokens
        if merge_queue_requeue_limit is not UNSET:
            field_dict["MergeQueueRequeueLimit"] = merge_queue_requeue_limit
        if merge_queue_batch_size is not UNSET:
            field_dict["MergeQueueBatchSize"] = merge_queue_batch_size
        if merge_queue_lease_seconds is not UNSET:
            field_dict["MergeQueueLeaseSeconds"] = merge_queue_lease_seconds
        if unclassified_resume_limit is not UNSET:
            field_dict["UnclassifiedResumeLimit"] = unclassified_resume_limit
        if judge_rework_rounds is not UNSET:
            field_dict["JudgeReworkRounds"] = judge_rework_rounds
        if max_tier_ups is not UNSET:
            field_dict["MaxTierUps"] = max_tier_ups
        if max_model_timeout_recoveries is not UNSET:
            field_dict["MaxModelTimeoutRecoveries"] = max_model_timeout_recoveries
        if max_process_exit_recoveries is not UNSET:
            field_dict["MaxProcessExitRecoveries"] = max_process_exit_recoveries
        if max_admiral_restart_recoveries is not UNSET:
            field_dict["MaxAdmiralRestartRecoveries"] = max_admiral_restart_recoveries
        if max_host_lost_recoveries is not UNSET:
            field_dict["MaxHostLostRecoveries"] = max_host_lost_recoveries
        if first_response_timeout_ms is not UNSET:
            field_dict["FirstResponseTimeoutMs"] = first_response_timeout_ms
        if stage_budget_minutes is not UNSET:
            field_dict["StageBudgetMinutes"] = stage_budget_minutes
        if stage_overrun_action is not UNSET:
            field_dict["StageOverrunAction"] = stage_overrun_action
        if dispatch_routing is not UNSET:
            field_dict["DispatchRouting"] = dispatch_routing
        if first_response_timeouts_per_overrun is not UNSET:
            field_dict["FirstResponseTimeoutsPerOverrun"] = first_response_timeouts_per_overrun
        if first_response_observation_window is not UNSET:
            field_dict["FirstResponseObservationWindow"] = first_response_observation_window
        if stage_duration_observation_window is not UNSET:
            field_dict["StageDurationObservationWindow"] = stage_duration_observation_window
        if architect_slice_cap_small is not UNSET:
            field_dict["ArchitectSliceCapSmall"] = architect_slice_cap_small
        if architect_slice_cap_medium is not UNSET:
            field_dict["ArchitectSliceCapMedium"] = architect_slice_cap_medium
        if architect_slice_cap_large is not UNSET:
            field_dict["ArchitectSliceCapLarge"] = architect_slice_cap_large
        if stage_instructions_by_reference is not UNSET:
            field_dict["StageInstructionsByReference"] = stage_instructions_by_reference
        if max_parallel_slices is not UNSET:
            field_dict["MaxParallelSlices"] = max_parallel_slices
        if tier_up_on_open_endpoint_breaker is not UNSET:
            field_dict["TierUpOnOpenEndpointBreaker"] = tier_up_on_open_endpoint_breaker
        if routing_data is not UNSET:
            field_dict["RoutingData"] = routing_data
        if verification is not UNSET:
            field_dict["Verification"] = verification
        if runtime_logins is not UNSET:
            field_dict["RuntimeLogins"] = runtime_logins

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_settings_input import BlackBoxSettingsInput  # noqa: PLC0415
        from ..models.cli_permission_settings_input import CliPermissionSettingsInput  # noqa: PLC0415
        from ..models.concurrency_patch import ConcurrencyPatch  # noqa: PLC0415
        from ..models.conversation_settings_input import ConversationSettingsInput  # noqa: PLC0415
        from ..models.executive_settings_input import ExecutiveSettingsInput  # noqa: PLC0415
        from ..models.fleet_action_settings_input import FleetActionSettingsInput  # noqa: PLC0415
        from ..models.push_settings_input import PushSettingsInput  # noqa: PLC0415
        from ..models.remote_control_settings_input import RemoteControlSettingsInput  # noqa: PLC0415
        from ..models.repository_health_settings_input import RepositoryHealthSettingsInput  # noqa: PLC0415
        from ..models.retention_settings_input import RetentionSettingsInput  # noqa: PLC0415
        from ..models.routing_data_settings_input import RoutingDataSettingsInput  # noqa: PLC0415
        from ..models.runtime_login_settings_input import RuntimeLoginSettingsInput  # noqa: PLC0415
        from ..models.storage_settings_input import StorageSettingsInput  # noqa: PLC0415
        from ..models.usage_capture_settings_input import UsageCaptureSettingsInput  # noqa: PLC0415
        from ..models.usage_selection_settings_input import UsageSelectionSettingsInput  # noqa: PLC0415
        from ..models.verification_settings_input import VerificationSettingsInput  # noqa: PLC0415
        from ..models.vessel_import_settings_input import VesselImportSettingsInput  # noqa: PLC0415
        from ..models.weathertop_settings_input import WeathertopSettingsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_usage_capture(data: object) -> None | Unset | UsageCaptureSettingsInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                usage_capture_type_0 = UsageCaptureSettingsInput.from_dict(data)

                return usage_capture_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageCaptureSettingsInput, data)

        usage_capture = _parse_usage_capture(d.pop("UsageCapture", UNSET))

        def _parse_usage_selection(data: object) -> None | Unset | UsageSelectionSettingsInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                usage_selection_type_0 = UsageSelectionSettingsInput.from_dict(data)

                return usage_selection_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | UsageSelectionSettingsInput, data)

        usage_selection = _parse_usage_selection(d.pop("UsageSelection", UNSET))

        def _parse_expected_usage_selection_revision(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        expected_usage_selection_revision = _parse_expected_usage_selection_revision(
            d.pop("ExpectedUsageSelectionRevision", UNSET)
        )

        def _parse_concurrency(data: object) -> ConcurrencyPatch | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                concurrency_type_0 = ConcurrencyPatch.from_dict(data)

                return concurrency_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConcurrencyPatch | None | Unset, data)

        concurrency = _parse_concurrency(d.pop("Concurrency", UNSET))

        def _parse_expected_concurrency_revision(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        expected_concurrency_revision = _parse_expected_concurrency_revision(
            d.pop("ExpectedConcurrencyRevision", UNSET)
        )

        def _parse_data_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        data_retention_days = _parse_data_retention_days(d.pop("DataRetentionDays", UNSET))

        def _parse_request_history_retention_days(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        request_history_retention_days = _parse_request_history_retention_days(
            d.pop("RequestHistoryRetentionDays", UNSET)
        )

        def _parse_admiral_port(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        admiral_port = _parse_admiral_port(d.pop("AdmiralPort", UNSET))

        def _parse_mcp_port(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        mcp_port = _parse_mcp_port(d.pop("McpPort", UNSET))

        def _parse_max_captains(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_captains = _parse_max_captains(d.pop("MaxCaptains", UNSET))

        def _parse_heartbeat_interval_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        heartbeat_interval_seconds = _parse_heartbeat_interval_seconds(d.pop("HeartbeatIntervalSeconds", UNSET))

        def _parse_stall_threshold_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stall_threshold_minutes = _parse_stall_threshold_minutes(d.pop("StallThresholdMinutes", UNSET))

        def _parse_stage_check_timeout_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stage_check_timeout_minutes = _parse_stage_check_timeout_minutes(d.pop("StageCheckTimeoutMinutes", UNSET))

        def _parse_landing_mode(data: object) -> LandingModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                landing_mode_type_0 = LandingModeEnum(data)

                return landing_mode_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(LandingModeEnum | None | Unset, data)

        landing_mode = _parse_landing_mode(d.pop("LandingMode", UNSET))

        def _parse_self_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        self_vessel_id = _parse_self_vessel_id(d.pop("SelfVesselId", UNSET))

        def _parse_rebuild_slot_retention_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        rebuild_slot_retention_count = _parse_rebuild_slot_retention_count(d.pop("RebuildSlotRetentionCount", UNSET))

        def _parse_require_harbor_for_launch(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        require_harbor_for_launch = _parse_require_harbor_for_launch(d.pop("RequireHarborForLaunch", UNSET))

        def _parse_block_dependents_of_failed_stages(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        block_dependents_of_failed_stages = _parse_block_dependents_of_failed_stages(
            d.pop("BlockDependentsOfFailedStages", UNSET)
        )

        def _parse_output_repair_normalizer_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output_repair_normalizer_captain_id = _parse_output_repair_normalizer_captain_id(
            d.pop("OutputRepairNormalizerCaptainId", UNSET)
        )

        def _parse_remote_control(data: object) -> None | RemoteControlSettingsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                remote_control_type_0 = RemoteControlSettingsInput.from_dict(data)

                return remote_control_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RemoteControlSettingsInput | Unset, data)

        remote_control = _parse_remote_control(d.pop("RemoteControl", UNSET))

        def _parse_import_(data: object) -> None | Unset | VesselImportSettingsInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                import_type_0 = VesselImportSettingsInput.from_dict(data)

                return import_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VesselImportSettingsInput, data)

        import_ = _parse_import_(d.pop("Import", UNSET))

        def _parse_fleet_actions(data: object) -> FleetActionSettingsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                fleet_actions_type_0 = FleetActionSettingsInput.from_dict(data)

                return fleet_actions_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(FleetActionSettingsInput | None | Unset, data)

        fleet_actions = _parse_fleet_actions(d.pop("FleetActions", UNSET))

        def _parse_repository_health(data: object) -> None | RepositoryHealthSettingsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                repository_health_type_0 = RepositoryHealthSettingsInput.from_dict(data)

                return repository_health_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RepositoryHealthSettingsInput | Unset, data)

        repository_health = _parse_repository_health(d.pop("RepositoryHealth", UNSET))

        def _parse_retention(data: object) -> None | RetentionSettingsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                retention_type_0 = RetentionSettingsInput.from_dict(data)

                return retention_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RetentionSettingsInput | Unset, data)

        retention = _parse_retention(d.pop("Retention", UNSET))

        def _parse_storage(data: object) -> None | StorageSettingsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                storage_type_0 = StorageSettingsInput.from_dict(data)

                return storage_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StorageSettingsInput | Unset, data)

        storage = _parse_storage(d.pop("Storage", UNSET))

        def _parse_black_box(data: object) -> BlackBoxSettingsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                black_box_type_0 = BlackBoxSettingsInput.from_dict(data)

                return black_box_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(BlackBoxSettingsInput | None | Unset, data)

        black_box = _parse_black_box(d.pop("BlackBox", UNSET))

        def _parse_permissions(data: object) -> CliPermissionSettingsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                permissions_type_0 = CliPermissionSettingsInput.from_dict(data)

                return permissions_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionSettingsInput | None | Unset, data)

        permissions = _parse_permissions(d.pop("Permissions", UNSET))

        def _parse_executives(data: object) -> ExecutiveSettingsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                executives_type_0 = ExecutiveSettingsInput.from_dict(data)

                return executives_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ExecutiveSettingsInput | None | Unset, data)

        executives = _parse_executives(d.pop("Executives", UNSET))

        def _parse_conversations(data: object) -> ConversationSettingsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                conversations_type_0 = ConversationSettingsInput.from_dict(data)

                return conversations_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ConversationSettingsInput | None | Unset, data)

        conversations = _parse_conversations(d.pop("Conversations", UNSET))

        def _parse_push(data: object) -> None | PushSettingsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                push_type_0 = PushSettingsInput.from_dict(data)

                return push_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | PushSettingsInput | Unset, data)

        push = _parse_push(d.pop("Push", UNSET))

        def _parse_weathertop(data: object) -> None | Unset | WeathertopSettingsInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                weathertop_type_0 = WeathertopSettingsInput.from_dict(data)

                return weathertop_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | WeathertopSettingsInput, data)

        weathertop = _parse_weathertop(d.pop("Weathertop", UNSET))

        def _parse_timeout_scale_reference_tokens_per_second(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        timeout_scale_reference_tokens_per_second = _parse_timeout_scale_reference_tokens_per_second(
            d.pop("TimeoutScaleReferenceTokensPerSecond", UNSET)
        )

        def _parse_prompt_variant_compact_max_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        prompt_variant_compact_max_context_tokens = _parse_prompt_variant_compact_max_context_tokens(
            d.pop("PromptVariantCompactMaxContextTokens", UNSET)
        )

        def _parse_prompt_variant_lean_max_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        prompt_variant_lean_max_context_tokens = _parse_prompt_variant_lean_max_context_tokens(
            d.pop("PromptVariantLeanMaxContextTokens", UNSET)
        )

        def _parse_merge_queue_requeue_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        merge_queue_requeue_limit = _parse_merge_queue_requeue_limit(d.pop("MergeQueueRequeueLimit", UNSET))

        def _parse_merge_queue_batch_size(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        merge_queue_batch_size = _parse_merge_queue_batch_size(d.pop("MergeQueueBatchSize", UNSET))

        def _parse_merge_queue_lease_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        merge_queue_lease_seconds = _parse_merge_queue_lease_seconds(d.pop("MergeQueueLeaseSeconds", UNSET))

        def _parse_unclassified_resume_limit(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        unclassified_resume_limit = _parse_unclassified_resume_limit(d.pop("UnclassifiedResumeLimit", UNSET))

        def _parse_judge_rework_rounds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        judge_rework_rounds = _parse_judge_rework_rounds(d.pop("JudgeReworkRounds", UNSET))

        def _parse_max_tier_ups(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_tier_ups = _parse_max_tier_ups(d.pop("MaxTierUps", UNSET))

        def _parse_max_model_timeout_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_model_timeout_recoveries = _parse_max_model_timeout_recoveries(d.pop("MaxModelTimeoutRecoveries", UNSET))

        def _parse_max_process_exit_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_process_exit_recoveries = _parse_max_process_exit_recoveries(d.pop("MaxProcessExitRecoveries", UNSET))

        def _parse_max_admiral_restart_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_admiral_restart_recoveries = _parse_max_admiral_restart_recoveries(
            d.pop("MaxAdmiralRestartRecoveries", UNSET)
        )

        def _parse_max_host_lost_recoveries(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_host_lost_recoveries = _parse_max_host_lost_recoveries(d.pop("MaxHostLostRecoveries", UNSET))

        def _parse_first_response_timeout_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_response_timeout_ms = _parse_first_response_timeout_ms(d.pop("FirstResponseTimeoutMs", UNSET))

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

        def _parse_dispatch_routing(data: object) -> DispatchRoutingModeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                dispatch_routing_type_0 = DispatchRoutingModeEnum(data)

                return dispatch_routing_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DispatchRoutingModeEnum | None | Unset, data)

        dispatch_routing = _parse_dispatch_routing(d.pop("DispatchRouting", UNSET))

        def _parse_first_response_timeouts_per_overrun(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_response_timeouts_per_overrun = _parse_first_response_timeouts_per_overrun(
            d.pop("FirstResponseTimeoutsPerOverrun", UNSET)
        )

        def _parse_first_response_observation_window(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_response_observation_window = _parse_first_response_observation_window(
            d.pop("FirstResponseObservationWindow", UNSET)
        )

        def _parse_stage_duration_observation_window(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stage_duration_observation_window = _parse_stage_duration_observation_window(
            d.pop("StageDurationObservationWindow", UNSET)
        )

        def _parse_architect_slice_cap_small(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        architect_slice_cap_small = _parse_architect_slice_cap_small(d.pop("ArchitectSliceCapSmall", UNSET))

        def _parse_architect_slice_cap_medium(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        architect_slice_cap_medium = _parse_architect_slice_cap_medium(d.pop("ArchitectSliceCapMedium", UNSET))

        def _parse_architect_slice_cap_large(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        architect_slice_cap_large = _parse_architect_slice_cap_large(d.pop("ArchitectSliceCapLarge", UNSET))

        def _parse_stage_instructions_by_reference(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        stage_instructions_by_reference = _parse_stage_instructions_by_reference(
            d.pop("StageInstructionsByReference", UNSET)
        )

        def _parse_max_parallel_slices(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_parallel_slices = _parse_max_parallel_slices(d.pop("MaxParallelSlices", UNSET))

        def _parse_tier_up_on_open_endpoint_breaker(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        tier_up_on_open_endpoint_breaker = _parse_tier_up_on_open_endpoint_breaker(
            d.pop("TierUpOnOpenEndpointBreaker", UNSET)
        )

        def _parse_routing_data(data: object) -> None | RoutingDataSettingsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                routing_data_type_0 = RoutingDataSettingsInput.from_dict(data)

                return routing_data_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RoutingDataSettingsInput | Unset, data)

        routing_data = _parse_routing_data(d.pop("RoutingData", UNSET))

        def _parse_verification(data: object) -> None | Unset | VerificationSettingsInput:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                verification_type_0 = VerificationSettingsInput.from_dict(data)

                return verification_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | VerificationSettingsInput, data)

        verification = _parse_verification(d.pop("Verification", UNSET))

        def _parse_runtime_logins(data: object) -> None | RuntimeLoginSettingsInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                runtime_logins_type_0 = RuntimeLoginSettingsInput.from_dict(data)

                return runtime_logins_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginSettingsInput | Unset, data)

        runtime_logins = _parse_runtime_logins(d.pop("RuntimeLogins", UNSET))

        settings_update_request = cls(
            usage_capture=usage_capture,
            usage_selection=usage_selection,
            expected_usage_selection_revision=expected_usage_selection_revision,
            concurrency=concurrency,
            expected_concurrency_revision=expected_concurrency_revision,
            data_retention_days=data_retention_days,
            request_history_retention_days=request_history_retention_days,
            admiral_port=admiral_port,
            mcp_port=mcp_port,
            max_captains=max_captains,
            heartbeat_interval_seconds=heartbeat_interval_seconds,
            stall_threshold_minutes=stall_threshold_minutes,
            stage_check_timeout_minutes=stage_check_timeout_minutes,
            landing_mode=landing_mode,
            self_vessel_id=self_vessel_id,
            rebuild_slot_retention_count=rebuild_slot_retention_count,
            require_harbor_for_launch=require_harbor_for_launch,
            block_dependents_of_failed_stages=block_dependents_of_failed_stages,
            output_repair_normalizer_captain_id=output_repair_normalizer_captain_id,
            remote_control=remote_control,
            import_=import_,
            fleet_actions=fleet_actions,
            repository_health=repository_health,
            retention=retention,
            storage=storage,
            black_box=black_box,
            permissions=permissions,
            executives=executives,
            conversations=conversations,
            push=push,
            weathertop=weathertop,
            timeout_scale_reference_tokens_per_second=timeout_scale_reference_tokens_per_second,
            prompt_variant_compact_max_context_tokens=prompt_variant_compact_max_context_tokens,
            prompt_variant_lean_max_context_tokens=prompt_variant_lean_max_context_tokens,
            merge_queue_requeue_limit=merge_queue_requeue_limit,
            merge_queue_batch_size=merge_queue_batch_size,
            merge_queue_lease_seconds=merge_queue_lease_seconds,
            unclassified_resume_limit=unclassified_resume_limit,
            judge_rework_rounds=judge_rework_rounds,
            max_tier_ups=max_tier_ups,
            max_model_timeout_recoveries=max_model_timeout_recoveries,
            max_process_exit_recoveries=max_process_exit_recoveries,
            max_admiral_restart_recoveries=max_admiral_restart_recoveries,
            max_host_lost_recoveries=max_host_lost_recoveries,
            first_response_timeout_ms=first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            stage_overrun_action=stage_overrun_action,
            dispatch_routing=dispatch_routing,
            first_response_timeouts_per_overrun=first_response_timeouts_per_overrun,
            first_response_observation_window=first_response_observation_window,
            stage_duration_observation_window=stage_duration_observation_window,
            architect_slice_cap_small=architect_slice_cap_small,
            architect_slice_cap_medium=architect_slice_cap_medium,
            architect_slice_cap_large=architect_slice_cap_large,
            stage_instructions_by_reference=stage_instructions_by_reference,
            max_parallel_slices=max_parallel_slices,
            tier_up_on_open_endpoint_breaker=tier_up_on_open_endpoint_breaker,
            routing_data=routing_data,
            verification=verification,
            runtime_logins=runtime_logins,
        )

        settings_update_request.additional_properties = d
        return settings_update_request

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
