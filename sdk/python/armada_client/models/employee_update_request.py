from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.duty_enum import DutyEnum
from ..models.employee_priority_availability_enum import EmployeePriorityAvailabilityEnum
from ..models.employee_priority_exhaustion_enum import EmployeePriorityExhaustionEnum
from ..models.scope_enum import ScopeEnum
from ..models.stage_overrun_action_enum import StageOverrunActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput
    from ..models.executive_turn_settings_input import ExecutiveTurnSettingsInput
    from ..models.stage_output_check_input import StageOutputCheckInput


T = TypeVar("T", bound="EmployeeUpdateRequest")

_WIRE_NAMES = camel_names(
    "Name",
    "Title",
    "Description",
    "ParentEmployeeId",
    "OwnerUserId",
    "Scope",
    "Shared",
    "PromptTemplateName",
    "Duties",
    "DefaultCaptainId",
    "CaptainPriorities",
    "Ladder",
    "SelectionStrategy",
    "PriorityAvailability",
    "PriorityExhaustion",
    "FirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "OverrunAction",
    "TurnSettings",
    "InputSchema",
    "ResultSchema",
    "OutputChecks",
    "Reason",
    "Evidence",
)


@_attrs_define
class EmployeeUpdateRequest:
    """
    Attributes:
        name (None | str | Unset):
        title (None | str | Unset):
        description (None | str | Unset):
        parent_employee_id (None | str | Unset):
        owner_user_id (None | str | Unset):
        scope (None | ScopeEnum | Unset):
        shared (bool | None | Unset):
        prompt_template_name (None | str | Unset):
        duties (list[DutyEnum] | None | Unset):
        default_captain_id (None | str | Unset):
        captain_priorities (list[EmployeeCaptainPriorityInput] | None | Unset):
        ladder (list[EmployeeCaptainPriorityInput] | None | Unset):
        selection_strategy (CaptainSelectionStrategyEnum | None | Unset):
        priority_availability (EmployeePriorityAvailabilityEnum | None | Unset):
        priority_exhaustion (EmployeePriorityExhaustionEnum | None | Unset):
        first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        overrun_action (None | StageOverrunActionEnum | Unset):
        turn_settings (ExecutiveTurnSettingsInput | None | Unset):
        input_schema (None | str | Unset):
        result_schema (None | str | Unset):
        output_checks (list[StageOutputCheckInput] | None | Unset):
        reason (None | str | Unset):
        evidence (list[str] | None | Unset):
    """

    name: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    parent_employee_id: None | str | Unset = UNSET
    owner_user_id: None | str | Unset = UNSET
    scope: None | ScopeEnum | Unset = UNSET
    shared: bool | None | Unset = UNSET
    prompt_template_name: None | str | Unset = UNSET
    duties: list[DutyEnum] | None | Unset = UNSET
    default_captain_id: None | str | Unset = UNSET
    captain_priorities: list[EmployeeCaptainPriorityInput] | None | Unset = UNSET
    ladder: list[EmployeeCaptainPriorityInput] | None | Unset = UNSET
    selection_strategy: CaptainSelectionStrategyEnum | None | Unset = UNSET
    priority_availability: EmployeePriorityAvailabilityEnum | None | Unset = UNSET
    priority_exhaustion: EmployeePriorityExhaustionEnum | None | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    overrun_action: None | StageOverrunActionEnum | Unset = UNSET
    turn_settings: ExecutiveTurnSettingsInput | None | Unset = UNSET
    input_schema: None | str | Unset = UNSET
    result_schema: None | str | Unset = UNSET
    output_checks: list[StageOutputCheckInput] | None | Unset = UNSET
    reason: None | str | Unset = UNSET
    evidence: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.executive_turn_settings_input import ExecutiveTurnSettingsInput  # noqa: PLC0415

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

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

        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        elif isinstance(self.scope, ScopeEnum):
            scope = self.scope.value
        else:
            scope = self.scope

        shared: bool | None | Unset
        if isinstance(self.shared, Unset):
            shared = UNSET
        else:
            shared = self.shared

        prompt_template_name: None | str | Unset
        if isinstance(self.prompt_template_name, Unset):
            prompt_template_name = UNSET
        else:
            prompt_template_name = self.prompt_template_name

        duties: list[str] | None | Unset
        if isinstance(self.duties, Unset):
            duties = UNSET
        elif isinstance(self.duties, list):
            duties = []
            for duties_type_0_item_data in self.duties:
                duties_type_0_item = duties_type_0_item_data.value
                duties.append(duties_type_0_item)

        else:
            duties = self.duties

        default_captain_id: None | str | Unset
        if isinstance(self.default_captain_id, Unset):
            default_captain_id = UNSET
        else:
            default_captain_id = self.default_captain_id

        captain_priorities: list[dict[str, Any]] | None | Unset
        if isinstance(self.captain_priorities, Unset):
            captain_priorities = UNSET
        elif isinstance(self.captain_priorities, list):
            captain_priorities = []
            for captain_priorities_type_0_item_data in self.captain_priorities:
                captain_priorities_type_0_item = captain_priorities_type_0_item_data.to_dict()
                captain_priorities.append(captain_priorities_type_0_item)

        else:
            captain_priorities = self.captain_priorities

        ladder: list[dict[str, Any]] | None | Unset
        if isinstance(self.ladder, Unset):
            ladder = UNSET
        elif isinstance(self.ladder, list):
            ladder = []
            for ladder_type_0_item_data in self.ladder:
                ladder_type_0_item = ladder_type_0_item_data.to_dict()
                ladder.append(ladder_type_0_item)

        else:
            ladder = self.ladder

        selection_strategy: None | str | Unset
        if isinstance(self.selection_strategy, Unset):
            selection_strategy = UNSET
        elif isinstance(self.selection_strategy, CaptainSelectionStrategyEnum):
            selection_strategy = self.selection_strategy.value
        else:
            selection_strategy = self.selection_strategy

        priority_availability: None | str | Unset
        if isinstance(self.priority_availability, Unset):
            priority_availability = UNSET
        elif isinstance(self.priority_availability, EmployeePriorityAvailabilityEnum):
            priority_availability = self.priority_availability.value
        else:
            priority_availability = self.priority_availability

        priority_exhaustion: None | str | Unset
        if isinstance(self.priority_exhaustion, Unset):
            priority_exhaustion = UNSET
        elif isinstance(self.priority_exhaustion, EmployeePriorityExhaustionEnum):
            priority_exhaustion = self.priority_exhaustion.value
        else:
            priority_exhaustion = self.priority_exhaustion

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
        elif isinstance(self.turn_settings, ExecutiveTurnSettingsInput):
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

        output_checks: list[dict[str, Any]] | None | Unset
        if isinstance(self.output_checks, Unset):
            output_checks = UNSET
        elif isinstance(self.output_checks, list):
            output_checks = []
            for output_checks_type_0_item_data in self.output_checks:
                output_checks_type_0_item = output_checks_type_0_item_data.to_dict()
                output_checks.append(output_checks_type_0_item)

        else:
            output_checks = self.output_checks

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        evidence: list[str] | None | Unset
        if isinstance(self.evidence, Unset):
            evidence = UNSET
        elif isinstance(self.evidence, list):
            evidence = self.evidence

        else:
            evidence = self.evidence

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if name is not UNSET:
            field_dict["Name"] = name
        if title is not UNSET:
            field_dict["Title"] = title
        if description is not UNSET:
            field_dict["Description"] = description
        if parent_employee_id is not UNSET:
            field_dict["ParentEmployeeId"] = parent_employee_id
        if owner_user_id is not UNSET:
            field_dict["OwnerUserId"] = owner_user_id
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if shared is not UNSET:
            field_dict["Shared"] = shared
        if prompt_template_name is not UNSET:
            field_dict["PromptTemplateName"] = prompt_template_name
        if duties is not UNSET:
            field_dict["Duties"] = duties
        if default_captain_id is not UNSET:
            field_dict["DefaultCaptainId"] = default_captain_id
        if captain_priorities is not UNSET:
            field_dict["CaptainPriorities"] = captain_priorities
        if ladder is not UNSET:
            field_dict["Ladder"] = ladder
        if selection_strategy is not UNSET:
            field_dict["SelectionStrategy"] = selection_strategy
        if priority_availability is not UNSET:
            field_dict["PriorityAvailability"] = priority_availability
        if priority_exhaustion is not UNSET:
            field_dict["PriorityExhaustion"] = priority_exhaustion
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
        if output_checks is not UNSET:
            field_dict["OutputChecks"] = output_checks
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if evidence is not UNSET:
            field_dict["Evidence"] = evidence

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput  # noqa: PLC0415
        from ..models.executive_turn_settings_input import ExecutiveTurnSettingsInput  # noqa: PLC0415
        from ..models.stage_output_check_input import StageOutputCheckInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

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

        def _parse_scope(data: object) -> None | ScopeEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                scope_type_0 = ScopeEnum(data)

                return scope_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | ScopeEnum | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

        def _parse_shared(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        shared = _parse_shared(d.pop("Shared", UNSET))

        def _parse_prompt_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_name = _parse_prompt_template_name(d.pop("PromptTemplateName", UNSET))

        def _parse_duties(data: object) -> list[DutyEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                duties_type_0 = []
                _duties_type_0 = data
                for duties_type_0_item_data in _duties_type_0:
                    duties_type_0_item = DutyEnum(duties_type_0_item_data)

                    duties_type_0.append(duties_type_0_item)

                return duties_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DutyEnum] | None | Unset, data)

        duties = _parse_duties(d.pop("Duties", UNSET))

        def _parse_default_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        default_captain_id = _parse_default_captain_id(d.pop("DefaultCaptainId", UNSET))

        def _parse_captain_priorities(data: object) -> list[EmployeeCaptainPriorityInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                captain_priorities_type_0 = []
                _captain_priorities_type_0 = data
                for captain_priorities_type_0_item_data in _captain_priorities_type_0:
                    captain_priorities_type_0_item = EmployeeCaptainPriorityInput.from_dict(
                        captain_priorities_type_0_item_data
                    )

                    captain_priorities_type_0.append(captain_priorities_type_0_item)

                return captain_priorities_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[EmployeeCaptainPriorityInput] | None | Unset, data)

        captain_priorities = _parse_captain_priorities(d.pop("CaptainPriorities", UNSET))

        def _parse_ladder(data: object) -> list[EmployeeCaptainPriorityInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                ladder_type_0 = []
                _ladder_type_0 = data
                for ladder_type_0_item_data in _ladder_type_0:
                    ladder_type_0_item = EmployeeCaptainPriorityInput.from_dict(ladder_type_0_item_data)

                    ladder_type_0.append(ladder_type_0_item)

                return ladder_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[EmployeeCaptainPriorityInput] | None | Unset, data)

        ladder = _parse_ladder(d.pop("Ladder", UNSET))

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

        def _parse_priority_availability(data: object) -> EmployeePriorityAvailabilityEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                priority_availability_type_0 = EmployeePriorityAvailabilityEnum(data)

                return priority_availability_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeePriorityAvailabilityEnum | None | Unset, data)

        priority_availability = _parse_priority_availability(d.pop("PriorityAvailability", UNSET))

        def _parse_priority_exhaustion(data: object) -> EmployeePriorityExhaustionEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                priority_exhaustion_type_0 = EmployeePriorityExhaustionEnum(data)

                return priority_exhaustion_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeePriorityExhaustionEnum | None | Unset, data)

        priority_exhaustion = _parse_priority_exhaustion(d.pop("PriorityExhaustion", UNSET))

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

        def _parse_turn_settings(data: object) -> ExecutiveTurnSettingsInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                turn_settings_type_0 = ExecutiveTurnSettingsInput.from_dict(data)

                return turn_settings_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ExecutiveTurnSettingsInput | None | Unset, data)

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

        def _parse_output_checks(data: object) -> list[StageOutputCheckInput] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                output_checks_type_0 = []
                _output_checks_type_0 = data
                for output_checks_type_0_item_data in _output_checks_type_0:
                    output_checks_type_0_item = StageOutputCheckInput.from_dict(output_checks_type_0_item_data)

                    output_checks_type_0.append(output_checks_type_0_item)

                return output_checks_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[StageOutputCheckInput] | None | Unset, data)

        output_checks = _parse_output_checks(d.pop("OutputChecks", UNSET))

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_evidence(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                evidence_type_0 = cast(list[str], data)

                return evidence_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        evidence = _parse_evidence(d.pop("Evidence", UNSET))

        employee_update_request = cls(
            name=name,
            title=title,
            description=description,
            parent_employee_id=parent_employee_id,
            owner_user_id=owner_user_id,
            scope=scope,
            shared=shared,
            prompt_template_name=prompt_template_name,
            duties=duties,
            default_captain_id=default_captain_id,
            captain_priorities=captain_priorities,
            ladder=ladder,
            selection_strategy=selection_strategy,
            priority_availability=priority_availability,
            priority_exhaustion=priority_exhaustion,
            first_response_timeout_ms=first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            overrun_action=overrun_action,
            turn_settings=turn_settings,
            input_schema=input_schema,
            result_schema=result_schema,
            output_checks=output_checks,
            reason=reason,
            evidence=evidence,
        )

        employee_update_request.additional_properties = d
        return employee_update_request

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
