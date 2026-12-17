from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="HarborRoundTripBucket")

_WIRE_NAMES = camel_names(
    "BucketStartUtc",
    "HeartbeatCount",
    "SampleCount",
    "AverageMs",
    "MaxMs",
)


@_attrs_define
class HarborRoundTripBucket:
    """
    Attributes:
        bucket_start_utc (datetime.datetime):
        heartbeat_count (int):
        sample_count (int):
        average_ms (float | None | Unset):
        max_ms (int | None | Unset):
    """

    bucket_start_utc: datetime.datetime
    heartbeat_count: int
    sample_count: int
    average_ms: float | None | Unset = UNSET
    max_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        bucket_start_utc = utc_text(self.bucket_start_utc)

        heartbeat_count = self.heartbeat_count

        sample_count = self.sample_count

        average_ms: float | None | Unset
        if isinstance(self.average_ms, Unset):
            average_ms = UNSET
        else:
            average_ms = self.average_ms

        max_ms: int | None | Unset
        if isinstance(self.max_ms, Unset):
            max_ms = UNSET
        else:
            max_ms = self.max_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BucketStartUtc": bucket_start_utc,
                "HeartbeatCount": heartbeat_count,
                "SampleCount": sample_count,
            }
        )
        if average_ms is not UNSET:
            field_dict["AverageMs"] = average_ms
        if max_ms is not UNSET:
            field_dict["MaxMs"] = max_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        bucket_start_utc = datetime.datetime.fromisoformat(d.pop("BucketStartUtc"))

        heartbeat_count = d.pop("HeartbeatCount")

        sample_count = d.pop("SampleCount")

        def _parse_average_ms(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        average_ms = _parse_average_ms(d.pop("AverageMs", UNSET))

        def _parse_max_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_ms = _parse_max_ms(d.pop("MaxMs", UNSET))

        harbor_round_trip_bucket = cls(
            bucket_start_utc=bucket_start_utc,
            heartbeat_count=heartbeat_count,
            sample_count=sample_count,
            average_ms=average_ms,
            max_ms=max_ms,
        )

        harbor_round_trip_bucket.additional_properties = d
        return harbor_round_trip_bucket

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
