from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="HarborEmployeeMetrics")

_WIRE_NAMES = camel_names(
    "EmployeeName",
    "IsUnattributed",
    "IsOther",
    "EmployeeCount",
    "JobCount",
    "Running",
    "SeatMs",
    "PeakSeats",
    "AverageSeatsByBucket",
    "TokenRecordCount",
    "EstimatedCount",
    "InputTokens",
    "OutputTokens",
    "CachedTokens",
    "TotalTokens",
    "TotalTokensByBucket",
    "FirstOutputCount",
    "FirstOutputMedianMsByBucket",
    "EmployeeId",
    "FirstOutputMedianMs",
    "FirstOutputP95Ms",
)


@_attrs_define
class HarborEmployeeMetrics:
    """
    Attributes:
        employee_name (str):
        is_unattributed (bool):
        is_other (bool):
        employee_count (int):
        job_count (int):
        running (int):
        seat_ms (int):
        peak_seats (int):
        average_seats_by_bucket (list[float]):
        token_record_count (int):
        estimated_count (int):
        input_tokens (int):
        output_tokens (int):
        cached_tokens (int):
        total_tokens (int):
        total_tokens_by_bucket (list[int]):
        first_output_count (int):
        first_output_median_ms_by_bucket (list[int | None]):
        employee_id (None | str | Unset):
        first_output_median_ms (int | None | Unset):
        first_output_p95_ms (int | None | Unset):
    """

    employee_name: str
    is_unattributed: bool
    is_other: bool
    employee_count: int
    job_count: int
    running: int
    seat_ms: int
    peak_seats: int
    average_seats_by_bucket: list[float]
    token_record_count: int
    estimated_count: int
    input_tokens: int
    output_tokens: int
    cached_tokens: int
    total_tokens: int
    total_tokens_by_bucket: list[int]
    first_output_count: int
    first_output_median_ms_by_bucket: list[int | None]
    employee_id: None | str | Unset = UNSET
    first_output_median_ms: int | None | Unset = UNSET
    first_output_p95_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_name = self.employee_name

        is_unattributed = self.is_unattributed

        is_other = self.is_other

        employee_count = self.employee_count

        job_count = self.job_count

        running = self.running

        seat_ms = self.seat_ms

        peak_seats = self.peak_seats

        average_seats_by_bucket = self.average_seats_by_bucket

        token_record_count = self.token_record_count

        estimated_count = self.estimated_count

        input_tokens = self.input_tokens

        output_tokens = self.output_tokens

        cached_tokens = self.cached_tokens

        total_tokens = self.total_tokens

        total_tokens_by_bucket = self.total_tokens_by_bucket

        first_output_count = self.first_output_count

        first_output_median_ms_by_bucket = []
        for first_output_median_ms_by_bucket_item_data in self.first_output_median_ms_by_bucket:
            first_output_median_ms_by_bucket_item: int | None
            first_output_median_ms_by_bucket_item = first_output_median_ms_by_bucket_item_data
            first_output_median_ms_by_bucket.append(first_output_median_ms_by_bucket_item)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeName": employee_name,
                "IsUnattributed": is_unattributed,
                "IsOther": is_other,
                "EmployeeCount": employee_count,
                "JobCount": job_count,
                "Running": running,
                "SeatMs": seat_ms,
                "PeakSeats": peak_seats,
                "AverageSeatsByBucket": average_seats_by_bucket,
                "TokenRecordCount": token_record_count,
                "EstimatedCount": estimated_count,
                "InputTokens": input_tokens,
                "OutputTokens": output_tokens,
                "CachedTokens": cached_tokens,
                "TotalTokens": total_tokens,
                "TotalTokensByBucket": total_tokens_by_bucket,
                "FirstOutputCount": first_output_count,
                "FirstOutputMedianMsByBucket": first_output_median_ms_by_bucket,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if first_output_median_ms is not UNSET:
            field_dict["FirstOutputMedianMs"] = first_output_median_ms
        if first_output_p95_ms is not UNSET:
            field_dict["FirstOutputP95Ms"] = first_output_p95_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_name = d.pop("EmployeeName")

        is_unattributed = d.pop("IsUnattributed")

        is_other = d.pop("IsOther")

        employee_count = d.pop("EmployeeCount")

        job_count = d.pop("JobCount")

        running = d.pop("Running")

        seat_ms = d.pop("SeatMs")

        peak_seats = d.pop("PeakSeats")

        average_seats_by_bucket = cast(list[float], d.pop("AverageSeatsByBucket"))

        token_record_count = d.pop("TokenRecordCount")

        estimated_count = d.pop("EstimatedCount")

        input_tokens = d.pop("InputTokens")

        output_tokens = d.pop("OutputTokens")

        cached_tokens = d.pop("CachedTokens")

        total_tokens = d.pop("TotalTokens")

        total_tokens_by_bucket = cast(list[int], d.pop("TotalTokensByBucket"))

        first_output_count = d.pop("FirstOutputCount")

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

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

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

        harbor_employee_metrics = cls(
            employee_name=employee_name,
            is_unattributed=is_unattributed,
            is_other=is_other,
            employee_count=employee_count,
            job_count=job_count,
            running=running,
            seat_ms=seat_ms,
            peak_seats=peak_seats,
            average_seats_by_bucket=average_seats_by_bucket,
            token_record_count=token_record_count,
            estimated_count=estimated_count,
            input_tokens=input_tokens,
            output_tokens=output_tokens,
            cached_tokens=cached_tokens,
            total_tokens=total_tokens,
            total_tokens_by_bucket=total_tokens_by_bucket,
            first_output_count=first_output_count,
            first_output_median_ms_by_bucket=first_output_median_ms_by_bucket,
            employee_id=employee_id,
            first_output_median_ms=first_output_median_ms,
            first_output_p95_ms=first_output_p95_ms,
        )

        harbor_employee_metrics.additional_properties = d
        return harbor_employee_metrics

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
