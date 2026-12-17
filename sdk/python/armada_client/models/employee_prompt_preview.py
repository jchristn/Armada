from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="EmployeePromptPreview")

_WIRE_NAMES = camel_names(
    "EmployeeName",
    "BaseTemplateName",
    "EffectiveTemplateName",
    "BasePrompt",
    "EffectivePrompt",
    "IsOverridden",
    "AdditionalInstructions",
)


@_attrs_define
class EmployeePromptPreview:
    """
    Attributes:
        employee_name (str):
        base_template_name (str):
        effective_template_name (str):
        base_prompt (str):
        effective_prompt (str):
        is_overridden (bool):
        additional_instructions (None | str | Unset):
    """

    employee_name: str
    base_template_name: str
    effective_template_name: str
    base_prompt: str
    effective_prompt: str
    is_overridden: bool
    additional_instructions: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_name = self.employee_name

        base_template_name = self.base_template_name

        effective_template_name = self.effective_template_name

        base_prompt = self.base_prompt

        effective_prompt = self.effective_prompt

        is_overridden = self.is_overridden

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
                "BaseTemplateName": base_template_name,
                "EffectiveTemplateName": effective_template_name,
                "BasePrompt": base_prompt,
                "EffectivePrompt": effective_prompt,
                "IsOverridden": is_overridden,
            }
        )
        if additional_instructions is not UNSET:
            field_dict["AdditionalInstructions"] = additional_instructions

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_name = d.pop("EmployeeName")

        base_template_name = d.pop("BaseTemplateName")

        effective_template_name = d.pop("EffectiveTemplateName")

        base_prompt = d.pop("BasePrompt")

        effective_prompt = d.pop("EffectivePrompt")

        is_overridden = d.pop("IsOverridden")

        def _parse_additional_instructions(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        additional_instructions = _parse_additional_instructions(d.pop("AdditionalInstructions", UNSET))

        employee_prompt_preview = cls(
            employee_name=employee_name,
            base_template_name=base_template_name,
            effective_template_name=effective_template_name,
            base_prompt=base_prompt,
            effective_prompt=effective_prompt,
            is_overridden=is_overridden,
            additional_instructions=additional_instructions,
        )

        employee_prompt_preview.additional_properties = d
        return employee_prompt_preview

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
