from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.secret_provider_enum import SecretProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="SecretLeaseOptionsInput")

_WIRE_NAMES = camel_names(
    "LifetimeSeconds",
    "Arguments",
    "RevokeCommand",
    "RevokeArguments",
    "SubjectProvider",
    "SubjectKey",
    "Audience",
    "Scope",
    "RevocationUrl",
)


@_attrs_define
class SecretLeaseOptionsInput:
    """
    Attributes:
        lifetime_seconds (int | Unset):
        arguments (list[str] | Unset):
        revoke_command (None | str | Unset):
        revoke_arguments (list[str] | Unset):
        subject_provider (SecretProviderEnum | Unset):
        subject_key (None | str | Unset):
        audience (None | str | Unset):
        scope (None | str | Unset):
        revocation_url (None | str | Unset):
    """

    lifetime_seconds: int | Unset = UNSET
    arguments: list[str] | Unset = UNSET
    revoke_command: None | str | Unset = UNSET
    revoke_arguments: list[str] | Unset = UNSET
    subject_provider: SecretProviderEnum | Unset = UNSET
    subject_key: None | str | Unset = UNSET
    audience: None | str | Unset = UNSET
    scope: None | str | Unset = UNSET
    revocation_url: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        lifetime_seconds = self.lifetime_seconds

        arguments: list[str] | Unset = UNSET
        if not isinstance(self.arguments, Unset):
            arguments = self.arguments

        revoke_command: None | str | Unset
        if isinstance(self.revoke_command, Unset):
            revoke_command = UNSET
        else:
            revoke_command = self.revoke_command

        revoke_arguments: list[str] | Unset = UNSET
        if not isinstance(self.revoke_arguments, Unset):
            revoke_arguments = self.revoke_arguments

        subject_provider: str | Unset = UNSET
        if not isinstance(self.subject_provider, Unset):
            subject_provider = self.subject_provider.value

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
        field_dict.update({})
        if lifetime_seconds is not UNSET:
            field_dict["LifetimeSeconds"] = lifetime_seconds
        if arguments is not UNSET:
            field_dict["Arguments"] = arguments
        if revoke_command is not UNSET:
            field_dict["RevokeCommand"] = revoke_command
        if revoke_arguments is not UNSET:
            field_dict["RevokeArguments"] = revoke_arguments
        if subject_provider is not UNSET:
            field_dict["SubjectProvider"] = subject_provider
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
        lifetime_seconds = d.pop("LifetimeSeconds", UNSET)

        arguments = cast(list[str], d.pop("Arguments", UNSET))

        def _parse_revoke_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        revoke_command = _parse_revoke_command(d.pop("RevokeCommand", UNSET))

        revoke_arguments = cast(list[str], d.pop("RevokeArguments", UNSET))

        _subject_provider = d.pop("SubjectProvider", UNSET)
        subject_provider: SecretProviderEnum | Unset
        if isinstance(_subject_provider, Unset):
            subject_provider = UNSET
        else:
            subject_provider = SecretProviderEnum(_subject_provider)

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

        secret_lease_options_input = cls(
            lifetime_seconds=lifetime_seconds,
            arguments=arguments,
            revoke_command=revoke_command,
            revoke_arguments=revoke_arguments,
            subject_provider=subject_provider,
            subject_key=subject_key,
            audience=audience,
            scope=scope,
            revocation_url=revocation_url,
        )

        secret_lease_options_input.additional_properties = d
        return secret_lease_options_input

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
