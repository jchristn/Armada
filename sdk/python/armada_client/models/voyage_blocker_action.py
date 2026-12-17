from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.voyage_blocker_action_enum import VoyageBlockerActionEnum
from ..wire import camel_names

T = TypeVar("T", bound="VoyageBlockerAction")

_WIRE_NAMES = camel_names(
    "Kind",
    "Method",
    "Path",
    "Summary",
)


@_attrs_define
class VoyageBlockerAction:
    """
    Attributes:
        kind (VoyageBlockerActionEnum):
        method (str):
        path (str):
        summary (str):
    """

    kind: VoyageBlockerActionEnum
    method: str
    path: str
    summary: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        method = self.method

        path = self.path

        summary = self.summary

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Method": method,
                "Path": path,
                "Summary": summary,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = VoyageBlockerActionEnum(d.pop("Kind"))

        method = d.pop("Method")

        path = d.pop("Path")

        summary = d.pop("Summary")

        voyage_blocker_action = cls(
            kind=kind,
            method=method,
            path=path,
            summary=summary,
        )

        voyage_blocker_action.additional_properties = d
        return voyage_blocker_action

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
