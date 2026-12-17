from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ConcurrencyBucket")

_WIRE_NAMES = camel_names(
    "BucketStartUtc",
    "Peak",
    "Average",
)


@_attrs_define
class ConcurrencyBucket:
    """
    Attributes:
        bucket_start_utc (datetime.datetime):
        peak (int):
        average (float):
    """

    bucket_start_utc: datetime.datetime
    peak: int
    average: float
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        bucket_start_utc = utc_text(self.bucket_start_utc)

        peak = self.peak

        average = self.average

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BucketStartUtc": bucket_start_utc,
                "Peak": peak,
                "Average": average,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_start_utc = datetime.datetime.fromisoformat(d.pop("BucketStartUtc"))

        peak = d.pop("Peak")

        average = d.pop("Average")

        concurrency_bucket = cls(
            bucket_start_utc=bucket_start_utc,
            peak=peak,
            average=average,
        )

        concurrency_bucket.additional_properties = d
        return concurrency_bucket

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
