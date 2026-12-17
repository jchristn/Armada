from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="FleetCategorizationDefaultPrompt")

_WIRE_NAMES = camel_names(
    "TemplateName",
    "Prompt",
    "TimeoutMinutes",
)


@_attrs_define
class FleetCategorizationDefaultPrompt:
    """
    Attributes:
        template_name (str):
        prompt (str):
        timeout_minutes (int):
    """

    template_name: str
    prompt: str
    timeout_minutes: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        template_name = self.template_name

        prompt = self.prompt

        timeout_minutes = self.timeout_minutes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TemplateName": template_name,
                "Prompt": prompt,
                "TimeoutMinutes": timeout_minutes,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        template_name = d.pop("TemplateName")

        prompt = d.pop("Prompt")

        timeout_minutes = d.pop("TimeoutMinutes")

        fleet_categorization_default_prompt = cls(
            template_name=template_name,
            prompt=prompt,
            timeout_minutes=timeout_minutes,
        )

        fleet_categorization_default_prompt.additional_properties = d
        return fleet_categorization_default_prompt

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
