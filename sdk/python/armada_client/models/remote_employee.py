from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee import Employee
    from ..models.remote_agent import RemoteAgent


T = TypeVar("T", bound="RemoteEmployee")

_WIRE_NAMES = camel_names(
    "Employee",
    "Agent",
    "CardChanges",
)


@_attrs_define
class RemoteEmployee:
    """
    Attributes:
        employee (Employee):
        agent (RemoteAgent):
        card_changes (list[str]):
    """

    employee: Employee
    agent: RemoteAgent
    card_changes: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee = self.employee.to_dict()

        agent = self.agent.to_dict()

        card_changes = self.card_changes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Employee": employee,
                "Agent": agent,
                "CardChanges": card_changes,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee import Employee  # noqa: PLC0415
        from ..models.remote_agent import RemoteAgent  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee = Employee.from_dict(d.pop("Employee"))

        agent = RemoteAgent.from_dict(d.pop("Agent"))

        card_changes = cast(list[str], d.pop("CardChanges"))

        remote_employee = cls(
            employee=employee,
            agent=agent,
            card_changes=card_changes,
        )

        remote_employee.additional_properties = d
        return remote_employee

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
