from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.credential_client_enum import CredentialClientEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="AuthenticateRequest")

_WIRE_NAMES = camel_names(
    "TenantId",
    "Email",
    "Password",
    "Locale",
    "Code",
    "Client",
    "ElevationSecret",
)


@_attrs_define
class AuthenticateRequest:
    """
    Attributes:
        tenant_id (None | str | Unset):
        email (None | str | Unset):
        password (None | str | Unset):
        locale (None | str | Unset):
        code (None | str | Unset):
        client (CredentialClientEnum | None | Unset):
        elevation_secret (None | str | Unset):
    """

    tenant_id: None | str | Unset = UNSET
    email: None | str | Unset = UNSET
    password: None | str | Unset = UNSET
    locale: None | str | Unset = UNSET
    code: None | str | Unset = UNSET
    client: CredentialClientEnum | None | Unset = UNSET
    elevation_secret: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        email: None | str | Unset
        if isinstance(self.email, Unset):
            email = UNSET
        else:
            email = self.email

        password: None | str | Unset
        if isinstance(self.password, Unset):
            password = UNSET
        else:
            password = self.password

        locale: None | str | Unset
        if isinstance(self.locale, Unset):
            locale = UNSET
        else:
            locale = self.locale

        code: None | str | Unset
        if isinstance(self.code, Unset):
            code = UNSET
        else:
            code = self.code

        client: None | str | Unset
        if isinstance(self.client, Unset):
            client = UNSET
        elif isinstance(self.client, CredentialClientEnum):
            client = self.client.value
        else:
            client = self.client

        elevation_secret: None | str | Unset
        if isinstance(self.elevation_secret, Unset):
            elevation_secret = UNSET
        else:
            elevation_secret = self.elevation_secret

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if email is not UNSET:
            field_dict["Email"] = email
        if password is not UNSET:
            field_dict["Password"] = password
        if locale is not UNSET:
            field_dict["Locale"] = locale
        if code is not UNSET:
            field_dict["Code"] = code
        if client is not UNSET:
            field_dict["Client"] = client
        if elevation_secret is not UNSET:
            field_dict["ElevationSecret"] = elevation_secret

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_email(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        email = _parse_email(d.pop("Email", UNSET))

        def _parse_password(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        password = _parse_password(d.pop("Password", UNSET))

        def _parse_locale(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        locale = _parse_locale(d.pop("Locale", UNSET))

        def _parse_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        code = _parse_code(d.pop("Code", UNSET))

        def _parse_client(data: object) -> CredentialClientEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                client_type_0 = CredentialClientEnum(data)

                return client_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CredentialClientEnum | None | Unset, data)

        client = _parse_client(d.pop("Client", UNSET))

        def _parse_elevation_secret(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        elevation_secret = _parse_elevation_secret(d.pop("ElevationSecret", UNSET))

        authenticate_request = cls(
            tenant_id=tenant_id,
            email=email,
            password=password,
            locale=locale,
            code=code,
            client=client,
            elevation_secret=elevation_secret,
        )

        authenticate_request.additional_properties = d
        return authenticate_request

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
