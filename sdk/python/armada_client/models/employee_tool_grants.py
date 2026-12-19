from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_tool_grant import EmployeeToolGrant


T = TypeVar("T", bound="EmployeeToolGrants")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Grants",
)


@_attrs_define
class EmployeeToolGrants:
    """
    Attributes:
        employee_id (str):
        grants (list[EmployeeToolGrant]):
    """

    employee_id: str
    grants: list[EmployeeToolGrant]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        grants = []
        for grants_item_data in self.grants:
            grants_item = grants_item_data.to_dict()
            grants.append(grants_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Grants": grants,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_tool_grant import EmployeeToolGrant  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        grants = []
        _grants = d.pop("Grants")
        for grants_item_data in _grants:
            grants_item = EmployeeToolGrant.from_dict(grants_item_data)

            grants.append(grants_item)

        employee_tool_grants = cls(
            employee_id=employee_id,
            grants=grants,
        )

        employee_tool_grants.additional_properties = d
        return employee_tool_grants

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
