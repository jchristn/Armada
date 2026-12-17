from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="EmployeeOverride")

_WIRE_NAMES = camel_names(
    "EmployeeName",
    "Enabled",
    "EmployeeId",
    "Duty",
    "PromptTemplateName",
    "AdditionalInstructions",
)


@_attrs_define
class EmployeeOverride:
    """
    Attributes:
        employee_name (str):
        enabled (bool):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        prompt_template_name (None | str | Unset):
        additional_instructions (None | str | Unset):
    """

    employee_name: str
    enabled: bool
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    prompt_template_name: None | str | Unset = UNSET
    additional_instructions: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_name = self.employee_name

        enabled = self.enabled

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        prompt_template_name: None | str | Unset
        if isinstance(self.prompt_template_name, Unset):
            prompt_template_name = UNSET
        else:
            prompt_template_name = self.prompt_template_name

        additional_instructions: None | str | Unset
        if isinstance(self.additional_instructions, Unset):
            additional_instructions = UNSET
        else:
            additional_instructions = self.additional_instructions

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeName": employee_name,
                "Enabled": enabled,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if prompt_template_name is not UNSET:
            field_dict["PromptTemplateName"] = prompt_template_name
        if additional_instructions is not UNSET:
            field_dict["AdditionalInstructions"] = additional_instructions

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_name = d.pop("EmployeeName")

        enabled = d.pop("Enabled")

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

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

        def _parse_prompt_template_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        prompt_template_name = _parse_prompt_template_name(d.pop("PromptTemplateName", UNSET))

        def _parse_additional_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        additional_instructions = _parse_additional_instructions(d.pop("AdditionalInstructions", UNSET))

        employee_override = cls(
            employee_name=employee_name,
            enabled=enabled,
            employee_id=employee_id,
            duty=duty,
            prompt_template_name=prompt_template_name,
            additional_instructions=additional_instructions,
        )

        employee_override.additional_properties = d
        return employee_override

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
