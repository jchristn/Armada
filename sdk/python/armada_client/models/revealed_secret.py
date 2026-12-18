from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="RevealedSecret")

_WIRE_NAMES = camel_names(
    "RevealId",
    "SecretId",
    "Name",
    "Value",
)


@_attrs_define
class RevealedSecret:
    """
    Attributes:
        reveal_id (str):
        secret_id (str):
        name (str):
        value (str):
    """

    reveal_id: str
    secret_id: str
    name: str
    value: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        reveal_id = self.reveal_id

        secret_id = self.secret_id

        name = self.name

        value = self.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RevealId": reveal_id,
                "SecretId": secret_id,
                "Name": name,
                "Value": value,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        reveal_id = d.pop("RevealId")

        secret_id = d.pop("SecretId")

        name = d.pop("Name")

        value = d.pop("Value")

        revealed_secret = cls(
            reveal_id=reveal_id,
            secret_id=secret_id,
            name=name,
            value=value,
        )

        revealed_secret.additional_properties = d
        return revealed_secret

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
