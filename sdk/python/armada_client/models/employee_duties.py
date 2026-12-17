from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_duty import EmployeeDuty


T = TypeVar("T", bound="EmployeeDuties")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Duties",
)


@_attrs_define
class EmployeeDuties:
    """
    Attributes:
        employee_id (str):
        duties (list[EmployeeDuty]):
    """

    employee_id: str
    duties: list[EmployeeDuty]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        duties = []
        for duties_item_data in self.duties:
            duties_item = duties_item_data.to_dict()
            duties.append(duties_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Duties": duties,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_duty import EmployeeDuty  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        duties = []
        _duties = d.pop("Duties")
        for duties_item_data in _duties:
            duties_item = EmployeeDuty.from_dict(duties_item_data)

            duties.append(duties_item)

        employee_duties = cls(
            employee_id=employee_id,
            duties=duties,
        )

        employee_duties.additional_properties = d
        return employee_duties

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
