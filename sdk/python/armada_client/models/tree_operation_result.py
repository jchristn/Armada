from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.tree_operation_kind_enum import TreeOperationKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_change import AuthorityChange
    from ..models.employee import Employee


T = TypeVar("T", bound="TreeOperationResult")

_WIRE_NAMES = camel_names(
    "Kind",
    "AuthorityRevoked",
    "ReportsMoved",
    "InboxItemsClosed",
    "Employee",
)


@_attrs_define
class TreeOperationResult:
    """
    Attributes:
        kind (TreeOperationKindEnum):
        authority_revoked (list[AuthorityChange]):
        reports_moved (list[str]):
        inbox_items_closed (int):
        employee (Employee | None | Unset):
    """

    kind: TreeOperationKindEnum
    authority_revoked: list[AuthorityChange]
    reports_moved: list[str]
    inbox_items_closed: int
    employee: Employee | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.employee import Employee  # noqa: PLC0415

        kind = self.kind.value

        authority_revoked = []
        for authority_revoked_item_data in self.authority_revoked:
            authority_revoked_item = authority_revoked_item_data.to_dict()
            authority_revoked.append(authority_revoked_item)

        reports_moved = self.reports_moved

        inbox_items_closed = self.inbox_items_closed

        employee: dict[str, Any] | None | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        elif isinstance(self.employee, Employee):
            employee = self.employee.to_dict()
        else:
            employee = self.employee

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "AuthorityRevoked": authority_revoked,
                "ReportsMoved": reports_moved,
                "InboxItemsClosed": inbox_items_closed,
            }
        )
        if employee is not UNSET:
            field_dict["Employee"] = employee

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_change import AuthorityChange  # noqa: PLC0415
        from ..models.employee import Employee  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = TreeOperationKindEnum(d.pop("Kind"))

        authority_revoked = []
        _authority_revoked = d.pop("AuthorityRevoked")
        for authority_revoked_item_data in _authority_revoked:
            authority_revoked_item = AuthorityChange.from_dict(authority_revoked_item_data)

            authority_revoked.append(authority_revoked_item)

        reports_moved = cast(list[str], d.pop("ReportsMoved"))

        inbox_items_closed = d.pop("InboxItemsClosed")

        def _parse_employee(data: object) -> Employee | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                employee_type_0 = Employee.from_dict(data)

                return employee_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(Employee | None | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        tree_operation_result = cls(
            kind=kind,
            authority_revoked=authority_revoked,
            reports_moved=reports_moved,
            inbox_items_closed=inbox_items_closed,
            employee=employee,
        )

        tree_operation_result.additional_properties = d
        return tree_operation_result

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
