from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.guard_explanation import GuardExplanation


T = TypeVar("T", bound="GuardsInForce")

_WIRE_NAMES = camel_names(
    "Guards",
    "EmployeeId",
    "LineageId",
)


@_attrs_define
class GuardsInForce:
    """
    Attributes:
        guards (list[GuardExplanation]):
        employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
    """

    guards: list[GuardExplanation]
    employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        guards = []
        for guards_item_data in self.guards:
            guards_item = guards_item_data.to_dict()
            guards.append(guards_item)

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Guards": guards,
            }
        )
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.guard_explanation import GuardExplanation  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        guards = []
        _guards = d.pop("Guards")
        for guards_item_data in _guards:
            guards_item = GuardExplanation.from_dict(guards_item_data)

            guards.append(guards_item)

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        guards_in_force = cls(
            guards=guards,
            employee_id=employee_id,
            lineage_id=lineage_id,
        )

        guards_in_force.additional_properties = d
        return guards_in_force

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
