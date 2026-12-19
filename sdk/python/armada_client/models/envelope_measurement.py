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

T = TypeVar("T", bound="EnvelopeMeasurement")

_WIRE_NAMES = camel_names(
    "SampleCount",
    "FirstPassCount",
    "AttemptsRead",
    "Accepted",
    "Summary",
    "Duty",
    "Tier",
    "SizeBand",
    "MaxFiles",
    "MaxSteps",
    "MaxContextTokens",
)


@_attrs_define
class EnvelopeMeasurement:
    """
    Attributes:
        sample_count (int):
        first_pass_count (int):
        attempts_read (int):
        accepted (bool):
        summary (str):
        duty (DutyEnum | None | Unset):
        tier (CaptainTierEnum | None | Unset):
        size_band (None | SizeBandEnum | Unset):
        max_files (int | None | Unset):
        max_steps (int | None | Unset):
        max_context_tokens (int | None | Unset):
    """

    sample_count: int
    first_pass_count: int
    attempts_read: int
    accepted: bool
    summary: str
    duty: DutyEnum | None | Unset = UNSET
    tier: CaptainTierEnum | None | Unset = UNSET
    size_band: None | SizeBandEnum | Unset = UNSET
    max_files: int | None | Unset = UNSET
    max_steps: int | None | Unset = UNSET
    max_context_tokens: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        sample_count = self.sample_count

        first_pass_count = self.first_pass_count

        attempts_read = self.attempts_read

        accepted = self.accepted

        summary = self.summary

        duty: None | str | Unset
        if isinstance(self.duty, Unset):
            duty = UNSET
        elif isinstance(self.duty, DutyEnum):
            duty = self.duty.value
        else:
            duty = self.duty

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

        max_files: int | None | Unset
        if isinstance(self.max_files, Unset):
            max_files = UNSET
        else:
            max_files = self.max_files

        max_steps: int | None | Unset
        if isinstance(self.max_steps, Unset):
            max_steps = UNSET
        else:
            max_steps = self.max_steps

        max_context_tokens: int | None | Unset
        if isinstance(self.max_context_tokens, Unset):
            max_context_tokens = UNSET
        else:
            max_context_tokens = self.max_context_tokens

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SampleCount": sample_count,
                "FirstPassCount": first_pass_count,
                "AttemptsRead": attempts_read,
                "Accepted": accepted,
                "Summary": summary,
            }
        )
        if duty is not UNSET:
            field_dict["Duty"] = duty
        if tier is not UNSET:
            field_dict["Tier"] = tier
        if size_band is not UNSET:
            field_dict["SizeBand"] = size_band
        if max_files is not UNSET:
            field_dict["MaxFiles"] = max_files
        if max_steps is not UNSET:
            field_dict["MaxSteps"] = max_steps
        if max_context_tokens is not UNSET:
            field_dict["MaxContextTokens"] = max_context_tokens

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        sample_count = d.pop("SampleCount")

        first_pass_count = d.pop("FirstPassCount")

        attempts_read = d.pop("AttemptsRead")

        accepted = d.pop("Accepted")

        summary = d.pop("Summary")

        def _parse_duty(data: object) -> DutyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                duty_type_0 = DutyEnum(data)

                return duty_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(DutyEnum | None | Unset, data)

        duty = _parse_duty(d.pop("Duty", UNSET))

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

        def _parse_max_files(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_files = _parse_max_files(d.pop("MaxFiles", UNSET))

        def _parse_max_steps(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_steps = _parse_max_steps(d.pop("MaxSteps", UNSET))

        def _parse_max_context_tokens(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_context_tokens = _parse_max_context_tokens(d.pop("MaxContextTokens", UNSET))

        envelope_measurement = cls(
            sample_count=sample_count,
            first_pass_count=first_pass_count,
            attempts_read=attempts_read,
            accepted=accepted,
            summary=summary,
            duty=duty,
            tier=tier,
            size_band=size_band,
            max_files=max_files,
            max_steps=max_steps,
            max_context_tokens=max_context_tokens,
        )

        envelope_measurement.additional_properties = d
        return envelope_measurement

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
