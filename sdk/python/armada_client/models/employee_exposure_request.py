from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_exposure_enum import EmployeeExposureEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="EmployeeExposureRequest")

_WIRE_NAMES = camel_names(
    "Exposure",
)


@_attrs_define
class EmployeeExposureRequest:
    """
    Attributes:
        exposure (EmployeeExposureEnum | Unset):
    """

    exposure: EmployeeExposureEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        exposure: str | Unset = UNSET
        if not isinstance(self.exposure, Unset):
            exposure = self.exposure.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if exposure is not UNSET:
            field_dict["Exposure"] = exposure

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _exposure = d.pop("Exposure", UNSET)
        exposure: EmployeeExposureEnum | Unset
        if isinstance(_exposure, Unset):
            exposure = UNSET
        else:
            exposure = EmployeeExposureEnum(_exposure)

        employee_exposure_request = cls(
            exposure=exposure,
        )

        employee_exposure_request.additional_properties = d
        return employee_exposure_request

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
