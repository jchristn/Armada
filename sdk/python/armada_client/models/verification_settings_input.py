from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.tier_rate_settings_input import TierRateSettingsInput


T = TypeVar("T", bound="VerificationSettingsInput")

_WIRE_NAMES = camel_names(
    "MinDetectionRate",
)


@_attrs_define
class VerificationSettingsInput:
    """
    Attributes:
        min_detection_rate (TierRateSettingsInput | Unset):
    """

    min_detection_rate: TierRateSettingsInput | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        min_detection_rate: dict[str, Any] | Unset = UNSET
        if not isinstance(self.min_detection_rate, Unset):
            min_detection_rate = self.min_detection_rate.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if min_detection_rate is not UNSET:
            field_dict["MinDetectionRate"] = min_detection_rate

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tier_rate_settings_input import TierRateSettingsInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _min_detection_rate = d.pop("MinDetectionRate", UNSET)
        min_detection_rate: TierRateSettingsInput | Unset
        if isinstance(_min_detection_rate, Unset):
            min_detection_rate = UNSET
        else:
            min_detection_rate = TierRateSettingsInput.from_dict(_min_detection_rate)

        verification_settings_input = cls(
            min_detection_rate=min_detection_rate,
        )

        verification_settings_input.additional_properties = d
        return verification_settings_input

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
