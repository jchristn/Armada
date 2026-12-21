from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="MissionFlowDiff")

_WIRE_NAMES = camel_names(
    "Files",
    "Added",
    "Removed",
)


@_attrs_define
class MissionFlowDiff:
    """
    Attributes:
        files (int):
        added (int):
        removed (int):
    """

    files: int
    added: int
    removed: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        files = self.files

        added = self.added

        removed = self.removed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Files": files,
                "Added": added,
                "Removed": removed,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        files = d.pop("Files")

        added = d.pop("Added")

        removed = d.pop("Removed")

        mission_flow_diff = cls(
            files=files,
            added=added,
            removed=removed,
        )

        mission_flow_diff.additional_properties = d
        return mission_flow_diff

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
