from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_selection_strategy_enum import CaptainSelectionStrategyEnum
from ..models.duty_enum import DutyEnum
from ..models.employee_priority_availability_enum import EmployeePriorityAvailabilityEnum
from ..models.employee_priority_exhaustion_enum import EmployeePriorityExhaustionEnum
from ..models.stage_overrun_action_enum import StageOverrunActionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_captain_priority import EmployeeCaptainPriority
    from ..models.executive_turn_settings import ExecutiveTurnSettings
    from ..models.stage_output_check import StageOutputCheck


T = TypeVar("T", bound="EmployeeDefinition")

_WIRE_NAMES = camel_names(
    "PromptTemplateName",
    "Duties",
    "CaptainPriorities",
    "Ladder",
    "PriorityAvailability",
    "PriorityExhaustion",
    "Description",
    "PromptTemplateContent",
    "DefaultCaptainId",
    "SelectionStrategy",
    "FirstResponseTimeoutMs",
    "StageBudgetMinutes",
    "OverrunAction",
    "TurnSettings",
    "InputSchema",
    "ResultSchema",
    "OutputChecks",
)


@_attrs_define
class EmployeeDefinition:
    """
    Attributes:
        prompt_template_name (str):
        duties (list[DutyEnum]):
        captain_priorities (list[EmployeeCaptainPriority]):
        ladder (list[EmployeeCaptainPriority]):
        priority_availability (EmployeePriorityAvailabilityEnum):
        priority_exhaustion (EmployeePriorityExhaustionEnum):
        description (None | str | Unset):
        prompt_template_content (None | str | Unset):
        default_captain_id (None | str | Unset):
        selection_strategy (CaptainSelectionStrategyEnum | None | Unset):
        first_response_timeout_ms (int | None | Unset):
        stage_budget_minutes (int | None | Unset):
        overrun_action (None | StageOverrunActionEnum | Unset):
        turn_settings (ExecutiveTurnSettings | None | Unset):
        input_schema (None | str | Unset):
        result_schema (None | str | Unset):
        output_checks (list[StageOutputCheck] | None | Unset):
    """

    prompt_template_name: str
    duties: list[DutyEnum]
    captain_priorities: list[EmployeeCaptainPriority]
    ladder: list[EmployeeCaptainPriority]
    priority_availability: EmployeePriorityAvailabilityEnum
    priority_exhaustion: EmployeePriorityExhaustionEnum
    description: None | str | Unset = UNSET
    prompt_template_content: None | str | Unset = UNSET
    default_captain_id: None | str | Unset = UNSET
    selection_strategy: CaptainSelectionStrategyEnum | None | Unset = UNSET
    first_response_timeout_ms: int | None | Unset = UNSET
    stage_budget_minutes: int | None | Unset = UNSET
    overrun_action: None | StageOverrunActionEnum | Unset = UNSET
    turn_settings: ExecutiveTurnSettings | None | Unset = UNSET
    input_schema: None | str | Unset = UNSET
    result_schema: None | str | Unset = UNSET
    output_checks: list[StageOutputCheck] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.executive_turn_settings import ExecutiveTurnSettings  # noqa: PLC0415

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

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        prompt_template_content: None | str | Unset
        if isinstance(self.prompt_template_content, Unset):
            prompt_template_content = UNSET
        else:
            prompt_template_content = self.prompt_template_content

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PromptTemplateName": prompt_template_name,
                "Duties": duties,
                "CaptainPriorities": captain_priorities,
                "Ladder": ladder,
                "PriorityAvailability": priority_availability,
                "PriorityExhaustion": priority_exhaustion,
            }
        )
        if description is not UNSET:
            field_dict["Description"] = description
        if prompt_template_content is not UNSET:
            field_dict["PromptTemplateContent"] = prompt_template_content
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
        if output_checks is not UNSET:
            field_dict["OutputChecks"] = output_checks

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority import EmployeeCaptainPriority  # noqa: PLC0415
        from ..models.executive_turn_settings import ExecutiveTurnSettings  # noqa: PLC0415
        from ..models.stage_output_check import StageOutputCheck  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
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

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        def _parse_prompt_template_content(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_content = _parse_prompt_template_content(d.pop("PromptTemplateContent", UNSET))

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

        def _parse_output_checks(data: object) -> list[StageOutputCheck] | None | Unset:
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
                    output_checks_type_0_item = StageOutputCheck.from_dict(output_checks_type_0_item_data)

                    output_checks_type_0.append(output_checks_type_0_item)

                return output_checks_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[StageOutputCheck] | None | Unset, data)

        output_checks = _parse_output_checks(d.pop("OutputChecks", UNSET))

        employee_definition = cls(
            prompt_template_name=prompt_template_name,
            duties=duties,
            captain_priorities=captain_priorities,
            ladder=ladder,
            priority_availability=priority_availability,
            priority_exhaustion=priority_exhaustion,
            description=description,
            prompt_template_content=prompt_template_content,
            default_captain_id=default_captain_id,
            selection_strategy=selection_strategy,
            first_response_timeout_ms=first_response_timeout_ms,
            stage_budget_minutes=stage_budget_minutes,
            overrun_action=overrun_action,
            turn_settings=turn_settings,
            input_schema=input_schema,
            result_schema=result_schema,
            output_checks=output_checks,
        )

        employee_definition.additional_properties = d
        return employee_definition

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
