from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxVersionCount")

_WIRE_NAMES = camel_names(
    "ArmadaVersion",
    "Count",
    "OpenCount",
    "ArmadaFixedCount",
    "FirstSeenUtc",
    "LastSeenUtc",
)


@_attrs_define
class BlackBoxVersionCount:
    """
    Attributes:
        armada_version (str):
        count (int):
        open_count (int):
        armada_fixed_count (int):
        first_seen_utc (datetime.datetime):
        last_seen_utc (datetime.datetime):
    """

    armada_version: str
    count: int
    open_count: int
    armada_fixed_count: int
    first_seen_utc: datetime.datetime
    last_seen_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        armada_version = self.armada_version

        count = self.count

        open_count = self.open_count

        armada_fixed_count = self.armada_fixed_count

        first_seen_utc = utc_text(self.first_seen_utc)

        last_seen_utc = utc_text(self.last_seen_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ArmadaVersion": armada_version,
                "Count": count,
                "OpenCount": open_count,
                "ArmadaFixedCount": armada_fixed_count,
                "FirstSeenUtc": first_seen_utc,
                "LastSeenUtc": last_seen_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        armada_version = d.pop("ArmadaVersion")

        count = d.pop("Count")

        open_count = d.pop("OpenCount")

        armada_fixed_count = d.pop("ArmadaFixedCount")

        first_seen_utc = datetime.datetime.fromisoformat(d.pop("FirstSeenUtc"))

        last_seen_utc = datetime.datetime.fromisoformat(d.pop("LastSeenUtc"))

        black_box_version_count = cls(
            armada_version=armada_version,
            count=count,
            open_count=open_count,
            armada_fixed_count=armada_fixed_count,
            first_seen_utc=first_seen_utc,
            last_seen_utc=last_seen_utc,
        )

        black_box_version_count.additional_properties = d
        return black_box_version_count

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
