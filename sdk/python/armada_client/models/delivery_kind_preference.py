from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.delivery_mode_enum import DeliveryModeEnum
from ..wire import camel_names

T = TypeVar("T", bound="DeliveryKindPreference")

_WIRE_NAMES = camel_names(
    "Kind",
    "Mode",
)


@_attrs_define
class DeliveryKindPreference:
    """
    Attributes:
        kind (str):
        mode (DeliveryModeEnum):
    """

    kind: str
    mode: DeliveryModeEnum
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind

        mode = self.mode.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Mode": mode,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = d.pop("Kind")

        mode = DeliveryModeEnum(d.pop("Mode"))

        delivery_kind_preference = cls(
            kind=kind,
            mode=mode,
        )

        delivery_kind_preference.additional_properties = d
        return delivery_kind_preference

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
