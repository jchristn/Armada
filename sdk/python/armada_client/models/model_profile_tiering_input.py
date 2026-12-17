from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ModelProfileTieringInput")

_WIRE_NAMES = camel_names(
    "Tier",
    "SuggestedTier",
    "SuggestedReason",
    "SuggestedSamples",
    "SuggestedUtc",
)


@_attrs_define
class ModelProfileTieringInput:
    """
    Attributes:
        tier (CaptainTierEnum | None | Unset):
        suggested_tier (CaptainTierEnum | None | Unset):
        suggested_reason (None | str | Unset):
        suggested_samples (int | None | Unset):
        suggested_utc (datetime.datetime | None | Unset):
    """

    tier: CaptainTierEnum | None | Unset = UNSET
    suggested_tier: CaptainTierEnum | None | Unset = UNSET
    suggested_reason: None | str | Unset = UNSET
    suggested_samples: int | None | Unset = UNSET
    suggested_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        suggested_tier: None | str | Unset
        if isinstance(self.suggested_tier, Unset):
            suggested_tier = UNSET
        elif isinstance(self.suggested_tier, CaptainTierEnum):
            suggested_tier = self.suggested_tier.value
        else:
            suggested_tier = self.suggested_tier

        suggested_reason: None | str | Unset
        if isinstance(self.suggested_reason, Unset):
            suggested_reason = UNSET
        else:
            suggested_reason = self.suggested_reason

        suggested_samples: int | None | Unset
        if isinstance(self.suggested_samples, Unset):
            suggested_samples = UNSET
        else:
            suggested_samples = self.suggested_samples

        suggested_utc: None | str | Unset
        if isinstance(self.suggested_utc, Unset):
            suggested_utc = UNSET
        elif isinstance(self.suggested_utc, datetime.datetime):
            suggested_utc = utc_text(self.suggested_utc)
        else:
            suggested_utc = self.suggested_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if suggested_tier is not UNSET:
            field_dict["SuggestedTier"] = suggested_tier
        if suggested_reason is not UNSET:
            field_dict["SuggestedReason"] = suggested_reason
        if suggested_samples is not UNSET:
            field_dict["SuggestedSamples"] = suggested_samples
        if suggested_utc is not UNSET:
            field_dict["SuggestedUtc"] = suggested_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                tier_type_0 = CaptainTierEnum(data)

                return tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        tier = _parse_tier(d.pop("Tier", UNSET))

        def _parse_suggested_tier(data: object) -> CaptainTierEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                suggested_tier_type_0 = CaptainTierEnum(data)

                return suggested_tier_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainTierEnum | None | Unset, data)

        suggested_tier = _parse_suggested_tier(d.pop("SuggestedTier", UNSET))

        def _parse_suggested_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_reason = _parse_suggested_reason(d.pop("SuggestedReason", UNSET))

        def _parse_suggested_samples(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        suggested_samples = _parse_suggested_samples(d.pop("SuggestedSamples", UNSET))

        def _parse_suggested_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                suggested_utc_type_0 = datetime.datetime.fromisoformat(data)

                return suggested_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        suggested_utc = _parse_suggested_utc(d.pop("SuggestedUtc", UNSET))

        model_profile_tiering_input = cls(
            tier=tier,
            suggested_tier=suggested_tier,
            suggested_reason=suggested_reason,
            suggested_samples=suggested_samples,
            suggested_utc=suggested_utc,
        )

        model_profile_tiering_input.additional_properties = d
        return model_profile_tiering_input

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
