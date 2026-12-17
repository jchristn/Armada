from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..models.employee_priority_availability_enum import EmployeePriorityAvailabilityEnum
from ..models.employee_priority_exhaustion_enum import EmployeePriorityExhaustionEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.employee_priority_match import EmployeePriorityMatch


T = TypeVar("T", bound="EmployeePriorityPreview")

_WIRE_NAMES = camel_names(
    "Duty",
    "Unsaved",
    "PriorityAvailability",
    "PriorityExhaustion",
    "GeneralFallback",
    "CaptainCount",
    "EvaluatedUtc",
    "Priorities",
    "EmployeeId",
    "EmployeeName",
    "SelectedIndex",
)


@_attrs_define
class EmployeePriorityPreview:
    """
    Attributes:
        duty (DutyEnum):
        unsaved (bool):
        priority_availability (EmployeePriorityAvailabilityEnum):
        priority_exhaustion (EmployeePriorityExhaustionEnum):
        general_fallback (bool):
        captain_count (int):
        evaluated_utc (datetime.datetime):
        priorities (list[EmployeePriorityMatch]):
        employee_id (None | str | Unset):
        employee_name (None | str | Unset):
        selected_index (int | None | Unset):
    """

    duty: DutyEnum
    unsaved: bool
    priority_availability: EmployeePriorityAvailabilityEnum
    priority_exhaustion: EmployeePriorityExhaustionEnum
    general_fallback: bool
    captain_count: int
    evaluated_utc: datetime.datetime
    priorities: list[EmployeePriorityMatch]
    employee_id: None | str | Unset = UNSET
    employee_name: None | str | Unset = UNSET
    selected_index: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        duty = self.duty.value

        unsaved = self.unsaved

        priority_availability = self.priority_availability.value

        priority_exhaustion = self.priority_exhaustion.value

        general_fallback = self.general_fallback

        captain_count = self.captain_count

        evaluated_utc = utc_text(self.evaluated_utc)

        priorities = []
        for priorities_item_data in self.priorities:
            priorities_item = priorities_item_data.to_dict()
            priorities.append(priorities_item)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        selected_index: int | None | Unset
        if isinstance(self.selected_index, Unset):
            selected_index = UNSET
        else:
            selected_index = self.selected_index

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Duty": duty,
                "Unsaved": unsaved,
                "PriorityAvailability": priority_availability,
                "PriorityExhaustion": priority_exhaustion,
                "GeneralFallback": general_fallback,
                "CaptainCount": captain_count,
                "EvaluatedUtc": evaluated_utc,
                "Priorities": priorities,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if selected_index is not UNSET:
            field_dict["SelectedIndex"] = selected_index

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_priority_match import EmployeePriorityMatch  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        duty = DutyEnum(d.pop("Duty"))

        unsaved = d.pop("Unsaved")

        priority_availability = EmployeePriorityAvailabilityEnum(d.pop("PriorityAvailability"))

        priority_exhaustion = EmployeePriorityExhaustionEnum(d.pop("PriorityExhaustion"))

        general_fallback = d.pop("GeneralFallback")

        captain_count = d.pop("CaptainCount")

        evaluated_utc = datetime.datetime.fromisoformat(d.pop("EvaluatedUtc"))

        priorities = []
        _priorities = d.pop("Priorities")
        for priorities_item_data in _priorities:
            priorities_item = EmployeePriorityMatch.from_dict(priorities_item_data)

            priorities.append(priorities_item)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_selected_index(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        selected_index = _parse_selected_index(d.pop("SelectedIndex", UNSET))

        employee_priority_preview = cls(
            duty=duty,
            unsaved=unsaved,
            priority_availability=priority_availability,
            priority_exhaustion=priority_exhaustion,
            general_fallback=general_fallback,
            captain_count=captain_count,
            evaluated_utc=evaluated_utc,
            priorities=priorities,
            employee_id=employee_id,
            employee_name=employee_name,
            selected_index=selected_index,
        )

        employee_priority_preview.additional_properties = d
        return employee_priority_preview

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
