from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ScheduleWakeRequest")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Note",
    "AtUtc",
    "AfterMinutes",
)


@_attrs_define
class ScheduleWakeRequest:
    """
    Attributes:
        employee_id (None | str | Unset):
        note (None | str | Unset):
        at_utc (datetime.datetime | None | Unset):
        after_minutes (int | None | Unset):
    """

    employee_id: None | str | Unset = UNSET
    note: None | str | Unset = UNSET
    at_utc: datetime.datetime | None | Unset = UNSET
    after_minutes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        at_utc: None | str | Unset
        if isinstance(self.at_utc, Unset):
            at_utc = UNSET
        elif isinstance(self.at_utc, datetime.datetime):
            at_utc = utc_text(self.at_utc)
        else:
            at_utc = self.at_utc

        after_minutes: int | None | Unset
        if isinstance(self.after_minutes, Unset):
            after_minutes = UNSET
        else:
            after_minutes = self.after_minutes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if note is not UNSET:
            field_dict["Note"] = note
        if at_utc is not UNSET:
            field_dict["AtUtc"] = at_utc
        if after_minutes is not UNSET:
            field_dict["AfterMinutes"] = after_minutes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        def _parse_at_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                at_utc_type_0 = datetime.datetime.fromisoformat(data)

                return at_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        at_utc = _parse_at_utc(d.pop("AtUtc", UNSET))

        def _parse_after_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        after_minutes = _parse_after_minutes(d.pop("AfterMinutes", UNSET))

        schedule_wake_request = cls(
            employee_id=employee_id,
            note=note,
            at_utc=at_utc,
            after_minutes=after_minutes,
        )

        schedule_wake_request.additional_properties = d
        return schedule_wake_request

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
