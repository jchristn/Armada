from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.tier_rate_settings import TierRateSettings


T = TypeVar("T", bound="VerificationSettings")

_WIRE_NAMES = camel_names(
    "MinDetectionRate",
)


@_attrs_define
class VerificationSettings:
    """
    Attributes:
        min_detection_rate (TierRateSettings):
    """

    min_detection_rate: TierRateSettings
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        min_detection_rate = self.min_detection_rate.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "MinDetectionRate": min_detection_rate,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.tier_rate_settings import TierRateSettings  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        min_detection_rate = TierRateSettings.from_dict(d.pop("MinDetectionRate"))

        verification_settings = cls(
            min_detection_rate=min_detection_rate,
        )

        verification_settings.additional_properties = d
        return verification_settings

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
