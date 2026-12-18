from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="UserMaster")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "Email",
    "PasswordSha256",
    "IsAdmin",
    "IsTenantAdmin",
    "IsProtected",
    "Active",
    "CreatedUtc",
    "LastUpdateUtc",
    "FirstName",
    "LastName",
    "Locale",
)


@_attrs_define
class UserMaster:
    """
    Attributes:
        id (str):
        tenant_id (str):
        email (str):
        password_sha_256 (str):
        is_admin (bool):
        is_tenant_admin (bool):
        is_protected (bool):
        active (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        first_name (None | str | Unset):
        last_name (None | str | Unset):
        locale (None | str | Unset):
    """

    id: str
    tenant_id: str
    email: str
    password_sha_256: str
    is_admin: bool
    is_tenant_admin: bool
    is_protected: bool
    active: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    first_name: None | str | Unset = UNSET
    last_name: None | str | Unset = UNSET
    locale: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        email = self.email

        password_sha_256 = self.password_sha_256

        is_admin = self.is_admin

        is_tenant_admin = self.is_tenant_admin

        is_protected = self.is_protected

        active = self.active

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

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

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "Email": email,
                "PasswordSha256": password_sha_256,
                "IsAdmin": is_admin,
                "IsTenantAdmin": is_tenant_admin,
                "IsProtected": is_protected,
                "Active": active,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if first_name is not UNSET:
            field_dict["FirstName"] = first_name
        if last_name is not UNSET:
            field_dict["LastName"] = last_name
        if locale is not UNSET:
            field_dict["Locale"] = locale

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        email = d.pop("Email")

        password_sha_256 = d.pop("PasswordSha256")

        is_admin = d.pop("IsAdmin")

        is_tenant_admin = d.pop("IsTenantAdmin")

        is_protected = d.pop("IsProtected")

        active = d.pop("Active")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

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

        user_master = cls(
            id=id,
            tenant_id=tenant_id,
            email=email,
            password_sha_256=password_sha_256,
            is_admin=is_admin,
            is_tenant_admin=is_tenant_admin,
            is_protected=is_protected,
            active=active,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            first_name=first_name,
            last_name=last_name,
            locale=locale,
        )

        user_master.additional_properties = d
        return user_master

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
