from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StageDurationObservation")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "EmployeeName",
    "Samples",
    "Ranked",
    "Slow",
    "EmployeeId",
    "Duty",
    "P50Ms",
    "P95Ms",
    "FleetMedianMs",
)


@_attrs_define
class StageDurationObservation:
    """
    Attributes:
        captain_id (str):
        employee_name (str):
        samples (int):
        ranked (bool):
        slow (bool):
        employee_id (None | str | Unset):
        duty (DutyEnum | None | Unset):
        p50_ms (int | None | Unset):
        p95_ms (int | None | Unset):
        fleet_median_ms (int | None | Unset):
    """

    captain_id: str
    employee_name: str
    samples: int
    ranked: bool
    slow: bool
    employee_id: None | str | Unset = UNSET
    duty: DutyEnum | None | Unset = UNSET
    p50_ms: int | None | Unset = UNSET
    p95_ms: int | None | Unset = UNSET
    fleet_median_ms: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        employee_name = self.employee_name

        samples = self.samples

        ranked = self.ranked

        slow = self.slow

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

        p50_ms: int | None | Unset
        if isinstance(self.p50_ms, Unset):
            p50_ms = UNSET
        else:
            p50_ms = self.p50_ms

        p95_ms: int | None | Unset
        if isinstance(self.p95_ms, Unset):
            p95_ms = UNSET
        else:
            p95_ms = self.p95_ms

        fleet_median_ms: int | None | Unset
        if isinstance(self.fleet_median_ms, Unset):
            fleet_median_ms = UNSET
        else:
            fleet_median_ms = self.fleet_median_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CaptainId": captain_id,
                "EmployeeName": employee_name,
                "Samples": samples,
                "Ranked": ranked,
                "Slow": slow,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if p50_ms is not UNSET:
            field_dict["P50Ms"] = p50_ms
        if p95_ms is not UNSET:
            field_dict["P95Ms"] = p95_ms
        if fleet_median_ms is not UNSET:
            field_dict["FleetMedianMs"] = fleet_median_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId")

        employee_name = d.pop("EmployeeName")

        samples = d.pop("Samples")

        ranked = d.pop("Ranked")

        slow = d.pop("Slow")

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

        def _parse_p50_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        p50_ms = _parse_p50_ms(d.pop("P50Ms", UNSET))

        def _parse_p95_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        p95_ms = _parse_p95_ms(d.pop("P95Ms", UNSET))

        def _parse_fleet_median_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        fleet_median_ms = _parse_fleet_median_ms(d.pop("FleetMedianMs", UNSET))

        stage_duration_observation = cls(
            captain_id=captain_id,
            employee_name=employee_name,
            samples=samples,
            ranked=ranked,
            slow=slow,
            employee_id=employee_id,
            duty=duty,
            p50_ms=p50_ms,
            p95_ms=p95_ms,
            fleet_median_ms=fleet_median_ms,
        )

        stage_duration_observation.additional_properties = d
        return stage_duration_observation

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
