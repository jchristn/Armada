from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.company_reorganization_step_kind_enum import CompanyReorganizationStepKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="CompanyReorganizationStep")

_WIRE_NAMES = camel_names(
    "Kind",
    "RoleKey",
    "EmployeeName",
    "Done",
    "EmployeeId",
    "NewName",
    "ManagerName",
    "Note",
    "Error",
)


@_attrs_define
class CompanyReorganizationStep:
    """
    Attributes:
        kind (CompanyReorganizationStepKindEnum):
        role_key (str):
        employee_name (str):
        done (bool):
        employee_id (None | str | Unset):
        new_name (None | str | Unset):
        manager_name (None | str | Unset):
        note (None | str | Unset):
        error (None | str | Unset):
    """

    kind: CompanyReorganizationStepKindEnum
    role_key: str
    employee_name: str
    done: bool
    employee_id: None | str | Unset = UNSET
    new_name: None | str | Unset = UNSET
    manager_name: None | str | Unset = UNSET
    note: None | str | Unset = UNSET
    error: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        role_key = self.role_key

        employee_name = self.employee_name

        done = self.done

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        new_name: None | str | Unset
        if isinstance(self.new_name, Unset):
            new_name = UNSET
        else:
            new_name = self.new_name

        manager_name: None | str | Unset
        if isinstance(self.manager_name, Unset):
            manager_name = UNSET
        else:
            manager_name = self.manager_name

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "RoleKey": role_key,
                "EmployeeName": employee_name,
                "Done": done,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if new_name is not UNSET:
            field_dict["NewName"] = new_name
        if manager_name is not UNSET:
            field_dict["ManagerName"] = manager_name
        if note is not UNSET:
            field_dict["Note"] = note
        if error is not UNSET:
            field_dict["Error"] = error

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = CompanyReorganizationStepKindEnum(d.pop("Kind"))

        role_key = d.pop("RoleKey")

        employee_name = d.pop("EmployeeName")

        done = d.pop("Done")

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_new_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        new_name = _parse_new_name(d.pop("NewName", UNSET))

        def _parse_manager_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        manager_name = _parse_manager_name(d.pop("ManagerName", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        company_reorganization_step = cls(
            kind=kind,
            role_key=role_key,
            employee_name=employee_name,
            done=done,
            employee_id=employee_id,
            new_name=new_name,
            manager_name=manager_name,
            note=note,
            error=error,
        )

        company_reorganization_step.additional_properties = d
        return company_reorganization_step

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
