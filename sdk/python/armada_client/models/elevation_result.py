from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ElevationResult")

_WIRE_NAMES = camel_names(
    "Elevation",
    "ExpiresUtc",
    "Minutes",
)


@_attrs_define
class ElevationResult:
    """
    Attributes:
        elevation (str):
        expires_utc (datetime.datetime):
        minutes (int):
    """

    elevation: str
    expires_utc: datetime.datetime
    minutes: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        elevation = self.elevation

        expires_utc = utc_text(self.expires_utc)

        minutes = self.minutes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Elevation": elevation,
                "ExpiresUtc": expires_utc,
                "Minutes": minutes,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        elevation = d.pop("Elevation")

        expires_utc = datetime.datetime.fromisoformat(d.pop("ExpiresUtc"))

        minutes = d.pop("Minutes")

        elevation_result = cls(
            elevation=elevation,
            expires_utc=expires_utc,
            minutes=minutes,
        )

        elevation_result.additional_properties = d
        return elevation_result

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
