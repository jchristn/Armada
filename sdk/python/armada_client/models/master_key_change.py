from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="MasterKeyChange")

_WIRE_NAMES = camel_names(
    "Secrets",
    "Tokens",
    "Unreadable",
    "Location",
)


@_attrs_define
class MasterKeyChange:
    """
    Attributes:
        secrets (int):
        tokens (int):
        unreadable (int):
        location (str):
    """

    secrets: int
    tokens: int
    unreadable: int
    location: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        secrets = self.secrets

        tokens = self.tokens

        unreadable = self.unreadable

        location = self.location

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Secrets": secrets,
                "Tokens": tokens,
                "Unreadable": unreadable,
                "Location": location,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        secrets = d.pop("Secrets")

        tokens = d.pop("Tokens")

        unreadable = d.pop("Unreadable")

        location = d.pop("Location")

        master_key_change = cls(
            secrets=secrets,
            tokens=tokens,
            unreadable=unreadable,
            location=location,
        )

        master_key_change.additional_properties = d
        return master_key_change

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
