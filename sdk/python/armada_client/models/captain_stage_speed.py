from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.stage_duration_observation import StageDurationObservation


T = TypeVar("T", bound="CaptainStageSpeed")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "Window",
    "Employees",
    "Slow",
    "ComputedUtc",
)


@_attrs_define
class CaptainStageSpeed:
    """
    Attributes:
        captain_id (str):
        window (int):
        employees (list[StageDurationObservation]):
        slow (bool):
        computed_utc (datetime.datetime):
    """

    captain_id: str
    window: int
    employees: list[StageDurationObservation]
    slow: bool
    computed_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        window = self.window

        employees = []
        for employees_item_data in self.employees:
            employees_item = employees_item_data.to_dict()
            employees.append(employees_item)

        slow = self.slow

        computed_utc = utc_text(self.computed_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CaptainId": captain_id,
                "Window": window,
                "Employees": employees,
                "Slow": slow,
                "ComputedUtc": computed_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.stage_duration_observation import StageDurationObservation  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId")

        window = d.pop("Window")

        employees = []
        _employees = d.pop("Employees")
        for employees_item_data in _employees:
            employees_item = StageDurationObservation.from_dict(employees_item_data)

            employees.append(employees_item)

        slow = d.pop("Slow")

        computed_utc = datetime.datetime.fromisoformat(d.pop("ComputedUtc"))

        captain_stage_speed = cls(
            captain_id=captain_id,
            window=window,
            employees=employees,
            slow=slow,
            computed_utc=computed_utc,
        )

        captain_stage_speed.additional_properties = d
        return captain_stage_speed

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
