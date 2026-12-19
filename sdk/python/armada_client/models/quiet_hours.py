from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="QuietHours")

_WIRE_NAMES = camel_names(
    "TimeZone",
    "Start",
    "End",
    "FirstTierBreaks",
)


@_attrs_define
class QuietHours:
    """
    Attributes:
        time_zone (str):
        start (str):
        end (str):
        first_tier_breaks (bool):
    """

    time_zone: str
    start: str
    end: str
    first_tier_breaks: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        time_zone = self.time_zone

        start = self.start

        end = self.end

        first_tier_breaks = self.first_tier_breaks

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "TimeZone": time_zone,
                "Start": start,
                "End": end,
                "FirstTierBreaks": first_tier_breaks,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        time_zone = d.pop("TimeZone")

        start = d.pop("Start")

        end = d.pop("End")

        first_tier_breaks = d.pop("FirstTierBreaks")

        quiet_hours = cls(
            time_zone=time_zone,
            start=start,
            end=end,
            first_tier_breaks=first_tier_breaks,
        )

        quiet_hours.additional_properties = d
        return quiet_hours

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
