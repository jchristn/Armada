from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseStartRequest")

_WIRE_NAMES = camel_names(
    "VesselId",
    "EmployeeId",
    "Title",
    "DryRun",
)


@_attrs_define
class ReleaseStartRequest:
    """
    Attributes:
        vessel_id (str | Unset):
        employee_id (None | str | Unset):
        title (None | str | Unset):
        dry_run (bool | Unset):
    """

    vessel_id: str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    title: None | str | Unset = UNSET
    dry_run: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        title: None | str | Unset
        if isinstance(self.title, Unset):
            title = UNSET
        else:
            title = self.title

        dry_run = self.dry_run

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if vessel_id is not UNSET:
            field_dict["VesselId"] = vessel_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if title is not UNSET:
            field_dict["Title"] = title
        if dry_run is not UNSET:
            field_dict["DryRun"] = dry_run

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId", UNSET)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_title(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        title = _parse_title(d.pop("Title", UNSET))

        dry_run = d.pop("DryRun", UNSET)

        release_start_request = cls(
            vessel_id=vessel_id,
            employee_id=employee_id,
            title=title,
            dry_run=dry_run,
        )

        release_start_request.additional_properties = d
        return release_start_request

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
