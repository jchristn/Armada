from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.cli_permission_policy_enum import CliPermissionPolicyEnum
from ..models.duty_enum import DutyEnum
from ..models.employee_exposure_enum import EmployeeExposureEnum
from ..models.employee_priority_availability_enum import EmployeePriorityAvailabilityEnum
from ..models.employee_priority_exhaustion_enum import EmployeePriorityExhaustionEnum
from ..models.employee_runtime_kind_enum import EmployeeRuntimeKindEnum
from ..models.employee_status_enum import EmployeeStatusEnum
from ..models.scope_enum import ScopeEnum
from ..models.stage_overrun_action_enum import StageOverrunActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.employee_captain_priority import EmployeeCaptainPriority
    from ..models.executive_turn_settings import ExecutiveTurnSettings
    from ..models.stage_output_check import StageOutputCheck


T = TypeVar("T", bound="Employee")

_WIRE_NAMES = camel_names(
    "Id",
    "Scope",
    "Name",
    "Status",
    "Shared",
    "HasOffice",
    "IsBuiltIn",
    "RuntimeKind",
    "Exposure",
    "PromptTemplateName",
    "Duties",
    "CaptainPriorities",
    "Ladder",
    "PriorityAvailability",
    "PriorityExhaustion",
    "OutputChecks",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "Handle",
    "UserId",
    "Title",
    "Description",
    "CliPermissionPolicy",
    "ParentEmployeeId",
    "OwnerUserId",
    "CreatedByEmployeeId",
    "CreatedByUserId",
    "CurrentRevisionId",
    "DefaultCaptainId",
    "SelectionStrategy",
    "FirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "OverrunAction",
    "TurnSettings",
    "InputSchema",
    "ResultSchema",
)


@_attrs_define
class Employee:
    """
    Attributes:
        id (str):
        scope (ScopeEnum):
        name (str):
        status (EmployeeStatusEnum):
        shared (bool):
        has_office (bool):
        is_built_in (bool):
        runtime_kind (EmployeeRuntimeKindEnum):
        exposure (EmployeeExposureEnum):
        prompt_template_name (str):
        duties (list[DutyEnum]):
        captain_priorities (list[EmployeeCaptainPriority]):
        ladder (list[EmployeeCaptainPriority]):
        priority_availability (EmployeePriorityAvailabilityEnum):
        priority_exhaustion (EmployeePriorityExhaustionEnum):
        output_checks (list[StageOutputCheck]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        handle (None | str | Unset):
        user_id (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        cli_permission_policy (CliPermissionPolicyEnum | None | Unset):
        parent_employee_id (None | str | Unset):
        owner_user_id (None | str | Unset):
        created_by_employee_id (None | str | Unset):
        created_by_user_id (None | str | Unset):
        current_revision_id (None | str | Unset):
        default_captain_id (None | str | Unset):
        selection_strategy (CaptainSelectionStrategyEnum | None | Unset):
        first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        overrun_action (None | StageOverrunActionEnum | Unset):
        turn_settings (ExecutiveTurnSettings | None | Unset):
        input_schema (None | str | Unset):
        result_schema (None | str | Unset):
    """

    id: str
    scope: ScopeEnum
    name: str
    status: EmployeeStatusEnum
    shared: bool
    has_office: bool
    is_built_in: bool
    runtime_kind: EmployeeRuntimeKindEnum
    exposure: EmployeeExposureEnum
    prompt_template_name: str
    duties: list[DutyEnum]
    captain_priorities: list[EmployeeCaptainPriority]
    ladder: list[EmployeeCaptainPriority]
    priority_availability: EmployeePriorityAvailabilityEnum
    priority_exhaustion: EmployeePriorityExhaustionEnum
    output_checks: list[StageOutputCheck]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    handle: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    cli_permission_policy: CliPermissionPolicyEnum | None | Unset = UNSET
    parent_employee_id: None | str | Unset = UNSET
    owner_user_id: None | str | Unset = UNSET
    created_by_employee_id: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    current_revision_id: None | str | Unset = UNSET
    default_captain_id: None | str | Unset = UNSET
    selection_strategy: CaptainSelectionStrategyEnum | None | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    overrun_action: None | StageOverrunActionEnum | Unset = UNSET
    turn_settings: ExecutiveTurnSettings | None | Unset = UNSET
    input_schema: None | str | Unset = UNSET
    result_schema: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.executive_turn_settings import ExecutiveTurnSettings  # noqa: PLC0415

        id = self.id

        scope = self.scope.value

        name = self.name

        status = self.status.value

        shared = self.shared

        has_office = self.has_office

        is_built_in = self.is_built_in

        runtime_kind = self.runtime_kind.value

        exposure = self.exposure.value

        prompt_template_name = self.prompt_template_name

        duties = []
        for duties_item_data in self.duties:
            duties_item = duties_item_data.value
            duties.append(duties_item)

        captain_priorities = []
        for captain_priorities_item_data in self.captain_priorities:
            captain_priorities_item = captain_priorities_item_data.to_dict()
            captain_priorities.append(captain_priorities_item)

        ladder = []
        for ladder_item_data in self.ladder:
            ladder_item = ladder_item_data.to_dict()
            ladder.append(ladder_item)

        priority_availability = self.priority_availability.value

        priority_exhaustion = self.priority_exhaustion.value

        output_checks = []
        for output_checks_item_data in self.output_checks:
            output_checks_item = output_checks_item_data.to_dict()
            output_checks.append(output_checks_item)

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        handle: None | str | Unset
        if isinstance(self.handle, Unset):
            handle = UNSET
        else:
            handle = self.handle

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        cli_permission_policy: None | str | Unset
        if isinstance(self.cli_permission_policy, Unset):
            cli_permission_policy = UNSET
        elif isinstance(self.cli_permission_policy, CliPermissionPolicyEnum):
            cli_permission_policy = self.cli_permission_policy.value
        else:
            cli_permission_policy = self.cli_permission_policy

        parent_employee_id: None | str | Unset
        if isinstance(self.parent_employee_id, Unset):
            parent_employee_id = UNSET
        else:
            parent_employee_id = self.parent_employee_id

        owner_user_id: None | str | Unset
        if isinstance(self.owner_user_id, Unset):
            owner_user_id = UNSET
        else:
            owner_user_id = self.owner_user_id

        created_by_employee_id: None | str | Unset
        if isinstance(self.created_by_employee_id, Unset):
            created_by_employee_id = UNSET
        else:
            created_by_employee_id = self.created_by_employee_id

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        current_revision_id: None | str | Unset
        if isinstance(self.current_revision_id, Unset):
            current_revision_id = UNSET
        else:
            current_revision_id = self.current_revision_id

        default_captain_id: None | str | Unset
        if isinstance(self.default_captain_id, Unset):
            default_captain_id = UNSET
        else:
            default_captain_id = self.default_captain_id

        selection_strategy: None | str | Unset
        if isinstance(self.selection_strategy, Unset):
            selection_strategy = UNSET
        elif isinstance(self.selection_strategy, CaptainSelectionStrategyEnum):
            selection_strategy = self.selection_strategy.value
        else:
            selection_strategy = self.selection_strategy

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

        turn_settings: dict[str, Any] | None | Unset
        if isinstance(self.turn_settings, Unset):
            turn_settings = UNSET
        elif isinstance(self.turn_settings, ExecutiveTurnSettings):
            turn_settings = self.turn_settings.to_dict()
        else:
            turn_settings = self.turn_settings

        input_schema: None | str | Unset
        if isinstance(self.input_schema, Unset):
            input_schema = UNSET
        else:
            input_schema = self.input_schema

        result_schema: None | str | Unset
        if isinstance(self.result_schema, Unset):
            result_schema = UNSET
        else:
            result_schema = self.result_schema

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Scope": scope,
                "Name": name,
                "Status": status,
                "Shared": shared,
                "HasOffice": has_office,
                "IsBuiltIn": is_built_in,
                "RuntimeKind": runtime_kind,
                "Exposure": exposure,
                "PromptTemplateName": prompt_template_name,
                "Duties": duties,
                "CaptainPriorities": captain_priorities,
                "Ladder": ladder,
                "PriorityAvailability": priority_availability,
                "PriorityExhaustion": priority_exhaustion,
                "OutputChecks": output_checks,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if handle is not UNSET:
            field_dict["Handle"] = handle
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if cli_permission_policy is not UNSET:
            field_dict["CliPermissionPolicy"] = cli_permission_policy
        if parent_employee_id is not UNSET:
            field_dict["ParentEmployeeId"] = parent_employee_id
        if owner_user_id is not UNSET:
            field_dict["OwnerUserId"] = owner_user_id
        if created_by_employee_id is not UNSET:
            field_dict["CreatedByEmployeeId"] = created_by_employee_id
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if current_revision_id is not UNSET:
            field_dict["CurrentRevisionId"] = current_revision_id
        if default_captain_id is not UNSET:
            field_dict["DefaultCaptainId"] = default_captain_id
        if selection_strategy is not UNSET:
            field_dict["SelectionStrategy"] = selection_strategy
        if first_response_timeout_ms is not UNSET:
            field_dict["FirstResponseTimeoutMs"] = first_response_timeout_ms
        if stage_budget_minutes is not UNSET:
            field_dict["StageBudgetMinutes"] = stage_budget_minutes
        if overrun_action is not UNSET:
            field_dict["OverrunAction"] = overrun_action
        if turn_settings is not UNSET:
            field_dict["TurnSettings"] = turn_settings
        if input_schema is not UNSET:
            field_dict["InputSchema"] = input_schema
        if result_schema is not UNSET:
            field_dict["ResultSchema"] = result_schema

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority import EmployeeCaptainPriority  # noqa: PLC0415
        from ..models.executive_turn_settings import ExecutiveTurnSettings  # noqa: PLC0415
        from ..models.stage_output_check import StageOutputCheck  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        scope = ScopeEnum(d.pop("Scope"))

        name = d.pop("Name")

        status = EmployeeStatusEnum(d.pop("Status"))

        shared = d.pop("Shared")

        has_office = d.pop("HasOffice")

        is_built_in = d.pop("IsBuiltIn")

        runtime_kind = EmployeeRuntimeKindEnum(d.pop("RuntimeKind"))

        exposure = EmployeeExposureEnum(d.pop("Exposure"))

        prompt_template_name = d.pop("PromptTemplateName")

        duties = []
        _duties = d.pop("Duties")
        for duties_item_data in _duties:
            duties_item = DutyEnum(duties_item_data)

            duties.append(duties_item)

        captain_priorities = []
        _captain_priorities = d.pop("CaptainPriorities")
        for captain_priorities_item_data in _captain_priorities:
            captain_priorities_item = EmployeeCaptainPriority.from_dict(captain_priorities_item_data)

            captain_priorities.append(captain_priorities_item)

        ladder = []
        _ladder = d.pop("Ladder")
        for ladder_item_data in _ladder:
            ladder_item = EmployeeCaptainPriority.from_dict(ladder_item_data)

            ladder.append(ladder_item)

        priority_availability = EmployeePriorityAvailabilityEnum(d.pop("PriorityAvailability"))

        priority_exhaustion = EmployeePriorityExhaustionEnum(d.pop("PriorityExhaustion"))

        output_checks = []
        _output_checks = d.pop("OutputChecks")
        for output_checks_item_data in _output_checks:
            output_checks_item = StageOutputCheck.from_dict(output_checks_item_data)

            output_checks.append(output_checks_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_handle(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        handle = _parse_handle(d.pop("Handle", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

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

        def _parse_parent_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        parent_employee_id = _parse_parent_employee_id(d.pop("ParentEmployeeId", UNSET))

        def _parse_owner_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        owner_user_id = _parse_owner_user_id(d.pop("OwnerUserId", UNSET))

        def _parse_created_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_employee_id = _parse_created_by_employee_id(d.pop("CreatedByEmployeeId", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_current_revision_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_revision_id = _parse_current_revision_id(d.pop("CurrentRevisionId", UNSET))

        def _parse_default_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_captain_id = _parse_default_captain_id(d.pop("DefaultCaptainId", UNSET))

        def _parse_selection_strategy(data: object) -> CaptainSelectionStrategyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                selection_strategy_type_0 = CaptainSelectionStrategyEnum(data)

                return selection_strategy_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainSelectionStrategyEnum | None | Unset, data)

        selection_strategy = _parse_selection_strategy(d.pop("SelectionStrategy", UNSET))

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

        def _parse_turn_settings(data: object) -> ExecutiveTurnSettings | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                turn_settings_type_0 = ExecutiveTurnSettings.from_dict(data)

                return turn_settings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ExecutiveTurnSettings | None | Unset, data)

        turn_settings = _parse_turn_settings(d.pop("TurnSettings", UNSET))

        def _parse_input_schema(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        input_schema = _parse_input_schema(d.pop("InputSchema", UNSET))

        def _parse_result_schema(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        result_schema = _parse_result_schema(d.pop("ResultSchema", UNSET))

        employee = cls(
            id=id,
            scope=scope,
            name=name,
            status=status,
            shared=shared,
            has_office=has_office,
            is_built_in=is_built_in,
            runtime_kind=runtime_kind,
            exposure=exposure,
            prompt_template_name=prompt_template_name,
            duties=duties,
            captain_priorities=captain_priorities,
            ladder=ladder,
            priority_availability=priority_availability,
            priority_exhaustion=priority_exhaustion,
            output_checks=output_checks,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            handle=handle,
            user_id=user_id,
            title=title,
            description=description,
            cli_permission_policy=cli_permission_policy,
            parent_employee_id=parent_employee_id,
            owner_user_id=owner_user_id,
            created_by_employee_id=created_by_employee_id,
            created_by_user_id=created_by_user_id,
            current_revision_id=current_revision_id,
            default_captain_id=default_captain_id,
            selection_strategy=selection_strategy,
            first_response_timeout_ms=first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            overrun_action=overrun_action,
            turn_settings=turn_settings,
            input_schema=input_schema,
            result_schema=result_schema,
        )

        employee.additional_properties = d
        return employee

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
