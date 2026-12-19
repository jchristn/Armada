from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_tier_enum import CaptainTierEnum
from ..models.duty_enum import DutyEnum
from ..models.size_band_enum import SizeBandEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="FirstPassRate")

_WIRE_NAMES = camel_names(
    "EmployeeId",
    "Duty",
    "Verified",
    "FirstPass",
    "RecentVerified",
    "RecentFirstPass",
    "CaptainId",
    "Tier",
    "SizeBand",
    "Rate",
)


@_attrs_define
class FirstPassRate:
    """
    Attributes:
        employee_id (str):
        duty (DutyEnum):
        verified (int):
        first_pass (int):
        recent_verified (int):
        recent_first_pass (int):
        captain_id (None | str | Unset):
        tier (CaptainTierEnum | None | Unset):
        size_band (None | SizeBandEnum | Unset):
        rate (float | None | Unset):
    """

    employee_id: str
    duty: DutyEnum
    verified: int
    first_pass: int
    recent_verified: int
    recent_first_pass: int
    captain_id: None | str | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    size_band: None | SizeBandEnum | Unset = UNSET
    rate: float | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        employee_id = self.employee_id

        duty = self.duty.value

        verified = self.verified

        first_pass = self.first_pass

        recent_verified = self.recent_verified

        recent_first_pass = self.recent_first_pass

        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        tier: None | str | Unset
        if isinstance(self.tier, Unset):
            tier = UNSET
        elif isinstance(self.tier, CaptainTierEnum):
            tier = self.tier.value
        else:
            tier = self.tier

        size_band: None | str | Unset
        if isinstance(self.size_band, Unset):
            size_band = UNSET
        elif isinstance(self.size_band, SizeBandEnum):
            size_band = self.size_band.value
        else:
            size_band = self.size_band

        rate: float | None | Unset
        if isinstance(self.rate, Unset):
            rate = UNSET
        else:
            rate = self.rate

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "EmployeeId": employee_id,
                "Duty": duty,
                "Verified": verified,
                "FirstPass": first_pass,
                "RecentVerified": recent_verified,
                "RecentFirstPass": recent_first_pass,
            }
        )
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if size_band is not UNSET:
            field_dict["SizeBand"] = size_band
        if rate is not UNSET:
            field_dict["Rate"] = rate

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        employee_id = d.pop("EmployeeId")

        duty = DutyEnum(d.pop("Duty"))

        verified = d.pop("Verified")

        first_pass = d.pop("FirstPass")

        recent_verified = d.pop("RecentVerified")

        recent_first_pass = d.pop("RecentFirstPass")

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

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

        def _parse_size_band(data: object) -> None | SizeBandEnum | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                size_band_type_0 = SizeBandEnum(data)

                return size_band_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | SizeBandEnum | Unset, data)

        size_band = _parse_size_band(d.pop("SizeBand", UNSET))

        def _parse_rate(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        rate = _parse_rate(d.pop("Rate", UNSET))

        first_pass_rate = cls(
            employee_id=employee_id,
            duty=duty,
            verified=verified,
            first_pass=first_pass,
            recent_verified=recent_verified,
            recent_first_pass=recent_first_pass,
            captain_id=captain_id,
            tier=tier,
            size_band=size_band,
            rate=rate,
        )

        first_pass_rate.additional_properties = d
        return first_pass_rate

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
