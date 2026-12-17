from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="HarborLaunchSpeed")

_WIRE_NAMES = camel_names(
    "Runtime",
    "JobCount",
    "IsOther",
    "RuntimeCount",
    "FirstOutputCount",
    "DurationCount",
    "FirstOutputMedianMsByBucket",
    "FirstOutputMedianMs",
    "FirstOutputP95Ms",
    "DurationMedianMs",
    "DurationP95Ms",
)


@_attrs_define
class HarborLaunchSpeed:
    """
    Attributes:
        runtime (str):
        job_count (int):
        is_other (bool):
        runtime_count (int):
        first_output_count (int):
        duration_count (int):
        first_output_median_ms_by_bucket (list[int | None]):
        first_output_median_ms (int | None | Unset):
        first_output_p95_ms (int | None | Unset):
        duration_median_ms (int | None | Unset):
        duration_p95_ms (int | None | Unset):
    """

    runtime: str
    job_count: int
    is_other: bool
    runtime_count: int
    first_output_count: int
    duration_count: int
    first_output_median_ms_by_bucket: list[int | None]
    first_output_median_ms: int | None | Unset = UNSET
    first_output_p95_ms: int | None | Unset = UNSET
    duration_median_ms: int | None | Unset = UNSET
    duration_p95_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        runtime = self.runtime

        job_count = self.job_count

        is_other = self.is_other

        runtime_count = self.runtime_count

        first_output_count = self.first_output_count

        duration_count = self.duration_count

        first_output_median_ms_by_bucket = []
        for first_output_median_ms_by_bucket_item_data in self.first_output_median_ms_by_bucket:
            first_output_median_ms_by_bucket_item: int | None
            first_output_median_ms_by_bucket_item = first_output_median_ms_by_bucket_item_data
            first_output_median_ms_by_bucket.append(first_output_median_ms_by_bucket_item)

        first_output_median_ms: int | None | Unset
        if isinstance(self.first_output_median_ms, Unset):
            first_output_median_ms = UNSET
        else:
            first_output_median_ms = self.first_output_median_ms

        first_output_p95_ms: int | None | Unset
        if isinstance(self.first_output_p95_ms, Unset):
            first_output_p95_ms = UNSET
        else:
            first_output_p95_ms = self.first_output_p95_ms

        duration_median_ms: int | None | Unset
        if isinstance(self.duration_median_ms, Unset):
            duration_median_ms = UNSET
        else:
            duration_median_ms = self.duration_median_ms

        duration_p95_ms: int | None | Unset
        if isinstance(self.duration_p95_ms, Unset):
            duration_p95_ms = UNSET
        else:
            duration_p95_ms = self.duration_p95_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Runtime": runtime,
                "JobCount": job_count,
                "IsOther": is_other,
                "RuntimeCount": runtime_count,
                "FirstOutputCount": first_output_count,
                "DurationCount": duration_count,
                "FirstOutputMedianMsByBucket": first_output_median_ms_by_bucket,
            }
        )
        if first_output_median_ms is not UNSET:
            field_dict["FirstOutputMedianMs"] = first_output_median_ms
        if first_output_p95_ms is not UNSET:
            field_dict["FirstOutputP95Ms"] = first_output_p95_ms
        if duration_median_ms is not UNSET:
            field_dict["DurationMedianMs"] = duration_median_ms
        if duration_p95_ms is not UNSET:
            field_dict["DurationP95Ms"] = duration_p95_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        runtime = d.pop("Runtime")

        job_count = d.pop("JobCount")

        is_other = d.pop("IsOther")

        runtime_count = d.pop("RuntimeCount")

        first_output_count = d.pop("FirstOutputCount")

        duration_count = d.pop("DurationCount")

        first_output_median_ms_by_bucket = []
        _first_output_median_ms_by_bucket = d.pop("FirstOutputMedianMsByBucket")
        for first_output_median_ms_by_bucket_item_data in _first_output_median_ms_by_bucket:

            def _parse_first_output_median_ms_by_bucket_item(data: object) -> int | None:
                if data is None:
                    return data
                return cast(int | None, data)

            first_output_median_ms_by_bucket_item = _parse_first_output_median_ms_by_bucket_item(
                first_output_median_ms_by_bucket_item_data
            )

            first_output_median_ms_by_bucket.append(first_output_median_ms_by_bucket_item)

        def _parse_first_output_median_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_output_median_ms = _parse_first_output_median_ms(d.pop("FirstOutputMedianMs", UNSET))

        def _parse_first_output_p95_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_output_p95_ms = _parse_first_output_p95_ms(d.pop("FirstOutputP95Ms", UNSET))

        def _parse_duration_median_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_median_ms = _parse_duration_median_ms(d.pop("DurationMedianMs", UNSET))

        def _parse_duration_p95_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        duration_p95_ms = _parse_duration_p95_ms(d.pop("DurationP95Ms", UNSET))

        harbor_launch_speed = cls(
            runtime=runtime,
            job_count=job_count,
            is_other=is_other,
            runtime_count=runtime_count,
            first_output_count=first_output_count,
            duration_count=duration_count,
            first_output_median_ms_by_bucket=first_output_median_ms_by_bucket,
            first_output_median_ms=first_output_median_ms,
            first_output_p95_ms=first_output_p95_ms,
            duration_median_ms=duration_median_ms,
            duration_p95_ms=duration_p95_ms,
        )

        harbor_launch_speed.additional_properties = d
        return harbor_launch_speed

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
