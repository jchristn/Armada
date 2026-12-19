from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="TierRateSettingsInput")

_WIRE_NAMES = camel_names(
    "Economy",
    "Standard",
    "Premium",
)


@_attrs_define
class TierRateSettingsInput:
    """
    Attributes:
        economy (float | None | Unset):
        standard (float | None | Unset):
        premium (float | None | Unset):
    """

    economy: float | None | Unset = UNSET
    standard: float | None | Unset = UNSET
    premium: float | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        economy: float | None | Unset
        if isinstance(self.economy, Unset):
            economy = UNSET
        else:
            economy = self.economy

        standard: float | None | Unset
        if isinstance(self.standard, Unset):
            standard = UNSET
        else:
            standard = self.standard

        premium: float | None | Unset
        if isinstance(self.premium, Unset):
            premium = UNSET
        else:
            premium = self.premium

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if economy is not UNSET:
            field_dict["Economy"] = economy
        if standard is not UNSET:
            field_dict["Standard"] = standard
        if premium is not UNSET:
            field_dict["Premium"] = premium

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_economy(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        economy = _parse_economy(d.pop("Economy", UNSET))

        def _parse_standard(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        standard = _parse_standard(d.pop("Standard", UNSET))

        def _parse_premium(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        premium = _parse_premium(d.pop("Premium", UNSET))

        tier_rate_settings_input = cls(
            economy=economy,
            standard=standard,
            premium=premium,
        )

        tier_rate_settings_input.additional_properties = d
        return tier_rate_settings_input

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
