from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="InsightsRollupResult")

_WIRE_NAMES = camel_names(
    "Days",
    "From",
    "To",
    "TimeZone",
)


@_attrs_define
class InsightsRollupResult:
    """
    Attributes:
        days (int):
        from_ (str):
        to (str):
        time_zone (str):
    """

    days: int
    from_: str
    to: str
    time_zone: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        days = self.days

        from_ = self.from_

        to = self.to

        time_zone = self.time_zone

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Days": days,
                "From": from_,
                "To": to,
                "TimeZone": time_zone,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        days = d.pop("Days")

        from_ = d.pop("From")

        to = d.pop("To")

        time_zone = d.pop("TimeZone")

        insights_rollup_result = cls(
            days=days,
            from_=from_,
            to=to,
            time_zone=time_zone,
        )

        insights_rollup_result.additional_properties = d
        return insights_rollup_result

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
