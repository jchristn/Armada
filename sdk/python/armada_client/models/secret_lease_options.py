from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.secret_provider_enum import SecretProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="SecretLeaseOptions")

_WIRE_NAMES = camel_names(
    "LifetimeSeconds",
    "Arguments",
    "RevokeArguments",
    "SubjectProvider",
    "RevokeCommand",
    "SubjectKey",
    "Audience",
    "Scope",
    "RevocationUrl",
)


@_attrs_define
class SecretLeaseOptions:
    """
    Attributes:
        lifetime_seconds (int):
        arguments (list[str]):
        revoke_arguments (list[str]):
        subject_provider (SecretProviderEnum):
        revoke_command (None | str | Unset):
        subject_key (None | str | Unset):
        audience (None | str | Unset):
        scope (None | str | Unset):
        revocation_url (None | str | Unset):
    """

    lifetime_seconds: int
    arguments: list[str]
    revoke_arguments: list[str]
    subject_provider: SecretProviderEnum
    revoke_command: None | str | Unset = UNSET
    subject_key: None | str | Unset = UNSET
    audience: None | str | Unset = UNSET
    scope: None | str | Unset = UNSET
    revocation_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        lifetime_seconds = self.lifetime_seconds

        arguments = self.arguments

        revoke_arguments = self.revoke_arguments

        subject_provider = self.subject_provider.value

        revoke_command: None | str | Unset
        if isinstance(self.revoke_command, Unset):
            revoke_command = UNSET
        else:
            revoke_command = self.revoke_command

        subject_key: None | str | Unset
        if isinstance(self.subject_key, Unset):
            subject_key = UNSET
        else:
            subject_key = self.subject_key

        audience: None | str | Unset
        if isinstance(self.audience, Unset):
            audience = UNSET
        else:
            audience = self.audience

        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        else:
            scope = self.scope

        revocation_url: None | str | Unset
        if isinstance(self.revocation_url, Unset):
            revocation_url = UNSET
        else:
            revocation_url = self.revocation_url

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "LifetimeSeconds": lifetime_seconds,
                "Arguments": arguments,
                "RevokeArguments": revoke_arguments,
                "SubjectProvider": subject_provider,
            }
        )
        if revoke_command is not UNSET:
            field_dict["RevokeCommand"] = revoke_command
        if subject_key is not UNSET:
            field_dict["SubjectKey"] = subject_key
        if audience is not UNSET:
            field_dict["Audience"] = audience
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if revocation_url is not UNSET:
            field_dict["RevocationUrl"] = revocation_url

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        lifetime_seconds = d.pop("LifetimeSeconds")

        arguments = cast(list[str], d.pop("Arguments"))

        revoke_arguments = cast(list[str], d.pop("RevokeArguments"))

        subject_provider = SecretProviderEnum(d.pop("SubjectProvider"))

        def _parse_revoke_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revoke_command = _parse_revoke_command(d.pop("RevokeCommand", UNSET))

        def _parse_subject_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        subject_key = _parse_subject_key(d.pop("SubjectKey", UNSET))

        def _parse_audience(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        audience = _parse_audience(d.pop("Audience", UNSET))

        def _parse_scope(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

        def _parse_revocation_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revocation_url = _parse_revocation_url(d.pop("RevocationUrl", UNSET))

        secret_lease_options = cls(
            lifetime_seconds=lifetime_seconds,
            arguments=arguments,
            revoke_arguments=revoke_arguments,
            subject_provider=subject_provider,
            revoke_command=revoke_command,
            subject_key=subject_key,
            audience=audience,
            scope=scope,
            revocation_url=revocation_url,
        )

        secret_lease_options.additional_properties = d
        return secret_lease_options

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
