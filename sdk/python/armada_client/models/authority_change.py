from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..wire import camel_names

T = TypeVar("T", bound="AuthorityChange")

_WIRE_NAMES = camel_names(
    "ItemId",
    "EmployeeId",
    "EmployeeName",
    "Kind",
    "Reason",
)


@_attrs_define
class AuthorityChange:
    """
    Attributes:
        item_id (str):
        employee_id (str):
        employee_name (str):
        kind (AuthorityKindEnum):
        reason (str):
    """

    item_id: str
    employee_id: str
    employee_name: str
    kind: AuthorityKindEnum
    reason: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        item_id = self.item_id

        employee_id = self.employee_id

        employee_name = self.employee_name

        kind = self.kind.value

        reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ItemId": item_id,
                "EmployeeId": employee_id,
                "EmployeeName": employee_name,
                "Kind": kind,
                "Reason": reason,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        item_id = d.pop("ItemId")

        employee_id = d.pop("EmployeeId")

        employee_name = d.pop("EmployeeName")

        kind = AuthorityKindEnum(d.pop("Kind"))

        reason = d.pop("Reason")

        authority_change = cls(
            item_id=item_id,
            employee_id=employee_id,
            employee_name=employee_name,
            kind=kind,
            reason=reason,
        )

        authority_change.additional_properties = d
        return authority_change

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
