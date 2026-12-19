from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="QuietHoursInput")

_WIRE_NAMES = camel_names(
    "TimeZone",
    "Start",
    "End",
    "FirstTierBreaks",
)


@_attrs_define
class QuietHoursInput:
    """
    Attributes:
        time_zone (str | Unset):
        start (str | Unset):
        end (str | Unset):
        first_tier_breaks (bool | Unset):
    """

    time_zone: str | Unset = UNSET
    start: str | Unset = UNSET
    end: str | Unset = UNSET
    first_tier_breaks: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        time_zone = self.time_zone

        start = self.start

        end = self.end

        first_tier_breaks = self.first_tier_breaks

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if time_zone is not UNSET:
            field_dict["TimeZone"] = time_zone
        if start is not UNSET:
            field_dict["Start"] = start
        if end is not UNSET:
            field_dict["End"] = end
        if first_tier_breaks is not UNSET:
            field_dict["FirstTierBreaks"] = first_tier_breaks

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        time_zone = d.pop("TimeZone", UNSET)

        start = d.pop("Start", UNSET)

        end = d.pop("End", UNSET)

        first_tier_breaks = d.pop("FirstTierBreaks", UNSET)

        quiet_hours_input = cls(
            time_zone=time_zone,
            start=start,
            end=end,
            first_tier_breaks=first_tier_breaks,
        )

        quiet_hours_input.additional_properties = d
        return quiet_hours_input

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
