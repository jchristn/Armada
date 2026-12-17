from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.agent_runtime_enum import AgentRuntimeEnum
from ..models.captain_state_enum import CaptainStateEnum
from ..models.captain_tier_enum import CaptainTierEnum
from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..models.duty_enum import DutyEnum
from ..models.reasoning_effort_enum import ReasoningEffortEnum
from ..models.stage_overrun_action_enum import StageOverrunActionEnum
from ..models.usage_capture_mode_enum import UsageCaptureModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.runtime_login_summary import RuntimeLoginSummary


T = TypeVar("T", bound="Captain")

_WIRE_NAMES = camel_names(
    "Id",
    "Name",
    "Runtime",
    "SupportsPlanningSessions",
    "AllowedDuties",
    "UsageCaptureIntervalSeconds",
    "UsageCaptureMode",
    "LaunchesOnAdmiral",
    "UsageCaptureActive",
    "State",
    "MaxConcurrency",
    "ActiveMissionCount",
    "ActiveMissionIds",
    "Active",
    "HarborUpdateRecommended",
    "RecoveryAttempts",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "PlanningSessionSupportReason",
    "Model",
    "ModelEndpointId",
    "ModelProfileId",
    "LoginId",
    "Login",
    "SystemInstructions",
    "ReasoningEffort",
    "Tier",
    "RuntimeOptionsJson",
    "CliPermissionPolicy",
    "UsageCaptureEnabled",
    "UsageCaptureCommand",
    "UsageCaptureHarborId",
    "LaunchHarborId",
    "CurrentSessionId",
    "ProcessId",
    "QuarantineUntilUtc",
    "QuarantineReason",
    "LastHeartbeatUtc",
    "LastProcessAliveUtc",
    "FirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "OverrunAction",
)


@_attrs_define
class Captain:
    """
    Attributes:
        id (str):
        name (str):
        runtime (AgentRuntimeEnum):
        supports_planning_sessions (bool):
        allowed_duties (list[DutyEnum]):
        usage_capture_interval_seconds (int):
        usage_capture_mode (UsageCaptureModeEnum):
        launches_on_admiral (bool):
        usage_capture_active (bool):
        state (CaptainStateEnum):
        max_concurrency (int):
        active_mission_count (int):
        active_mission_ids (list[str]):
        active (bool):
        harbor_update_recommended (bool):
        recovery_attempts (int):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        planning_session_support_reason (None | str | Unset):
        model (None | str | Unset):
        model_endpoint_id (None | str | Unset):
        model_profile_id (None | str | Unset):
        login_id (None | str | Unset):
        login (None | RuntimeLoginSummary | Unset):
        system_instructions (None | str | Unset):
        reasoning_effort (None | ReasoningEffortEnum | Unset):
        tier (CaptainTierEnum | None | Unset):
        runtime_options_json (None | str | Unset):
        cli_permission_policy (CliPermissionPolicyEnum | None | Unset):
        usage_capture_enabled (bool | None | Unset):
        usage_capture_command (None | str | Unset):
        usage_capture_harbor_id (None | str | Unset):
        launch_harbor_id (None | str | Unset):
        current_session_id (None | str | Unset):
        process_id (int | None | Unset):
        quarantine_until_utc (datetime.datetime | None | Unset):
        quarantine_reason (None | str | Unset):
        last_heartbeat_utc (datetime.datetime | None | Unset):
        last_process_alive_utc (datetime.datetime | None | Unset):
        first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        overrun_action (None | StageOverrunActionEnum | Unset):
    """

    id: str
    name: str
    runtime: AgentRuntimeEnum
    supports_planning_sessions: bool
    allowed_duties: list[DutyEnum]
    usage_capture_interval_seconds: int
    usage_capture_mode: UsageCaptureModeEnum
    launches_on_admiral: bool
    usage_capture_active: bool
    state: CaptainStateEnum
    max_concurrency: int
    active_mission_count: int
    active_mission_ids: list[str]
    active: bool
    harbor_update_recommended: bool
    recovery_attempts: int
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    planning_session_support_reason: None | str | Unset = UNSET
    model: None | str | Unset = UNSET
    model_endpoint_id: None | str | Unset = UNSET
    model_profile_id: None | str | Unset = UNSET
    login_id: None | str | Unset = UNSET
    login: None | RuntimeLoginSummary | Unset = UNSET
    system_instructions: None | str | Unset = UNSET
    reasoning_effort: None | ReasoningEffortEnum | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    runtime_options_json: None | str | Unset = UNSET
    cli_permission_policy: CliPermissionPolicyEnum | None | Unset = UNSET
    usage_capture_enabled: bool | None | Unset = UNSET
    usage_capture_command: None | str | Unset = UNSET
    usage_capture_harbor_id: None | str | Unset = UNSET
    launch_harbor_id: None | str | Unset = UNSET
    current_session_id: None | str | Unset = UNSET
    process_id: int | None | Unset = UNSET
    quarantine_until_utc: datetime.datetime | None | Unset = UNSET
    quarantine_reason: None | str | Unset = UNSET
    last_heartbeat_utc: datetime.datetime | None | Unset = UNSET
    last_process_alive_utc: datetime.datetime | None | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    overrun_action: None | StageOverrunActionEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.runtime_login_summary import RuntimeLoginSummary  # noqa: PLC0415

        id = self.id

        name = self.name

        runtime = self.runtime.value

        supports_planning_sessions = self.supports_planning_sessions

        allowed_duties = []
        for allowed_duties_item_data in self.allowed_duties:
            allowed_duties_item = allowed_duties_item_data.value
            allowed_duties.append(allowed_duties_item)

        usage_capture_interval_seconds = self.usage_capture_interval_seconds

        usage_capture_mode = self.usage_capture_mode.value

        launches_on_admiral = self.launches_on_admiral

        usage_capture_active = self.usage_capture_active

        state = self.state.value

        max_concurrency = self.max_concurrency

        active_mission_count = self.active_mission_count

        active_mission_ids = self.active_mission_ids

        active = self.active

        harbor_update_recommended = self.harbor_update_recommended

        recovery_attempts = self.recovery_attempts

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

        planning_session_support_reason: None | str | Unset
        if isinstance(self.planning_session_support_reason, Unset):
            planning_session_support_reason = UNSET
        else:
            planning_session_support_reason = self.planning_session_support_reason

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        model_endpoint_id: None | str | Unset
        if isinstance(self.model_endpoint_id, Unset):
            model_endpoint_id = UNSET
        else:
            model_endpoint_id = self.model_endpoint_id

        model_profile_id: None | str | Unset
        if isinstance(self.model_profile_id, Unset):
            model_profile_id = UNSET
        else:
            model_profile_id = self.model_profile_id

        login_id: None | str | Unset
        if isinstance(self.login_id, Unset):
            login_id = UNSET
        else:
            login_id = self.login_id

        login: dict[str, Any] | None | Unset
        if isinstance(self.login, Unset):
            login = UNSET
        elif isinstance(self.login, RuntimeLoginSummary):
            login = self.login.to_dict()
        else:
            login = self.login

        system_instructions: None | str | Unset
        if isinstance(self.system_instructions, Unset):
            system_instructions = UNSET
        else:
            system_instructions = self.system_instructions

        reasoning_effort: None | str | Unset
        if isinstance(self.reasoning_effort, Unset):
            reasoning_effort = UNSET
        elif isinstance(self.reasoning_effort, ReasoningEffortEnum):
            reasoning_effort = self.reasoning_effort.value
        else:
            reasoning_effort = self.reasoning_effort

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        runtime_options_json: None | str | Unset
        if isinstance(self.runtime_options_json, Unset):
            runtime_options_json = UNSET
        else:
            runtime_options_json = self.runtime_options_json

        cli_permission_policy: None | str | Unset
        if isinstance(self.cli_permission_policy, Unset):
            cli_permission_policy = UNSET
        elif isinstance(self.cli_permission_policy, CliPermissionPolicyEnum):
            cli_permission_policy = self.cli_permission_policy.value
        else:
            cli_permission_policy = self.cli_permission_policy

        usage_capture_enabled: bool | None | Unset
        if isinstance(self.usage_capture_enabled, Unset):
            usage_capture_enabled = UNSET
        else:
            usage_capture_enabled = self.usage_capture_enabled

        usage_capture_command: None | str | Unset
        if isinstance(self.usage_capture_command, Unset):
            usage_capture_command = UNSET
        else:
            usage_capture_command = self.usage_capture_command

        usage_capture_harbor_id: None | str | Unset
        if isinstance(self.usage_capture_harbor_id, Unset):
            usage_capture_harbor_id = UNSET
        else:
            usage_capture_harbor_id = self.usage_capture_harbor_id

        launch_harbor_id: None | str | Unset
        if isinstance(self.launch_harbor_id, Unset):
            launch_harbor_id = UNSET
        else:
            launch_harbor_id = self.launch_harbor_id

        current_session_id: None | str | Unset
        if isinstance(self.current_session_id, Unset):
            current_session_id = UNSET
        else:
            current_session_id = self.current_session_id

        process_id: int | None | Unset
        if isinstance(self.process_id, Unset):
            process_id = UNSET
        else:
            process_id = self.process_id

        quarantine_until_utc: None | str | Unset
        if isinstance(self.quarantine_until_utc, Unset):
            quarantine_until_utc = UNSET
        elif isinstance(self.quarantine_until_utc, datetime.datetime):
            quarantine_until_utc = utc_text(self.quarantine_until_utc)
        else:
            quarantine_until_utc = self.quarantine_until_utc

        quarantine_reason: None | str | Unset
        if isinstance(self.quarantine_reason, Unset):
            quarantine_reason = UNSET
        else:
            quarantine_reason = self.quarantine_reason

        last_heartbeat_utc: None | str | Unset
        if isinstance(self.last_heartbeat_utc, Unset):
            last_heartbeat_utc = UNSET
        elif isinstance(self.last_heartbeat_utc, datetime.datetime):
            last_heartbeat_utc = utc_text(self.last_heartbeat_utc)
        else:
            last_heartbeat_utc = self.last_heartbeat_utc

        last_process_alive_utc: None | str | Unset
        if isinstance(self.last_process_alive_utc, Unset):
            last_process_alive_utc = UNSET
        elif isinstance(self.last_process_alive_utc, datetime.datetime):
            last_process_alive_utc = utc_text(self.last_process_alive_utc)
        else:
            last_process_alive_utc = self.last_process_alive_utc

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

        overrun_action: None | str | Unset
        if isinstance(self.overrun_action, Unset):
            overrun_action = UNSET
        elif isinstance(self.overrun_action, StageOverrunActionEnum):
            overrun_action = self.overrun_action.value
        else:
            overrun_action = self.overrun_action

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Name": name,
                "Runtime": runtime,
                "SupportsPlanningSessions": supports_planning_sessions,
                "AllowedDuties": allowed_duties,
                "UsageCaptureIntervalSeconds": usage_capture_interval_seconds,
                "UsageCaptureMode": usage_capture_mode,
                "LaunchesOnAdmiral": launches_on_admiral,
                "UsageCaptureActive": usage_capture_active,
                "State": state,
                "MaxConcurrency": max_concurrency,
                "ActiveMissionCount": active_mission_count,
                "ActiveMissionIds": active_mission_ids,
                "Active": active,
                "HarborUpdateRecommended": harbor_update_recommended,
                "RecoveryAttempts": recovery_attempts,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if planning_session_support_reason is not UNSET:
            field_dict["PlanningSessionSupportReason"] = planning_session_support_reason
        if model is not UNSET:
            field_dict["Model"] = model
        if model_endpoint_id is not UNSET:
            field_dict["ModelEndpointId"] = model_endpoint_id
        if model_profile_id is not UNSET:
            field_dict["ModelProfileId"] = model_profile_id
        if login_id is not UNSET:
            field_dict["LoginId"] = login_id
        if login is not UNSET:
            field_dict["Login"] = login
        if system_instructions is not UNSET:
            field_dict["SystemInstructions"] = system_instructions
        if reasoning_effort is not UNSET:
            field_dict["ReasoningEffort"] = reasoning_effort
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if runtime_options_json is not UNSET:
            field_dict["RuntimeOptionsJson"] = runtime_options_json
        if cli_permission_policy is not UNSET:
            field_dict["CliPermissionPolicy"] = cli_permission_policy
        if usage_capture_enabled is not UNSET:
            field_dict["UsageCaptureEnabled"] = usage_capture_enabled
        if usage_capture_command is not UNSET:
            field_dict["UsageCaptureCommand"] = usage_capture_command
        if usage_capture_harbor_id is not UNSET:
            field_dict["UsageCaptureHarborId"] = usage_capture_harbor_id
        if launch_harbor_id is not UNSET:
            field_dict["LaunchHarborId"] = launch_harbor_id
        if current_session_id is not UNSET:
            field_dict["CurrentSessionId"] = current_session_id
        if process_id is not UNSET:
            field_dict["ProcessId"] = process_id
        if quarantine_until_utc is not UNSET:
            field_dict["QuarantineUntilUtc"] = quarantine_until_utc
        if quarantine_reason is not UNSET:
            field_dict["QuarantineReason"] = quarantine_reason
        if last_heartbeat_utc is not UNSET:
            field_dict["LastHeartbeatUtc"] = last_heartbeat_utc
        if last_process_alive_utc is not UNSET:
            field_dict["LastProcessAliveUtc"] = last_process_alive_utc
        if first_response_timeout_ms is not UNSET:
            field_dict["FirstResponseTimeoutMs"] = first_response_timeout_ms
        if stage_budget_minutes is not UNSET:
            field_dict["StageBudgetMinutes"] = stage_budget_minutes
        if overrun_action is not UNSET:
            field_dict["OverrunAction"] = overrun_action

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_summary import RuntimeLoginSummary  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        name = d.pop("Name")

        runtime = AgentRuntimeEnum(d.pop("Runtime"))

        supports_planning_sessions = d.pop("SupportsPlanningSessions")

        allowed_duties = []
        _allowed_duties = d.pop("AllowedDuties")
        for allowed_duties_item_data in _allowed_duties:
            allowed_duties_item = DutyEnum(allowed_duties_item_data)

            allowed_duties.append(allowed_duties_item)

        usage_capture_interval_seconds = d.pop("UsageCaptureIntervalSeconds")

        usage_capture_mode = UsageCaptureModeEnum(d.pop("UsageCaptureMode"))

        launches_on_admiral = d.pop("LaunchesOnAdmiral")

        usage_capture_active = d.pop("UsageCaptureActive")

        state = CaptainStateEnum(d.pop("State"))

        max_concurrency = d.pop("MaxConcurrency")

        active_mission_count = d.pop("ActiveMissionCount")

        active_mission_ids = cast(list[str], d.pop("ActiveMissionIds"))

        active = d.pop("Active")

        harbor_update_recommended = d.pop("HarborUpdateRecommended")

        recovery_attempts = d.pop("RecoveryAttempts")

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

        def _parse_planning_session_support_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        planning_session_support_reason = _parse_planning_session_support_reason(
            d.pop("PlanningSessionSupportReason", UNSET)
        )

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_model_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_endpoint_id = _parse_model_endpoint_id(d.pop("ModelEndpointId", UNSET))

        def _parse_model_profile_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_profile_id = _parse_model_profile_id(d.pop("ModelProfileId", UNSET))

        def _parse_login_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        login_id = _parse_login_id(d.pop("LoginId", UNSET))

        def _parse_login(data: object) -> None | RuntimeLoginSummary | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                login_type_0 = RuntimeLoginSummary.from_dict(data)

                return login_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RuntimeLoginSummary | Unset, data)

        login = _parse_login(d.pop("Login", UNSET))

        def _parse_system_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        system_instructions = _parse_system_instructions(d.pop("SystemInstructions", UNSET))

        def _parse_reasoning_effort(data: object) -> None | ReasoningEffortEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                reasoning_effort_type_0 = ReasoningEffortEnum(data)

                return reasoning_effort_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ReasoningEffortEnum | Unset, data)

        reasoning_effort = _parse_reasoning_effort(d.pop("ReasoningEffort", UNSET))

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

        def _parse_runtime_options_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        runtime_options_json = _parse_runtime_options_json(d.pop("RuntimeOptionsJson", UNSET))

        def _parse_cli_permission_policy(data: object) -> CliPermissionPolicyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                cli_permission_policy_type_0 = CliPermissionPolicyEnum(data)

                return cli_permission_policy_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CliPermissionPolicyEnum | None | Unset, data)

        cli_permission_policy = _parse_cli_permission_policy(d.pop("CliPermissionPolicy", UNSET))

        def _parse_usage_capture_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        usage_capture_enabled = _parse_usage_capture_enabled(d.pop("UsageCaptureEnabled", UNSET))

        def _parse_usage_capture_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        usage_capture_command = _parse_usage_capture_command(d.pop("UsageCaptureCommand", UNSET))

        def _parse_usage_capture_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        usage_capture_harbor_id = _parse_usage_capture_harbor_id(d.pop("UsageCaptureHarborId", UNSET))

        def _parse_launch_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        launch_harbor_id = _parse_launch_harbor_id(d.pop("LaunchHarborId", UNSET))

        def _parse_current_session_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_session_id = _parse_current_session_id(d.pop("CurrentSessionId", UNSET))

        def _parse_process_id(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        process_id = _parse_process_id(d.pop("ProcessId", UNSET))

        def _parse_quarantine_until_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                quarantine_until_utc_type_0 = datetime.datetime.fromisoformat(data)

                return quarantine_until_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        quarantine_until_utc = _parse_quarantine_until_utc(d.pop("QuarantineUntilUtc", UNSET))

        def _parse_quarantine_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        quarantine_reason = _parse_quarantine_reason(d.pop("QuarantineReason", UNSET))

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

        def _parse_last_process_alive_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_process_alive_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_process_alive_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_process_alive_utc = _parse_last_process_alive_utc(d.pop("LastProcessAliveUtc", UNSET))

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

        def _parse_overrun_action(data: object) -> None | StageOverrunActionEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                overrun_action_type_0 = StageOverrunActionEnum(data)

                return overrun_action_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | StageOverrunActionEnum | Unset, data)

        overrun_action = _parse_overrun_action(d.pop("OverrunAction", UNSET))

        captain = cls(
            id=id,
            name=name,
            runtime=runtime,
            supports_planning_sessions=supports_planning_sessions,
            allowed_duties=allowed_duties,
            usage_capture_interval_seconds=usage_capture_interval_seconds,
            usage_capture_mode=usage_capture_mode,
            launches_on_admiral=launches_on_admiral,
            usage_capture_active=usage_capture_active,
            state=state,
            max_concurrency=max_concurrency,
            active_mission_count=active_mission_count,
            active_mission_ids=active_mission_ids,
            active=active,
            harbor_update_recommended=harbor_update_recommended,
            recovery_attempts=recovery_attempts,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            planning_session_support_reason=planning_session_support_reason,
            model=model,
            model_endpoint_id=model_endpoint_id,
            model_profile_id=model_profile_id,
            login_id=login_id,
            login=login,
            system_instructions=system_instructions,
            reasoning_effort=reasoning_effort,
            tier=tier,
            runtime_options_json=runtime_options_json,
            cli_permission_policy=cli_permission_policy,
            usage_capture_enabled=usage_capture_enabled,
            usage_capture_command=usage_capture_command,
            usage_capture_harbor_id=usage_capture_harbor_id,
            launch_harbor_id=launch_harbor_id,
            current_session_id=current_session_id,
            process_id=process_id,
            quarantine_until_utc=quarantine_until_utc,
            quarantine_reason=quarantine_reason,
            last_heartbeat_utc=last_heartbeat_utc,
            last_process_alive_utc=last_process_alive_utc,
            first_response_timeout_ms=first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            overrun_action=overrun_action,
        )

        captain.additional_properties = d
        return captain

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
