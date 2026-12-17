from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.request_history_summary_bucket import RequestHistorySummaryBucket


T = TypeVar("T", bound="RequestHistorySummaryResult")

_WIRE_NAMES = camel_names(
    "TotalCount",
    "SuccessCount",
    "FailureCount",
    "SuccessRate",
    "AverageDurationMs",
    "BucketMinutes",
    "Buckets",
    "FromUtc",
    "ToUtc",
)


@_attrs_define
class RequestHistorySummaryResult:
    """
    Attributes:
        total_count (int):
        success_count (int):
        failure_count (int):
        success_rate (float):
        average_duration_ms (float):
        bucket_minutes (int):
        buckets (list[RequestHistorySummaryBucket]):
        from_utc (datetime.datetime | None | Unset):
        to_utc (datetime.datetime | None | Unset):
    """

    total_count: int
    success_count: int
    failure_count: int
    success_rate: float
    average_duration_ms: float
    bucket_minutes: int
    buckets: list[RequestHistorySummaryBucket]
    from_utc: datetime.datetime | None | Unset = UNSET
    to_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        total_count = self.total_count

        success_count = self.success_count

        failure_count = self.failure_count

        success_rate = self.success_rate

        average_duration_ms = self.average_duration_ms

        bucket_minutes = self.bucket_minutes

        buckets = []
        for buckets_item_data in self.buckets:
            buckets_item = buckets_item_data.to_dict()
            buckets.append(buckets_item)

        from_utc: None | str | Unset
        if isinstance(self.from_utc, Unset):
            from_utc = UNSET
        elif isinstance(self.from_utc, datetime.datetime):
            from_utc = utc_text(self.from_utc)
        else:
            from_utc = self.from_utc

        to_utc: None | str | Unset
        if isinstance(self.to_utc, Unset):
            to_utc = UNSET
        elif isinstance(self.to_utc, datetime.datetime):
            to_utc = utc_text(self.to_utc)
        else:
            to_utc = self.to_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TotalCount": total_count,
                "SuccessCount": success_count,
                "FailureCount": failure_count,
                "SuccessRate": success_rate,
                "AverageDurationMs": average_duration_ms,
                "BucketMinutes": bucket_minutes,
                "Buckets": buckets,
            }
        )
        if from_utc is not UNSET:
            field_dict["FromUtc"] = from_utc
        if to_utc is not UNSET:
            field_dict["ToUtc"] = to_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.request_history_summary_bucket import RequestHistorySummaryBucket  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        total_count = d.pop("TotalCount")

        success_count = d.pop("SuccessCount")

        failure_count = d.pop("FailureCount")

        success_rate = d.pop("SuccessRate")

        average_duration_ms = d.pop("AverageDurationMs")

        bucket_minutes = d.pop("BucketMinutes")

        buckets = []
        _buckets = d.pop("Buckets")
        for buckets_item_data in _buckets:
            buckets_item = RequestHistorySummaryBucket.from_dict(buckets_item_data)

            buckets.append(buckets_item)

        def _parse_from_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                from_utc_type_0 = datetime.datetime.fromisoformat(data)

                return from_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        from_utc = _parse_from_utc(d.pop("FromUtc", UNSET))

        def _parse_to_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                to_utc_type_0 = datetime.datetime.fromisoformat(data)

                return to_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        to_utc = _parse_to_utc(d.pop("ToUtc", UNSET))

        request_history_summary_result = cls(
            total_count=total_count,
            success_count=success_count,
            failure_count=failure_count,
            success_rate=success_rate,
            average_duration_ms=average_duration_ms,
            bucket_minutes=bucket_minutes,
            buckets=buckets,
            from_utc=from_utc,
            to_utc=to_utc,
        )

        request_history_summary_result.additional_properties = d
        return request_history_summary_result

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
