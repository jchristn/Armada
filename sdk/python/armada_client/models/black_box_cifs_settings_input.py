from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxCifsSettingsInput")

_WIRE_NAMES = camel_names(
    "Hostname",
    "Share",
    "Domain",
    "Username",
    "Password",
    "PasswordSecret",
    "Port",
    "PreferEncryption",
)


@_attrs_define
class BlackBoxCifsSettingsInput:
    """
    Attributes:
        hostname (None | str | Unset):
        share (None | str | Unset):
        domain (None | str | Unset):
        username (None | str | Unset):
        password (None | str | Unset):
        password_secret (None | str | Unset):
        port (int | Unset):
        prefer_encryption (bool | Unset):
    """

    hostname: None | str | Unset = UNSET
    share: None | str | Unset = UNSET
    domain: None | str | Unset = UNSET
    username: None | str | Unset = UNSET
    password: None | str | Unset = UNSET
    password_secret: None | str | Unset = UNSET
    port: int | Unset = UNSET
    prefer_encryption: bool | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        hostname: None | str | Unset
        if isinstance(self.hostname, Unset):
            hostname = UNSET
        else:
            hostname = self.hostname

        share: None | str | Unset
        if isinstance(self.share, Unset):
            share = UNSET
        else:
            share = self.share

        domain: None | str | Unset
        if isinstance(self.domain, Unset):
            domain = UNSET
        else:
            domain = self.domain

        username: None | str | Unset
        if isinstance(self.username, Unset):
            username = UNSET
        else:
            username = self.username

        password: None | str | Unset
        if isinstance(self.password, Unset):
            password = UNSET
        else:
            password = self.password

        password_secret: None | str | Unset
        if isinstance(self.password_secret, Unset):
            password_secret = UNSET
        else:
            password_secret = self.password_secret

        port = self.port

        prefer_encryption = self.prefer_encryption

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if hostname is not UNSET:
            field_dict["Hostname"] = hostname
        if share is not UNSET:
            field_dict["Share"] = share
        if domain is not UNSET:
            field_dict["Domain"] = domain
        if username is not UNSET:
            field_dict["Username"] = username
        if password is not UNSET:
            field_dict["Password"] = password
        if password_secret is not UNSET:
            field_dict["PasswordSecret"] = password_secret
        if port is not UNSET:
            field_dict["Port"] = port
        if prefer_encryption is not UNSET:
            field_dict["PreferEncryption"] = prefer_encryption

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_hostname(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        hostname = _parse_hostname(d.pop("Hostname", UNSET))

        def _parse_share(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        share = _parse_share(d.pop("Share", UNSET))

        def _parse_domain(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        domain = _parse_domain(d.pop("Domain", UNSET))

        def _parse_username(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        username = _parse_username(d.pop("Username", UNSET))

        def _parse_password(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        password = _parse_password(d.pop("Password", UNSET))

        def _parse_password_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        password_secret = _parse_password_secret(d.pop("PasswordSecret", UNSET))

        port = d.pop("Port", UNSET)

        prefer_encryption = d.pop("PreferEncryption", UNSET)

        black_box_cifs_settings_input = cls(
            hostname=hostname,
            share=share,
            domain=domain,
            username=username,
            password=password,
            password_secret=password_secret,
            port=port,
            prefer_encryption=prefer_encryption,
        )

        black_box_cifs_settings_input.additional_properties = d
        return black_box_cifs_settings_input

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
