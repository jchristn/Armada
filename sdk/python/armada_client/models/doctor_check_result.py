from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.doctor_check_status_enum import DoctorCheckStatusEnum
from ..wire import camel_names

T = TypeVar("T", bound="DoctorCheckResult")

_WIRE_NAMES = camel_names(
    "Name",
    "Status",
    "Message",
)


@_attrs_define
class DoctorCheckResult:
    """
    Attributes:
        name (str):
        status (DoctorCheckStatusEnum):
        message (str):
    """

    name: str
    status: DoctorCheckStatusEnum
    message: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        status = self.status.value

        message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Status": status,
                "Message": message,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        status = DoctorCheckStatusEnum(d.pop("Status"))

        message = d.pop("Message")

        doctor_check_result = cls(
            name=name,
            status=status,
            message=message,
        )

        doctor_check_result.additional_properties = d
        return doctor_check_result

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
