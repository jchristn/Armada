from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.guard_action_enum import GuardActionEnum
from ..models.guard_enum import GuardEnum
from ..wire import camel_names

T = TypeVar("T", bound="HireGuardLine")

_WIRE_NAMES = camel_names(
    "Guard",
    "Enabled",
    "Limit",
    "Used",
    "Passes",
    "Action",
)


@_attrs_define
class HireGuardLine:
    """
    Attributes:
        guard (GuardEnum):
        enabled (bool):
        limit (int):
        used (int):
        passes (bool):
        action (GuardActionEnum):
    """

    guard: GuardEnum
    enabled: bool
    limit: int
    used: int
    passes: bool
    action: GuardActionEnum
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        guard = self.guard.value

        enabled = self.enabled

        limit = self.limit

        used = self.used

        passes = self.passes

        action = self.action.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Guard": guard,
                "Enabled": enabled,
                "Limit": limit,
                "Used": used,
                "Passes": passes,
                "Action": action,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        guard = GuardEnum(d.pop("Guard"))

        enabled = d.pop("Enabled")

        limit = d.pop("Limit")

        used = d.pop("Used")

        passes = d.pop("Passes")

        action = GuardActionEnum(d.pop("Action"))

        hire_guard_line = cls(
            guard=guard,
            enabled=enabled,
            limit=limit,
            used=used,
            passes=passes,
            action=action,
        )

        hire_guard_line.additional_properties = d
        return hire_guard_line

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
