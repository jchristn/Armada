from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReviewerBatteryRun")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "EmployeeName",
    "CaptainId",
    "CaptainName",
    "RunId",
    "SkippedReason",
)


@_attrs_define
class ReviewerBatteryRun:
    """
    Attributes:
        employee_id (str):
        employee_name (str):
        captain_id (None | str | Unset):
        captain_name (None | str | Unset):
        run_id (None | str | Unset):
        skipped_reason (None | str | Unset):
    """

    employee_id: str
    employee_name: str
    captain_id: None | str | Unset = UNSET
    captain_name: None | str | Unset = UNSET
    run_id: None | str | Unset = UNSET
    skipped_reason: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        employee_name = self.employee_name

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        captain_name: None | str | Unset
        if isinstance(self.captain_name, Unset):
            captain_name = UNSET
        else:
            captain_name = self.captain_name

        run_id: None | str | Unset
        if isinstance(self.run_id, Unset):
            run_id = UNSET
        else:
            run_id = self.run_id

        skipped_reason: None | str | Unset
        if isinstance(self.skipped_reason, Unset):
            skipped_reason = UNSET
        else:
            skipped_reason = self.skipped_reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
            }
        )
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if captain_name is not UNSET:
            field_dict["CaptainName"] = captain_name
        if run_id is not UNSET:
            field_dict["RunId"] = run_id
        if skipped_reason is not UNSET:
            field_dict["SkippedReason"] = skipped_reason

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_captain_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_name = _parse_captain_name(d.pop("CaptainName", UNSET))

        def _parse_run_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        run_id = _parse_run_id(d.pop("RunId", UNSET))

        def _parse_skipped_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        skipped_reason = _parse_skipped_reason(d.pop("SkippedReason", UNSET))

        reviewer_battery_run = cls(
            employee_id=employee_id,
            employee_name=employee_name,
            captain_id=captain_id,
            captain_name=captain_name,
            run_id=run_id,
            skipped_reason=skipped_reason,
        )

        reviewer_battery_run.additional_properties = d
        return reviewer_battery_run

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
