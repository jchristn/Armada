from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.skill import Skill


T = TypeVar("T", bound="EmployeeSkills")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Attached",
    "Reaching",
)


@_attrs_define
class EmployeeSkills:
    """
    Attributes:
        employee_id (str):
        attached (list[Skill]):
        reaching (list[Skill]):
    """

    employee_id: str
    attached: list[Skill]
    reaching: list[Skill]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        attached = []
        for attached_item_data in self.attached:
            attached_item = attached_item_data.to_dict()
            attached.append(attached_item)

        reaching = []
        for reaching_item_data in self.reaching:
            reaching_item = reaching_item_data.to_dict()
            reaching.append(reaching_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Attached": attached,
                "Reaching": reaching,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.skill import Skill  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        attached = []
        _attached = d.pop("Attached")
        for attached_item_data in _attached:
            attached_item = Skill.from_dict(attached_item_data)

            attached.append(attached_item)

        reaching = []
        _reaching = d.pop("Reaching")
        for reaching_item_data in _reaching:
            reaching_item = Skill.from_dict(reaching_item_data)

            reaching.append(reaching_item)

        employee_skills = cls(
            employee_id=employee_id,
            attached=attached,
            reaching=reaching,
        )

        employee_skills.additional_properties = d
        return employee_skills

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
