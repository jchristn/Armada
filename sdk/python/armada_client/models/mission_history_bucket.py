from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="MissionHistoryBucket")

_WIRE_NAMES = camel_names(
    "StartUtc",
    "CompleteCount",
    "FailedCount",
    "OtherCount",
    "TotalCount",
)


@_attrs_define
class MissionHistoryBucket:
    """
    Attributes:
        start_utc (datetime.datetime):
        complete_count (int):
        failed_count (int):
        other_count (int):
        total_count (int):
    """

    start_utc: datetime.datetime
    complete_count: int
    failed_count: int
    other_count: int
    total_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        start_utc = utc_text(self.start_utc)

        complete_count = self.complete_count

        failed_count = self.failed_count

        other_count = self.other_count

        total_count = self.total_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "StartUtc": start_utc,
                "CompleteCount": complete_count,
                "FailedCount": failed_count,
                "OtherCount": other_count,
                "TotalCount": total_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        start_utc = datetime.datetime.fromisoformat(d.pop("StartUtc"))

        complete_count = d.pop("CompleteCount")

        failed_count = d.pop("FailedCount")

        other_count = d.pop("OtherCount")

        total_count = d.pop("TotalCount")

        mission_history_bucket = cls(
            start_utc=start_utc,
            complete_count=complete_count,
            failed_count=failed_count,
            other_count=other_count,
            total_count=total_count,
        )

        mission_history_bucket.additional_properties = d
        return mission_history_bucket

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
