from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UserUpsertRequest")

_WIRE_NAMES = camel_names(
    "TenantId",
    "Email",
    "Password",
    "PasswordSha256",
    "FirstName",
    "LastName",
    "Locale",
    "IsAdmin",
    "IsTenantAdmin",
    "Active",
    "CurrentPassword",
)


@_attrs_define
class UserUpsertRequest:
    """
    Attributes:
        tenant_id (None | str | Unset):
        email (None | str | Unset):
        password (None | str | Unset):
        password_sha_256 (None | str | Unset):
        first_name (None | str | Unset):
        last_name (None | str | Unset):
        locale (None | str | Unset):
        is_admin (bool | Unset):
        is_tenant_admin (bool | Unset):
        active (bool | Unset):
        current_password (None | str | Unset):
    """

    tenant_id: None | str | Unset = UNSET
    email: None | str | Unset = UNSET
    password: None | str | Unset = UNSET
    password_sha_256: None | str | Unset = UNSET
    first_name: None | str | Unset = UNSET
    last_name: None | str | Unset = UNSET
    locale: None | str | Unset = UNSET
    is_admin: bool | Unset = UNSET
    is_tenant_admin: bool | Unset = UNSET
    active: bool | Unset = UNSET
    current_password: None | str | Unset = UNSET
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

        password_sha_256: None | str | Unset
        if isinstance(self.password_sha_256, Unset):
            password_sha_256 = UNSET
        else:
            password_sha_256 = self.password_sha_256

        first_name: None | str | Unset
        if isinstance(self.first_name, Unset):
            first_name = UNSET
        else:
            first_name = self.first_name

        last_name: None | str | Unset
        if isinstance(self.last_name, Unset):
            last_name = UNSET
        else:
            last_name = self.last_name

        locale: None | str | Unset
        if isinstance(self.locale, Unset):
            locale = UNSET
        else:
            locale = self.locale

        is_admin = self.is_admin

        is_tenant_admin = self.is_tenant_admin

        active = self.active

        current_password: None | str | Unset
        if isinstance(self.current_password, Unset):
            current_password = UNSET
        else:
            current_password = self.current_password

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if email is not UNSET:
            field_dict["Email"] = email
        if password is not UNSET:
            field_dict["Password"] = password
        if password_sha_256 is not UNSET:
            field_dict["PasswordSha256"] = password_sha_256
        if first_name is not UNSET:
            field_dict["FirstName"] = first_name
        if last_name is not UNSET:
            field_dict["LastName"] = last_name
        if locale is not UNSET:
            field_dict["Locale"] = locale
        if is_admin is not UNSET:
            field_dict["IsAdmin"] = is_admin
        if is_tenant_admin is not UNSET:
            field_dict["IsTenantAdmin"] = is_tenant_admin
        if active is not UNSET:
            field_dict["Active"] = active
        if current_password is not UNSET:
            field_dict["CurrentPassword"] = current_password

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

        def _parse_password_sha_256(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        password_sha_256 = _parse_password_sha_256(d.pop("PasswordSha256", UNSET))

        def _parse_first_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        first_name = _parse_first_name(d.pop("FirstName", UNSET))

        def _parse_last_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        last_name = _parse_last_name(d.pop("LastName", UNSET))

        def _parse_locale(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        locale = _parse_locale(d.pop("Locale", UNSET))

        is_admin = d.pop("IsAdmin", UNSET)

        is_tenant_admin = d.pop("IsTenantAdmin", UNSET)

        active = d.pop("Active", UNSET)

        def _parse_current_password(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        current_password = _parse_current_password(d.pop("CurrentPassword", UNSET))

        user_upsert_request = cls(
            tenant_id=tenant_id,
            email=email,
            password=password,
            password_sha_256=password_sha_256,
            first_name=first_name,
            last_name=last_name,
            locale=locale,
            is_admin=is_admin,
            is_tenant_admin=is_tenant_admin,
            active=active,
            current_password=current_password,
        )

        user_upsert_request.additional_properties = d
        return user_upsert_request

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
