from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_profile_measured_count import ModelProfileMeasuredCount


T = TypeVar("T", bound="ModelProfileMeasuredEmployee")

_WIRE_NAMES = camel_names(
    "EmployeeName",
    "Packs",
)


@_attrs_define
class ModelProfileMeasuredEmployee:
    """
    Attributes:
        employee_name (str):
        packs (list[ModelProfileMeasuredCount]):
    """

    employee_name: str
    packs: list[ModelProfileMeasuredCount]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_name = self.employee_name

        packs = []
        for packs_item_data in self.packs:
            packs_item = packs_item_data.to_dict()
            packs.append(packs_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeName": employee_name,
                "Packs": packs,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_profile_measured_count import ModelProfileMeasuredCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_name = d.pop("EmployeeName")

        packs = []
        _packs = d.pop("Packs")
        for packs_item_data in _packs:
            packs_item = ModelProfileMeasuredCount.from_dict(packs_item_data)

            packs.append(packs_item)

        model_profile_measured_employee = cls(
            employee_name=employee_name,
            packs=packs,
        )

        model_profile_measured_employee.additional_properties = d
        return model_profile_measured_employee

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
