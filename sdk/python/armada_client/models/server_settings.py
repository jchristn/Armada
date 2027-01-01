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
    from ..models.a2a_settings import A2ASettings
    from ..models.black_box_settings import BlackBoxSettings
    from ..models.cli_permission_settings import CliPermissionSettings
    from ..models.concurrency_settings import ConcurrencySettings
    from ..models.conversation_settings import ConversationSettings
    from ..models.executive_settings import ExecutiveSettings
    from ..models.fleet_action_settings import FleetActionSettings
    from ..models.push_settings import PushSettings
    from ..models.remote_control_settings import RemoteControlSettings
    from ..models.repository_health_settings import RepositoryHealthSettings
    from ..models.retention_settings import RetentionSettings
    from ..models.routing_data_settings import RoutingDataSettings
    from ..models.runtime_login_settings import RuntimeLoginSettings
    from ..models.storage_settings import StorageSettings
    from ..models.usage_capture_settings import UsageCaptureSettings
    from ..models.usage_selection_capabilities import UsageSelectionCapabilities
    from ..models.usage_selection_settings import UsageSelectionSettings
    from ..models.verification_settings import VerificationSettings
    from ..models.vessel_import_settings import VesselImportSettings
    from ..models.weathertop_settings import WeathertopSettings


T = TypeVar("T", bound="ServerSettings")

_WIRE_NAMES = camel_names(
    "DataRetentionDays",
    "RequestHistoryRetentionDays",
    "UsageCapture",
    "UsageSelection",
    "UsageSelectionRevision",
    "UsageSelectionCapabilities",
    "Concurrency",
    "ConcurrencyRevision",
    "AdmiralPort",
    "McpPort",
    "MaxCaptains",
    "HeartbeatIntervalSeconds",
    "StallThresholdMinutes",
    "StageCheckTimeoutMinutes",
    "IdleCaptainTimeoutSeconds",
    "LandingMode",
    "DataDirectory",
    "DatabasePath",
    "LogDirectory",
    "DocksDirectory",
    "ReposDirectory",
    "RebuildSlotRetentionCount",
    "RequireHarborForLaunch",
    "BlockDependentsOfFailedStages",
    "OutputRepairNormalizerCaptainId",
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
    "A2A",
    "SelfVesselId",
    "FirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "ExecutiveCaptainsWarning",
)


@_attrs_define
class ServerSettings:
    """
    Attributes:
        data_retention_days (int):
        request_history_retention_days (int):
        usage_capture (UsageCaptureSettings):
        usage_selection (UsageSelectionSettings):
        usage_selection_revision (int):
        usage_selection_capabilities (UsageSelectionCapabilities):
        concurrency (ConcurrencySettings):
        concurrency_revision (int):
        admiral_port (int):
        mcp_port (int):
        max_captains (int):
        heartbeat_interval_seconds (int):
        stall_threshold_minutes (int):
        stage_check_timeout_minutes (int):
        idle_captain_timeout_seconds (int):
        landing_mode (LandingModeEnum):
        data_directory (str):
        database_path (str):
        log_directory (str):
        docks_directory (str):
        repos_directory (str):
        rebuild_slot_retention_count (int):
        require_harbor_for_launch (bool):
        block_dependents_of_failed_stages (bool):
        output_repair_normalizer_captain_id (str):
        timeout_scale_reference_tokens_per_second (int):
        prompt_variant_compact_max_context_tokens (int):
        prompt_variant_lean_max_context_tokens (int):
        merge_queue_requeue_limit (int):
        merge_queue_batch_size (int):
        merge_queue_lease_seconds (int):
        unclassified_resume_limit (int):
        judge_rework_rounds (int):
        max_tier_ups (int):
        max_model_timeout_recoveries (int):
        max_process_exit_recoveries (int):
        max_admiral_restart_recoveries (int):
        max_host_lost_recoveries (int):
        stage_overrun_action (StageOverrunActionEnum):
        dispatch_routing (DispatchRoutingModeEnum):
        first_response_timeouts_per_overrun (int):
        first_response_observation_window (int):
        stage_duration_observation_window (int):
        architect_slice_cap_small (int):
        architect_slice_cap_medium (int):
        architect_slice_cap_large (int):
        stage_instructions_by_reference (bool):
        max_parallel_slices (int):
        tier_up_on_open_endpoint_breaker (bool):
        routing_data (RoutingDataSettings):
        verification (VerificationSettings):
        runtime_logins (RuntimeLoginSettings):
        remote_control (RemoteControlSettings):
        import_ (VesselImportSettings):
        fleet_actions (FleetActionSettings):
        repository_health (RepositoryHealthSettings):
        retention (RetentionSettings):
        storage (StorageSettings):
        black_box (BlackBoxSettings):
        permissions (CliPermissionSettings):
        executives (ExecutiveSettings):
        conversations (ConversationSettings):
        push (PushSettings):
        weathertop (WeathertopSettings):
        a2a (A2ASettings):
        self_vessel_id (None | str | Unset):
        first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        executive_captains_warning (None | str | Unset):
    """

    data_retention_days: int
    request_history_retention_days: int
    usage_capture: UsageCaptureSettings
    usage_selection: UsageSelectionSettings
    usage_selection_revision: int
    usage_selection_capabilities: UsageSelectionCapabilities
    concurrency: ConcurrencySettings
    concurrency_revision: int
    admiral_port: int
    mcp_port: int
    max_captains: int
    heartbeat_interval_seconds: int
    stall_threshold_minutes: int
    stage_check_timeout_minutes: int
    idle_captain_timeout_seconds: int
    landing_mode: LandingModeEnum
    data_directory: str
    database_path: str
    log_directory: str
    docks_directory: str
    repos_directory: str
    rebuild_slot_retention_count: int
    require_harbor_for_launch: bool
    block_dependents_of_failed_stages: bool
    output_repair_normalizer_captain_id: str
    timeout_scale_reference_tokens_per_second: int
    prompt_variant_compact_max_context_tokens: int
    prompt_variant_lean_max_context_tokens: int
    merge_queue_requeue_limit: int
    merge_queue_batch_size: int
    merge_queue_lease_seconds: int
    unclassified_resume_limit: int
    judge_rework_rounds: int
    max_tier_ups: int
    max_model_timeout_recoveries: int
    max_process_exit_recoveries: int
    max_admiral_restart_recoveries: int
    max_host_lost_recoveries: int
    stage_overrun_action: StageOverrunActionEnum
    dispatch_routing: DispatchRoutingModeEnum
    first_response_timeouts_per_overrun: int
    first_response_observation_window: int
    stage_duration_observation_window: int
    architect_slice_cap_small: int
    architect_slice_cap_medium: int
    architect_slice_cap_large: int
    stage_instructions_by_reference: bool
    max_parallel_slices: int
    tier_up_on_open_endpoint_breaker: bool
    routing_data: RoutingDataSettings
    verification: VerificationSettings
    runtime_logins: RuntimeLoginSettings
    remote_control: RemoteControlSettings
    import_: VesselImportSettings
    fleet_actions: FleetActionSettings
    repository_health: RepositoryHealthSettings
    retention: RetentionSettings
    storage: StorageSettings
    black_box: BlackBoxSettings
    permissions: CliPermissionSettings
    executives: ExecutiveSettings
    conversations: ConversationSettings
    push: PushSettings
    weathertop: WeathertopSettings
    a2a: A2ASettings
    self_vessel_id: None | str | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    executive_captains_warning: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        data_retention_days = self.data_retention_days

        request_history_retention_days = self.request_history_retention_days

        usage_capture = self.usage_capture.to_dict()

        usage_selection = self.usage_selection.to_dict()

        usage_selection_revision = self.usage_selection_revision

        usage_selection_capabilities = self.usage_selection_capabilities.to_dict()

        concurrency = self.concurrency.to_dict()

        concurrency_revision = self.concurrency_revision

        admiral_port = self.admiral_port

        mcp_port = self.mcp_port

        max_captains = self.max_captains

        heartbeat_interval_seconds = self.heartbeat_interval_seconds

        stall_threshold_minutes = self.stall_threshold_minutes

        stage_check_timeout_minutes = self.stage_check_timeout_minutes

        idle_captain_timeout_seconds = self.idle_captain_timeout_seconds

        landing_mode = self.landing_mode.value

        data_directory = self.data_directory

        database_path = self.database_path

        log_directory = self.log_directory

        docks_directory = self.docks_directory

        repos_directory = self.repos_directory

        rebuild_slot_retention_count = self.rebuild_slot_retention_count

        require_harbor_for_launch = self.require_harbor_for_launch

        block_dependents_of_failed_stages = self.block_dependents_of_failed_stages

        output_repair_normalizer_captain_id = self.output_repair_normalizer_captain_id

        timeout_scale_reference_tokens_per_second = self.timeout_scale_reference_tokens_per_second

        prompt_variant_compact_max_context_tokens = self.prompt_variant_compact_max_context_tokens

        prompt_variant_lean_max_context_tokens = self.prompt_variant_lean_max_context_tokens

        merge_queue_requeue_limit = self.merge_queue_requeue_limit

        merge_queue_batch_size = self.merge_queue_batch_size

        merge_queue_lease_seconds = self.merge_queue_lease_seconds

        unclassified_resume_limit = self.unclassified_resume_limit

        judge_rework_rounds = self.judge_rework_rounds

        max_tier_ups = self.max_tier_ups

        max_model_timeout_recoveries = self.max_model_timeout_recoveries

        max_process_exit_recoveries = self.max_process_exit_recoveries

        max_admiral_restart_recoveries = self.max_admiral_restart_recoveries

        max_host_lost_recoveries = self.max_host_lost_recoveries

        stage_overrun_action = self.stage_overrun_action.value

        dispatch_routing = self.dispatch_routing.value

        first_response_timeouts_per_overrun = self.first_response_timeouts_per_overrun

        first_response_observation_window = self.first_response_observation_window

        stage_duration_observation_window = self.stage_duration_observation_window

        architect_slice_cap_small = self.architect_slice_cap_small

        architect_slice_cap_medium = self.architect_slice_cap_medium

        architect_slice_cap_large = self.architect_slice_cap_large

        stage_instructions_by_reference = self.stage_instructions_by_reference

        max_parallel_slices = self.max_parallel_slices

        tier_up_on_open_endpoint_breaker = self.tier_up_on_open_endpoint_breaker

        routing_data = self.routing_data.to_dict()

        verification = self.verification.to_dict()

        runtime_logins = self.runtime_logins.to_dict()

        remote_control = self.remote_control.to_dict()

        import_ = self.import_.to_dict()

        fleet_actions = self.fleet_actions.to_dict()

        repository_health = self.repository_health.to_dict()

        retention = self.retention.to_dict()

        storage = self.storage.to_dict()

        black_box = self.black_box.to_dict()

        permissions = self.permissions.to_dict()

        executives = self.executives.to_dict()

        conversations = self.conversations.to_dict()

        push = self.push.to_dict()

        weathertop = self.weathertop.to_dict()

        a2a = self.a2a.to_dict()

        self_vessel_id: None | str | Unset
        if isinstance(self.self_vessel_id, Unset):
            self_vessel_id = UNSET
        else:
            self_vessel_id = self.self_vessel_id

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

        executive_captains_warning: None | str | Unset
        if isinstance(self.executive_captains_warning, Unset):
            executive_captains_warning = UNSET
        else:
            executive_captains_warning = self.executive_captains_warning

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DataRetentionDays": data_retention_days,
                "RequestHistoryRetentionDays": request_history_retention_days,
                "UsageCapture": usage_capture,
                "UsageSelection": usage_selection,
                "UsageSelectionRevision": usage_selection_revision,
                "UsageSelectionCapabilities": usage_selection_capabilities,
                "Concurrency": concurrency,
                "ConcurrencyRevision": concurrency_revision,
                "AdmiralPort": admiral_port,
                "McpPort": mcp_port,
                "MaxCaptains": max_captains,
                "HeartbeatIntervalSeconds": heartbeat_interval_seconds,
                "StallThresholdMinutes": stall_threshold_minutes,
                "StageCheckTimeoutMinutes": stage_check_timeout_minutes,
                "IdleCaptainTimeoutSeconds": idle_captain_timeout_seconds,
                "LandingMode": landing_mode,
                "DataDirectory": data_directory,
                "DatabasePath": database_path,
                "LogDirectory": log_directory,
                "DocksDirectory": docks_directory,
                "ReposDirectory": repos_directory,
                "RebuildSlotRetentionCount": rebuild_slot_retention_count,
                "RequireHarborForLaunch": require_harbor_for_launch,
                "BlockDependentsOfFailedStages": block_dependents_of_failed_stages,
                "OutputRepairNormalizerCaptainId": output_repair_normalizer_captain_id,
                "TimeoutScaleReferenceTokensPerSecond": timeout_scale_reference_tokens_per_second,
                "PromptVariantCompactMaxContextTokens": prompt_variant_compact_max_context_tokens,
                "PromptVariantLeanMaxContextTokens": prompt_variant_lean_max_context_tokens,
                "MergeQueueRequeueLimit": merge_queue_requeue_limit,
                "MergeQueueBatchSize": merge_queue_batch_size,
                "MergeQueueLeaseSeconds": merge_queue_lease_seconds,
                "UnclassifiedResumeLimit": unclassified_resume_limit,
                "JudgeReworkRounds": judge_rework_rounds,
                "MaxTierUps": max_tier_ups,
                "MaxModelTimeoutRecoveries": max_model_timeout_recoveries,
                "MaxProcessExitRecoveries": max_process_exit_recoveries,
                "MaxAdmiralRestartRecoveries": max_admiral_restart_recoveries,
                "MaxHostLostRecoveries": max_host_lost_recoveries,
                "StageOverrunAction": stage_overrun_action,
                "DispatchRouting": dispatch_routing,
                "FirstResponseTimeoutsPerOverrun": first_response_timeouts_per_overrun,
                "FirstResponseObservationWindow": first_response_observation_window,
                "StageDurationObservationWindow": stage_duration_observation_window,
                "ArchitectSliceCapSmall": architect_slice_cap_small,
                "ArchitectSliceCapMedium": architect_slice_cap_medium,
                "ArchitectSliceCapLarge": architect_slice_cap_large,
                "StageInstructionsByReference": stage_instructions_by_reference,
                "MaxParallelSlices": max_parallel_slices,
                "TierUpOnOpenEndpointBreaker": tier_up_on_open_endpoint_breaker,
                "RoutingData": routing_data,
                "Verification": verification,
                "RuntimeLogins": runtime_logins,
                "RemoteControl": remote_control,
                "Import": import_,
                "FleetActions": fleet_actions,
                "RepositoryHealth": repository_health,
                "Retention": retention,
                "Storage": storage,
                "BlackBox": black_box,
                "Permissions": permissions,
                "Executives": executives,
                "Conversations": conversations,
                "Push": push,
                "Weathertop": weathertop,
                "A2A": a2a,
            }
        )
        if self_vessel_id is not UNSET:
            field_dict["SelfVesselId"] = self_vessel_id
        if first_response_timeout_ms is not UNSET:
            field_dict["FirstResponseTimeoutMs"] = first_response_timeout_ms
        if stage_budget_minutes is not UNSET:
            field_dict["StageBudgetMinutes"] = stage_budget_minutes
        if executive_captains_warning is not UNSET:
            field_dict["ExecutiveCaptainsWarning"] = executive_captains_warning

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.a2a_settings import A2ASettings  # noqa: PLC0415
        from ..models.black_box_settings import BlackBoxSettings  # noqa: PLC0415
        from ..models.cli_permission_settings import CliPermissionSettings  # noqa: PLC0415
        from ..models.concurrency_settings import ConcurrencySettings  # noqa: PLC0415
        from ..models.conversation_settings import ConversationSettings  # noqa: PLC0415
        from ..models.executive_settings import ExecutiveSettings  # noqa: PLC0415
        from ..models.fleet_action_settings import FleetActionSettings  # noqa: PLC0415
        from ..models.push_settings import PushSettings  # noqa: PLC0415
        from ..models.remote_control_settings import RemoteControlSettings  # noqa: PLC0415
        from ..models.repository_health_settings import RepositoryHealthSettings  # noqa: PLC0415
        from ..models.retention_settings import RetentionSettings  # noqa: PLC0415
        from ..models.routing_data_settings import RoutingDataSettings  # noqa: PLC0415
        from ..models.runtime_login_settings import RuntimeLoginSettings  # noqa: PLC0415
        from ..models.storage_settings import StorageSettings  # noqa: PLC0415
        from ..models.usage_capture_settings import UsageCaptureSettings  # noqa: PLC0415
        from ..models.usage_selection_capabilities import UsageSelectionCapabilities  # noqa: PLC0415
        from ..models.usage_selection_settings import UsageSelectionSettings  # noqa: PLC0415
        from ..models.verification_settings import VerificationSettings  # noqa: PLC0415
        from ..models.vessel_import_settings import VesselImportSettings  # noqa: PLC0415
        from ..models.weathertop_settings import WeathertopSettings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        data_retention_days = d.pop("DataRetentionDays")

        request_history_retention_days = d.pop("RequestHistoryRetentionDays")

        usage_capture = UsageCaptureSettings.from_dict(d.pop("UsageCapture"))

        usage_selection = UsageSelectionSettings.from_dict(d.pop("UsageSelection"))

        usage_selection_revision = d.pop("UsageSelectionRevision")

        usage_selection_capabilities = UsageSelectionCapabilities.from_dict(d.pop("UsageSelectionCapabilities"))

        concurrency = ConcurrencySettings.from_dict(d.pop("Concurrency"))

        concurrency_revision = d.pop("ConcurrencyRevision")

        admiral_port = d.pop("AdmiralPort")

        mcp_port = d.pop("McpPort")

        max_captains = d.pop("MaxCaptains")

        heartbeat_interval_seconds = d.pop("HeartbeatIntervalSeconds")

        stall_threshold_minutes = d.pop("StallThresholdMinutes")

        stage_check_timeout_minutes = d.pop("StageCheckTimeoutMinutes")

        idle_captain_timeout_seconds = d.pop("IdleCaptainTimeoutSeconds")

        landing_mode = LandingModeEnum(d.pop("LandingMode"))

        data_directory = d.pop("DataDirectory")

        database_path = d.pop("DatabasePath")

        log_directory = d.pop("LogDirectory")

        docks_directory = d.pop("DocksDirectory")

        repos_directory = d.pop("ReposDirectory")

        rebuild_slot_retention_count = d.pop("RebuildSlotRetentionCount")

        require_harbor_for_launch = d.pop("RequireHarborForLaunch")

        block_dependents_of_failed_stages = d.pop("BlockDependentsOfFailedStages")

        output_repair_normalizer_captain_id = d.pop("OutputRepairNormalizerCaptainId")

        timeout_scale_reference_tokens_per_second = d.pop("TimeoutScaleReferenceTokensPerSecond")

        prompt_variant_compact_max_context_tokens = d.pop("PromptVariantCompactMaxContextTokens")

        prompt_variant_lean_max_context_tokens = d.pop("PromptVariantLeanMaxContextTokens")

        merge_queue_requeue_limit = d.pop("MergeQueueRequeueLimit")

        merge_queue_batch_size = d.pop("MergeQueueBatchSize")

        merge_queue_lease_seconds = d.pop("MergeQueueLeaseSeconds")

        unclassified_resume_limit = d.pop("UnclassifiedResumeLimit")

        judge_rework_rounds = d.pop("JudgeReworkRounds")

        max_tier_ups = d.pop("MaxTierUps")

        max_model_timeout_recoveries = d.pop("MaxModelTimeoutRecoveries")

        max_process_exit_recoveries = d.pop("MaxProcessExitRecoveries")

        max_admiral_restart_recoveries = d.pop("MaxAdmiralRestartRecoveries")

        max_host_lost_recoveries = d.pop("MaxHostLostRecoveries")

        stage_overrun_action = StageOverrunActionEnum(d.pop("StageOverrunAction"))

        dispatch_routing = DispatchRoutingModeEnum(d.pop("DispatchRouting"))

        first_response_timeouts_per_overrun = d.pop("FirstResponseTimeoutsPerOverrun")

        first_response_observation_window = d.pop("FirstResponseObservationWindow")

        stage_duration_observation_window = d.pop("StageDurationObservationWindow")

        architect_slice_cap_small = d.pop("ArchitectSliceCapSmall")

        architect_slice_cap_medium = d.pop("ArchitectSliceCapMedium")

        architect_slice_cap_large = d.pop("ArchitectSliceCapLarge")

        stage_instructions_by_reference = d.pop("StageInstructionsByReference")

        max_parallel_slices = d.pop("MaxParallelSlices")

        tier_up_on_open_endpoint_breaker = d.pop("TierUpOnOpenEndpointBreaker")

        routing_data = RoutingDataSettings.from_dict(d.pop("RoutingData"))

        verification = VerificationSettings.from_dict(d.pop("Verification"))

        runtime_logins = RuntimeLoginSettings.from_dict(d.pop("RuntimeLogins"))

        remote_control = RemoteControlSettings.from_dict(d.pop("RemoteControl"))

        import_ = VesselImportSettings.from_dict(d.pop("Import"))

        fleet_actions = FleetActionSettings.from_dict(d.pop("FleetActions"))

        repository_health = RepositoryHealthSettings.from_dict(d.pop("RepositoryHealth"))

        retention = RetentionSettings.from_dict(d.pop("Retention"))

        storage = StorageSettings.from_dict(d.pop("Storage"))

        black_box = BlackBoxSettings.from_dict(d.pop("BlackBox"))

        permissions = CliPermissionSettings.from_dict(d.pop("Permissions"))

        executives = ExecutiveSettings.from_dict(d.pop("Executives"))

        conversations = ConversationSettings.from_dict(d.pop("Conversations"))

        push = PushSettings.from_dict(d.pop("Push"))

        weathertop = WeathertopSettings.from_dict(d.pop("Weathertop"))

        a2a = A2ASettings.from_dict(d.pop("A2A"))

        def _parse_self_vessel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        self_vessel_id = _parse_self_vessel_id(d.pop("SelfVesselId", UNSET))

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

        def _parse_executive_captains_warning(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        executive_captains_warning = _parse_executive_captains_warning(d.pop("ExecutiveCaptainsWarning", UNSET))

        server_settings = cls(
            data_retention_days=data_retention_days,
            request_history_retention_days=request_history_retention_days,
            usage_capture=usage_capture,
            usage_selection=usage_selection,
            usage_selection_revision=usage_selection_revision,
            usage_selection_capabilities=usage_selection_capabilities,
            concurrency=concurrency,
            concurrency_revision=concurrency_revision,
            admiral_port=admiral_port,
            mcp_port=mcp_port,
            max_captains=max_captains,
            heartbeat_interval_seconds=heartbeat_interval_seconds,
            stall_threshold_minutes=stall_threshold_minutes,
            stage_check_timeout_minutes=stage_check_timeout_minutes,
            idle_captain_timeout_seconds=idle_captain_timeout_seconds,
            landing_mode=landing_mode,
            data_directory=data_directory,
            database_path=database_path,
            log_directory=log_directory,
            docks_directory=docks_directory,
            repos_directory=repos_directory,
            rebuild_slot_retention_count=rebuild_slot_retention_count,
            require_harbor_for_launch=require_harbor_for_launch,
            block_dependents_of_failed_stages=block_dependents_of_failed_stages,
            output_repair_normalizer_captain_id=output_repair_normalizer_captain_id,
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
            a2a=a2a,
            self_vessel_id=self_vessel_id,
            first_response_timeout_ms=first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            executive_captains_warning=executive_captains_warning,
        )

        server_settings.additional_properties = d
        return server_settings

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
