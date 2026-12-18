from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="LineagePerson")

_WIRE_NAMES = camel_names(
    "UserId",
    "AddedUtc",
)


@_attrs_define
class LineagePerson:
    """
    Attributes:
        user_id (str):
        added_utc (datetime.datetime):
    """

    user_id: str
    added_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        user_id = self.user_id

        added_utc = utc_text(self.added_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "UserId": user_id,
                "AddedUtc": added_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        user_id = d.pop("UserId")

        added_utc = datetime.datetime.fromisoformat(d.pop("AddedUtc"))

        lineage_person = cls(
            user_id=user_id,
            added_utc=added_utc,
        )

        lineage_person.additional_properties = d
        return lineage_person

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
