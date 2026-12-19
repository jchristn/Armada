from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.delivery_mode_enum import DeliveryModeEnum
from ..models.inbox_tier_enum import InboxTierEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="DeliveryTierPreferenceInput")

_WIRE_NAMES = camel_names(
    "Tier",
    "Mode",
    "IsDefault",
)


@_attrs_define
class DeliveryTierPreferenceInput:
    """
    Attributes:
        tier (InboxTierEnum | Unset):
        mode (DeliveryModeEnum | Unset):
        is_default (bool | Unset):
    """

    tier: InboxTierEnum | Unset = UNSET
    mode: DeliveryModeEnum | Unset = UNSET
    is_default: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tier: str | Unset = UNSET
        if not isinstance(self.tier, Unset):
            tier = self.tier.value

        mode: str | Unset = UNSET
        if not isinstance(self.mode, Unset):
            mode = self.mode.value

        is_default = self.is_default

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if mode is not UNSET:
            field_dict["Mode"] = mode
        if is_default is not UNSET:
            field_dict["IsDefault"] = is_default

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _tier = d.pop("Tier", UNSET)
        tier: InboxTierEnum | Unset
        if isinstance(_tier, Unset):
            tier = UNSET
        else:
            tier = InboxTierEnum(_tier)

        _mode = d.pop("Mode", UNSET)
        mode: DeliveryModeEnum | Unset
        if isinstance(_mode, Unset):
            mode = UNSET
        else:
            mode = DeliveryModeEnum(_mode)

        is_default = d.pop("IsDefault", UNSET)

        delivery_tier_preference_input = cls(
            tier=tier,
            mode=mode,
            is_default=is_default,
        )

        delivery_tier_preference_input.additional_properties = d
        return delivery_tier_preference_input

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
