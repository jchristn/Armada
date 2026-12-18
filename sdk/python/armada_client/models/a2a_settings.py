from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="A2ASettings")

_WIRE_NAMES = camel_names(
    "Enabled",
    "Bindings",
    "MaxMessageBytes",
    "PreviousKeyDays",
    "PublicBaseUrl",
)


@_attrs_define
class A2ASettings:
    """
    Attributes:
        enabled (bool):
        bindings (list[str]):
        max_message_bytes (int):
        previous_key_days (int):
        public_base_url (None | str | Unset):
    """

    enabled: bool
    bindings: list[str]
    max_message_bytes: int
    previous_key_days: int
    public_base_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        enabled = self.enabled

        bindings = self.bindings

        max_message_bytes = self.max_message_bytes

        previous_key_days = self.previous_key_days

        public_base_url: None | str | Unset
        if isinstance(self.public_base_url, Unset):
            public_base_url = UNSET
        else:
            public_base_url = self.public_base_url

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Enabled": enabled,
                "Bindings": bindings,
                "MaxMessageBytes": max_message_bytes,
                "PreviousKeyDays": previous_key_days,
            }
        )
        if public_base_url is not UNSET:
            field_dict["PublicBaseUrl"] = public_base_url

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        enabled = d.pop("Enabled")

        bindings = cast(list[str], d.pop("Bindings"))

        max_message_bytes = d.pop("MaxMessageBytes")

        previous_key_days = d.pop("PreviousKeyDays")

        def _parse_public_base_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        public_base_url = _parse_public_base_url(d.pop("PublicBaseUrl", UNSET))

        a2a_settings = cls(
            enabled=enabled,
            bindings=bindings,
            max_message_bytes=max_message_bytes,
            previous_key_days=previous_key_days,
            public_base_url=public_base_url,
        )

        a2a_settings.additional_properties = d
        return a2a_settings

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
