from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationSettingsInput")

_WIRE_NAMES = camel_names(
    "ReadingDockIdleMinutes",
)


@_attrs_define
class ConversationSettingsInput:
    """
    Attributes:
        reading_dock_idle_minutes (int | Unset):
    """

    reading_dock_idle_minutes: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        reading_dock_idle_minutes = self.reading_dock_idle_minutes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if reading_dock_idle_minutes is not UNSET:
            field_dict["ReadingDockIdleMinutes"] = reading_dock_idle_minutes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        reading_dock_idle_minutes = d.pop("ReadingDockIdleMinutes", UNSET)

        conversation_settings_input = cls(
            reading_dock_idle_minutes=reading_dock_idle_minutes,
        )

        conversation_settings_input.additional_properties = d
        return conversation_settings_input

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
