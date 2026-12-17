from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RequestHistorySummaryBucket")

_WIRE_NAMES = camel_names(
    "BucketStartUtc",
    "BucketEndUtc",
    "TotalCount",
    "SuccessCount",
    "FailureCount",
    "AverageDurationMs",
)


@_attrs_define
class RequestHistorySummaryBucket:
    """
    Attributes:
        bucket_start_utc (datetime.datetime):
        bucket_end_utc (datetime.datetime):
        total_count (int):
        success_count (int):
        failure_count (int):
        average_duration_ms (float):
    """

    bucket_start_utc: datetime.datetime
    bucket_end_utc: datetime.datetime
    total_count: int
    success_count: int
    failure_count: int
    average_duration_ms: float
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        bucket_start_utc = utc_text(self.bucket_start_utc)

        bucket_end_utc = utc_text(self.bucket_end_utc)

        total_count = self.total_count

        success_count = self.success_count

        failure_count = self.failure_count

        average_duration_ms = self.average_duration_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BucketStartUtc": bucket_start_utc,
                "BucketEndUtc": bucket_end_utc,
                "TotalCount": total_count,
                "SuccessCount": success_count,
                "FailureCount": failure_count,
                "AverageDurationMs": average_duration_ms,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_start_utc = datetime.datetime.fromisoformat(d.pop("BucketStartUtc"))

        bucket_end_utc = datetime.datetime.fromisoformat(d.pop("BucketEndUtc"))

        total_count = d.pop("TotalCount")

        success_count = d.pop("SuccessCount")

        failure_count = d.pop("FailureCount")

        average_duration_ms = d.pop("AverageDurationMs")

        request_history_summary_bucket = cls(
            bucket_start_utc=bucket_start_utc,
            bucket_end_utc=bucket_end_utc,
            total_count=total_count,
            success_count=success_count,
            failure_count=failure_count,
            average_duration_ms=average_duration_ms,
        )

        request_history_summary_bucket.additional_properties = d
        return request_history_summary_bucket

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
