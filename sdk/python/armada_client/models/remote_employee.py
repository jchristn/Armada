from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee import Employee
    from ..models.remote_agent import RemoteAgent


T = TypeVar("T", bound="RemoteEmployee")

_WIRE_NAMES = camel_names(
    "Employee",
    "Agent",
    "CardChanges",
    "PendingCardHash",
)


@_attrs_define
class RemoteEmployee:
    """
    Attributes:
        employee (Employee):
        agent (RemoteAgent):
        card_changes (list[str]):
        pending_card_hash (None | str | Unset):
    """

    employee: Employee
    agent: RemoteAgent
    card_changes: list[str]
    pending_card_hash: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee = self.employee.to_dict()

        agent = self.agent.to_dict()

        card_changes = self.card_changes

        pending_card_hash: None | str | Unset
        if isinstance(self.pending_card_hash, Unset):
            pending_card_hash = UNSET
        else:
            pending_card_hash = self.pending_card_hash

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Employee": employee,
                "Agent": agent,
                "CardChanges": card_changes,
            }
        )
        if pending_card_hash is not UNSET:
            field_dict["PendingCardHash"] = pending_card_hash

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee import Employee  # noqa: PLC0415
        from ..models.remote_agent import RemoteAgent  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee = Employee.from_dict(d.pop("Employee"))

        agent = RemoteAgent.from_dict(d.pop("Agent"))

        card_changes = cast(list[str], d.pop("CardChanges"))

        def _parse_pending_card_hash(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        pending_card_hash = _parse_pending_card_hash(d.pop("PendingCardHash", UNSET))

        remote_employee = cls(
            employee=employee,
            agent=agent,
            card_changes=card_changes,
            pending_card_hash=pending_card_hash,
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
