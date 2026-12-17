from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="BranchPushResponse")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Branch",
    "Pushed",
)


@_attrs_define
class BranchPushResponse:
    """
    Attributes:
        vessel_id (str):
        branch (str):
        pushed (bool):
    """

    vessel_id: str
    branch: str
    pushed: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        branch = self.branch

        pushed = self.pushed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Branch": branch,
                "Pushed": pushed,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        branch = d.pop("Branch")

        pushed = d.pop("Pushed")

        branch_push_response = cls(
            vessel_id=vessel_id,
            branch=branch,
            pushed=pushed,
        )

        branch_push_response.additional_properties = d
        return branch_push_response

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
