from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="VoyageDeleteResult")

_WIRE_NAMES = camel_names(
    "Status",
    "VoyageId",
    "MissionsDeleted",
)


@_attrs_define
class VoyageDeleteResult:
    """
    Attributes:
        status (str):
        voyage_id (str):
        missions_deleted (int):
    """

    status: str
    voyage_id: str
    missions_deleted: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status

        voyage_id = self.voyage_id

        missions_deleted = self.missions_deleted

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "VoyageId": voyage_id,
                "MissionsDeleted": missions_deleted,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = d.pop("Status")

        voyage_id = d.pop("VoyageId")

        missions_deleted = d.pop("MissionsDeleted")

        voyage_delete_result = cls(
            status=status,
            voyage_id=voyage_id,
            missions_deleted=missions_deleted,
        )

        voyage_delete_result.additional_properties = d
        return voyage_delete_result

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
