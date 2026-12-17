from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ModelProfileSpeed")

_WIRE_NAMES = camel_names(
    "TokensPerSecond",
    "FirstOutputMs",
    "MeasuredUtc",
)


@_attrs_define
class ModelProfileSpeed:
    """
    Attributes:
        tokens_per_second (float | None | Unset):
        first_output_ms (int | None | Unset):
        measured_utc (datetime.datetime | None | Unset):
    """

    tokens_per_second: float | None | Unset = UNSET
    first_output_ms: int | None | Unset = UNSET
    measured_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tokens_per_second: float | None | Unset
        if isinstance(self.tokens_per_second, Unset):
            tokens_per_second = UNSET
        else:
            tokens_per_second = self.tokens_per_second

        first_output_ms: int | None | Unset
        if isinstance(self.first_output_ms, Unset):
            first_output_ms = UNSET
        else:
            first_output_ms = self.first_output_ms

        measured_utc: None | str | Unset
        if isinstance(self.measured_utc, Unset):
            measured_utc = UNSET
        elif isinstance(self.measured_utc, datetime.datetime):
            measured_utc = utc_text(self.measured_utc)
        else:
            measured_utc = self.measured_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tokens_per_second is not UNSET:
            field_dict["TokensPerSecond"] = tokens_per_second
        if first_output_ms is not UNSET:
            field_dict["FirstOutputMs"] = first_output_ms
        if measured_utc is not UNSET:
            field_dict["MeasuredUtc"] = measured_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tokens_per_second(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        tokens_per_second = _parse_tokens_per_second(d.pop("TokensPerSecond", UNSET))

        def _parse_first_output_ms(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        first_output_ms = _parse_first_output_ms(d.pop("FirstOutputMs", UNSET))

        def _parse_measured_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                measured_utc_type_0 = datetime.datetime.fromisoformat(data)

                return measured_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        measured_utc = _parse_measured_utc(d.pop("MeasuredUtc", UNSET))

        model_profile_speed = cls(
            tokens_per_second=tokens_per_second,
            first_output_ms=first_output_ms,
            measured_utc=measured_utc,
        )

        model_profile_speed.additional_properties = d
        return model_profile_speed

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
