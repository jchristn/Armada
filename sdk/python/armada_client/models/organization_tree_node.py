from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.report_health_enum import ReportHealthEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee import Employee


T = TypeVar("T", bound="OrganizationTreeNode")

_WIRE_NAMES = camel_names(
    "Employee",
    "Depth",
    "Health",
    "HealthReasons",
    "Reports",
)


@_attrs_define
class OrganizationTreeNode:
    """
    Attributes:
        employee (Employee):
        depth (int):
        health (ReportHealthEnum):
        health_reasons (list[str]):
        reports (list[OrganizationTreeNode]):
    """

    employee: Employee
    depth: int
    health: ReportHealthEnum
    health_reasons: list[str]
    reports: list[OrganizationTreeNode]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee = self.employee.to_dict()

        depth = self.depth

        health = self.health.value

        health_reasons = self.health_reasons

        reports = []
        for reports_item_data in self.reports:
            reports_item = reports_item_data.to_dict()
            reports.append(reports_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Employee": employee,
                "Depth": depth,
                "Health": health,
                "HealthReasons": health_reasons,
                "Reports": reports,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee import Employee  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee = Employee.from_dict(d.pop("Employee"))

        depth = d.pop("Depth")

        health = ReportHealthEnum(d.pop("Health"))

        health_reasons = cast(list[str], d.pop("HealthReasons"))

        reports = []
        _reports = d.pop("Reports")
        for reports_item_data in _reports:
            reports_item = OrganizationTreeNode.from_dict(reports_item_data)

            reports.append(reports_item)

        organization_tree_node = cls(
            employee=employee,
            depth=depth,
            health=health,
            health_reasons=health_reasons,
            reports=reports,
        )

        organization_tree_node.additional_properties = d
        return organization_tree_node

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
