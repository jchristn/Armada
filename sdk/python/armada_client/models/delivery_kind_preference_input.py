from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.delivery_mode_enum import DeliveryModeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="DeliveryKindPreferenceInput")

_WIRE_NAMES = camel_names(
    "Kind",
    "Mode",
)


@_attrs_define
class DeliveryKindPreferenceInput:
    """
    Attributes:
        kind (str | Unset):
        mode (DeliveryModeEnum | Unset):
    """

    kind: str | Unset = UNSET
    mode: DeliveryModeEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind

        mode: str | Unset = UNSET
        if not isinstance(self.mode, Unset):
            mode = self.mode.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if mode is not UNSET:
            field_dict["Mode"] = mode

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = d.pop("Kind", UNSET)

        _mode = d.pop("Mode", UNSET)
        mode: DeliveryModeEnum | Unset
        if isinstance(_mode, Unset):
            mode = UNSET
        else:
            mode = DeliveryModeEnum(_mode)

        delivery_kind_preference_input = cls(
            kind=kind,
            mode=mode,
        )

        delivery_kind_preference_input.additional_properties = d
        return delivery_kind_preference_input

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
