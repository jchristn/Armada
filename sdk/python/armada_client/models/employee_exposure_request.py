from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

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
        exposure (EmployeeExposureEnum | None | Unset):
    """

    exposure: EmployeeExposureEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        exposure: None | str | Unset
        if isinstance(self.exposure, Unset):
            exposure = UNSET
        elif isinstance(self.exposure, EmployeeExposureEnum):
            exposure = self.exposure.value
        else:
            exposure = self.exposure

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if exposure is not UNSET:
            field_dict["Exposure"] = exposure

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_exposure(data: object) -> EmployeeExposureEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                exposure_type_0 = EmployeeExposureEnum(data)

                return exposure_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(EmployeeExposureEnum | None | Unset, data)

        exposure = _parse_exposure(d.pop("Exposure", UNSET))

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
