from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.runtime_login_status_enum import RuntimeLoginStatusEnum
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginStatusCount")

_WIRE_NAMES = camel_names(
    "Status",
    "Count",
)


@_attrs_define
class RuntimeLoginStatusCount:
    """
    Attributes:
        status (RuntimeLoginStatusEnum):
        count (int):
    """

    status: RuntimeLoginStatusEnum
    count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status.value

        count = self.count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "Count": count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = RuntimeLoginStatusEnum(d.pop("Status"))

        count = d.pop("Count")

        runtime_login_status_count = cls(
            status=status,
            count=count,
        )

        runtime_login_status_count.additional_properties = d
        return runtime_login_status_count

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
