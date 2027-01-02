from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="RuntimeLoginUsageGroup")

_WIRE_NAMES = camel_names(
    "Key",
    "Name",
    "FiveHourUsedPercent",
    "FiveHourResetsUtc",
    "WeeklyUsedPercent",
    "WeeklyResetsUtc",
)


@_attrs_define
class RuntimeLoginUsageGroup:
    """
    Attributes:
        key (str):
        name (str):
        five_hour_used_percent (float | None | Unset):
        five_hour_resets_utc (datetime.datetime | None | Unset):
        weekly_used_percent (float | None | Unset):
        weekly_resets_utc (datetime.datetime | None | Unset):
    """

    key: str
    name: str
    five_hour_used_percent: float | None | Unset = UNSET
    five_hour_resets_utc: datetime.datetime | None | Unset = UNSET
    weekly_used_percent: float | None | Unset = UNSET
    weekly_resets_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        name = self.name

        five_hour_used_percent: float | None | Unset
        if isinstance(self.five_hour_used_percent, Unset):
            five_hour_used_percent = UNSET
        else:
            five_hour_used_percent = self.five_hour_used_percent

        five_hour_resets_utc: None | str | Unset
        if isinstance(self.five_hour_resets_utc, Unset):
            five_hour_resets_utc = UNSET
        elif isinstance(self.five_hour_resets_utc, datetime.datetime):
            five_hour_resets_utc = utc_text(self.five_hour_resets_utc)
        else:
            five_hour_resets_utc = self.five_hour_resets_utc

        weekly_used_percent: float | None | Unset
        if isinstance(self.weekly_used_percent, Unset):
            weekly_used_percent = UNSET
        else:
            weekly_used_percent = self.weekly_used_percent

        weekly_resets_utc: None | str | Unset
        if isinstance(self.weekly_resets_utc, Unset):
            weekly_resets_utc = UNSET
        elif isinstance(self.weekly_resets_utc, datetime.datetime):
            weekly_resets_utc = utc_text(self.weekly_resets_utc)
        else:
            weekly_resets_utc = self.weekly_resets_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "Name": name,
            }
        )
        if five_hour_used_percent is not UNSET:
            field_dict["FiveHourUsedPercent"] = five_hour_used_percent
        if five_hour_resets_utc is not UNSET:
            field_dict["FiveHourResetsUtc"] = five_hour_resets_utc
        if weekly_used_percent is not UNSET:
            field_dict["WeeklyUsedPercent"] = weekly_used_percent
        if weekly_resets_utc is not UNSET:
            field_dict["WeeklyResetsUtc"] = weekly_resets_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        name = d.pop("Name")

        def _parse_five_hour_used_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        five_hour_used_percent = _parse_five_hour_used_percent(d.pop("FiveHourUsedPercent", UNSET))

        def _parse_five_hour_resets_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                five_hour_resets_utc_type_0 = datetime.datetime.fromisoformat(data)

                return five_hour_resets_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        five_hour_resets_utc = _parse_five_hour_resets_utc(d.pop("FiveHourResetsUtc", UNSET))

        def _parse_weekly_used_percent(data: object) -> float | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(float | None | Unset, data)

        weekly_used_percent = _parse_weekly_used_percent(d.pop("WeeklyUsedPercent", UNSET))

        def _parse_weekly_resets_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                weekly_resets_utc_type_0 = datetime.datetime.fromisoformat(data)

                return weekly_resets_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        weekly_resets_utc = _parse_weekly_resets_utc(d.pop("WeeklyResetsUtc", UNSET))

        runtime_login_usage_group = cls(
            key=key,
            name=name,
            five_hour_used_percent=five_hour_used_percent,
            five_hour_resets_utc=five_hour_resets_utc,
            weekly_used_percent=weekly_used_percent,
            weekly_resets_utc=weekly_resets_utc,
        )

        runtime_login_usage_group.additional_properties = d
        return runtime_login_usage_group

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
