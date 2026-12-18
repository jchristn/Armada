from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="RevealedCredential")

_WIRE_NAMES = camel_names(
    "RevealId",
    "CredentialId",
    "BearerToken",
)


@_attrs_define
class RevealedCredential:
    """
    Attributes:
        reveal_id (str):
        credential_id (str):
        bearer_token (str):
    """

    reveal_id: str
    credential_id: str
    bearer_token: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        reveal_id = self.reveal_id

        credential_id = self.credential_id

        bearer_token = self.bearer_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RevealId": reveal_id,
                "CredentialId": credential_id,
                "BearerToken": bearer_token,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        reveal_id = d.pop("RevealId")

        credential_id = d.pop("CredentialId")

        bearer_token = d.pop("BearerToken")

        revealed_credential = cls(
            reveal_id=reveal_id,
            credential_id=credential_id,
            bearer_token=bearer_token,
        )

        revealed_credential.additional_properties = d
        return revealed_credential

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
