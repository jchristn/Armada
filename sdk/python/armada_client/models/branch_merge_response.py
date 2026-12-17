from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BranchMergeResponse")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Source",
    "Target",
    "Merged",
    "Pushed",
)


@_attrs_define
class BranchMergeResponse:
    """
    Attributes:
        vessel_id (str):
        source (str):
        target (str):
        merged (bool):
        pushed (bool):
    """

    vessel_id: str
    source: str
    target: str
    merged: bool
    pushed: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        source = self.source

        target = self.target

        merged = self.merged

        pushed = self.pushed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Source": source,
                "Target": target,
                "Merged": merged,
                "Pushed": pushed,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        source = d.pop("Source")

        target = d.pop("Target")

        merged = d.pop("Merged")

        pushed = d.pop("Pushed")

        branch_merge_response = cls(
            vessel_id=vessel_id,
            source=source,
            target=target,
            merged=merged,
            pushed=pushed,
        )

        branch_merge_response.additional_properties = d
        return branch_merge_response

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
