from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.mission_history_bucket import MissionHistoryBucket


T = TypeVar("T", bound="MissionHistorySummaryResult")

_WIRE_NAMES = camel_names(
    "TotalCount",
    "CompleteCount",
    "FailedCount",
    "OtherCount",
    "FromUtc",
    "ToUtc",
    "BucketMinutes",
    "Buckets",
)


@_attrs_define
class MissionHistorySummaryResult:
    """
    Attributes:
        total_count (int):
        complete_count (int):
        failed_count (int):
        other_count (int):
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
        bucket_minutes (int):
        buckets (list[MissionHistoryBucket]):
    """

    total_count: int
    complete_count: int
    failed_count: int
    other_count: int
    from_utc: datetime.datetime
    to_utc: datetime.datetime
    bucket_minutes: int
    buckets: list[MissionHistoryBucket]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        total_count = self.total_count

        complete_count = self.complete_count

        failed_count = self.failed_count

        other_count = self.other_count

        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        bucket_minutes = self.bucket_minutes

        buckets = []
        for buckets_item_data in self.buckets:
            buckets_item = buckets_item_data.to_dict()
            buckets.append(buckets_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TotalCount": total_count,
                "CompleteCount": complete_count,
                "FailedCount": failed_count,
                "OtherCount": other_count,
                "FromUtc": from_utc,
                "ToUtc": to_utc,
                "BucketMinutes": bucket_minutes,
                "Buckets": buckets,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.mission_history_bucket import MissionHistoryBucket  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        total_count = d.pop("TotalCount")

        complete_count = d.pop("CompleteCount")

        failed_count = d.pop("FailedCount")

        other_count = d.pop("OtherCount")

        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        bucket_minutes = d.pop("BucketMinutes")

        buckets = []
        _buckets = d.pop("Buckets")
        for buckets_item_data in _buckets:
            buckets_item = MissionHistoryBucket.from_dict(buckets_item_data)

            buckets.append(buckets_item)

        mission_history_summary_result = cls(
            total_count=total_count,
            complete_count=complete_count,
            failed_count=failed_count,
            other_count=other_count,
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            buckets=buckets,
        )

        mission_history_summary_result.additional_properties = d
        return mission_history_summary_result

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
