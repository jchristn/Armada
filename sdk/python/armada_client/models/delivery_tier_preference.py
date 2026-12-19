from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.delivery_mode_enum import DeliveryModeEnum
from ..models.inbox_tier_enum import InboxTierEnum
from ..wire import camel_names

T = TypeVar("T", bound="DeliveryTierPreference")

_WIRE_NAMES = camel_names(
    "Tier",
    "Mode",
    "IsDefault",
)


@_attrs_define
class DeliveryTierPreference:
    """
    Attributes:
        tier (InboxTierEnum):
        mode (DeliveryModeEnum):
        is_default (bool):
    """

    tier: InboxTierEnum
    mode: DeliveryModeEnum
    is_default: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tier = self.tier.value

        mode = self.mode.value

        is_default = self.is_default

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Tier": tier,
                "Mode": mode,
                "IsDefault": is_default,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        tier = InboxTierEnum(d.pop("Tier"))

        mode = DeliveryModeEnum(d.pop("Mode"))

        is_default = d.pop("IsDefault")

        delivery_tier_preference = cls(
            tier=tier,
            mode=mode,
            is_default=is_default,
        )

        delivery_tier_preference.additional_properties = d
        return delivery_tier_preference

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
