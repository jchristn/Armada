from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="InsightPeriod")

_WIRE_NAMES = camel_names(
    "From",
    "To",
    "FromUtc",
    "ToUtc",
)


@_attrs_define
class InsightPeriod:
    """
    Attributes:
        from_ (str):
        to (str):
        from_utc (datetime.datetime):
        to_utc (datetime.datetime):
    """

    from_: str
    to: str
    from_utc: datetime.datetime
    to_utc: datetime.datetime
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from_ = self.from_

        to = self.to

        from_utc = utc_text(self.from_utc)

        to_utc = utc_text(self.to_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "From": from_,
                "To": to,
                "FromUtc": from_utc,
                "ToUtc": to_utc,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        from_ = d.pop("From")

        to = d.pop("To")

        from_utc = datetime.datetime.fromisoformat(d.pop("FromUtc"))

        to_utc = datetime.datetime.fromisoformat(d.pop("ToUtc"))

        insight_period = cls(
            from_=from_,
            to=to,
            from_utc=from_utc,
            to_utc=to_utc,
        )

        insight_period.additional_properties = d
        return insight_period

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
