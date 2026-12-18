from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_lock import EmployeeLock


T = TypeVar("T", bound="EmployeeLocks")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Locks",
    "LockableFields",
)


@_attrs_define
class EmployeeLocks:
    """
    Attributes:
        employee_id (str):
        locks (list[EmployeeLock]):
        lockable_fields (list[str]):
    """

    employee_id: str
    locks: list[EmployeeLock]
    lockable_fields: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        locks = []
        for locks_item_data in self.locks:
            locks_item = locks_item_data.to_dict()
            locks.append(locks_item)

        lockable_fields = self.lockable_fields

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Locks": locks,
                "LockableFields": lockable_fields,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_lock import EmployeeLock  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        locks = []
        _locks = d.pop("Locks")
        for locks_item_data in _locks:
            locks_item = EmployeeLock.from_dict(locks_item_data)

            locks.append(locks_item)

        lockable_fields = cast(list[str], d.pop("LockableFields"))

        employee_locks = cls(
            employee_id=employee_id,
            locks=locks,
            lockable_fields=lockable_fields,
        )

        employee_locks.additional_properties = d
        return employee_locks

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
