from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.secret_reveal_scope import SecretRevealScope


T = TypeVar("T", bound="RevealScope")

_WIRE_NAMES = camel_names(
    "CredentialId",
    "Secrets",
)


@_attrs_define
class RevealScope:
    """
    Attributes:
        credential_id (str):
        secrets (list[SecretRevealScope]):
    """

    credential_id: str
    secrets: list[SecretRevealScope]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        credential_id = self.credential_id

        secrets = []
        for secrets_item_data in self.secrets:
            secrets_item = secrets_item_data.to_dict()
            secrets.append(secrets_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CredentialId": credential_id,
                "Secrets": secrets,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.secret_reveal_scope import SecretRevealScope  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        credential_id = d.pop("CredentialId")

        secrets = []
        _secrets = d.pop("Secrets")
        for secrets_item_data in _secrets:
            secrets_item = SecretRevealScope.from_dict(secrets_item_data)

            secrets.append(secrets_item)

        reveal_scope = cls(
            credential_id=credential_id,
            secrets=secrets,
        )

        reveal_scope.additional_properties = d
        return reveal_scope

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
