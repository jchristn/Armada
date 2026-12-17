from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="WeathertopSettings")

_WIRE_NAMES = camel_names(
    "Enabled",
    "BaseUrl",
    "RefreshIntervalMinutes",
    "RequestTimeoutSeconds",
)


@_attrs_define
class WeathertopSettings:
    """
    Attributes:
        enabled (bool):
        base_url (str):
        refresh_interval_minutes (int):
        request_timeout_seconds (int):
    """

    enabled: bool
    base_url: str
    refresh_interval_minutes: int
    request_timeout_seconds: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        base_url = self.base_url

        refresh_interval_minutes = self.refresh_interval_minutes

        request_timeout_seconds = self.request_timeout_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Enabled": enabled,
                "BaseUrl": base_url,
                "RefreshIntervalMinutes": refresh_interval_minutes,
                "RequestTimeoutSeconds": request_timeout_seconds,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled")

        base_url = d.pop("BaseUrl")

        refresh_interval_minutes = d.pop("RefreshIntervalMinutes")

        request_timeout_seconds = d.pop("RequestTimeoutSeconds")

        weathertop_settings = cls(
            enabled=enabled,
            base_url=base_url,
            refresh_interval_minutes=refresh_interval_minutes,
            request_timeout_seconds=request_timeout_seconds,
        )

        weathertop_settings.additional_properties = d
        return weathertop_settings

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
