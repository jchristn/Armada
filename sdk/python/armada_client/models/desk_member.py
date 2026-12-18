from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="DeskMember")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Name",
    "Duties",
    "Status",
    "Doing",
    "Incoming",
)


@_attrs_define
class DeskMember:
    """
    Attributes:
        employee_id (str):
        name (str):
        duties (str):
        status (str):
        doing (list[str]):
        incoming (int):
    """

    employee_id: str
    name: str
    duties: str
    status: str
    doing: list[str]
    incoming: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        name = self.name

        duties = self.duties

        status = self.status

        doing = self.doing

        incoming = self.incoming

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Name": name,
                "Duties": duties,
                "Status": status,
                "Doing": doing,
                "Incoming": incoming,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        name = d.pop("Name")

        duties = d.pop("Duties")

        status = d.pop("Status")

        doing = cast(list[str], d.pop("Doing"))

        incoming = d.pop("Incoming")

        desk_member = cls(
            employee_id=employee_id,
            name=name,
            duties=duties,
            status=status,
            doing=doing,
            incoming=incoming,
        )

        desk_member.additional_properties = d
        return desk_member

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
