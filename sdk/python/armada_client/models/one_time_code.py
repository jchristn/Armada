from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.credential_kind_enum import CredentialKindEnum
from ..models.one_time_code_kind_enum import OneTimeCodeKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="OneTimeCode")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Kind",
    "CredentialKind",
    "CreatedUtc",
    "Scope",
    "Name",
    "Code",
    "CreatedByUserId",
    "ExpiresUtc",
    "UsedUtc",
)


@_attrs_define
class OneTimeCode:
    """
    Attributes:
        id (str):
        tenant_id (str):
        user_id (str):
        kind (OneTimeCodeKindEnum):
        credential_kind (CredentialKindEnum):
        created_utc (datetime.datetime):
        scope (None | str | Unset):
        name (None | str | Unset):
        code (None | str | Unset):
        created_by_user_id (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        used_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    user_id: str
    kind: OneTimeCodeKindEnum
    credential_kind: CredentialKindEnum
    created_utc: datetime.datetime
    scope: None | str | Unset = UNSET
    name: None | str | Unset = UNSET
    code: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    used_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        user_id = self.user_id

        kind = self.kind.value

        credential_kind = self.credential_kind.value

        created_utc = utc_text(self.created_utc)

        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        else:
            scope = self.scope

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        code: None | str | Unset
        if isinstance(self.code, Unset):
            code = UNSET
        else:
            code = self.code

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        used_utc: None | str | Unset
        if isinstance(self.used_utc, Unset):
            used_utc = UNSET
        elif isinstance(self.used_utc, datetime.datetime):
            used_utc = utc_text(self.used_utc)
        else:
            used_utc = self.used_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "UserId": user_id,
                "Kind": kind,
                "CredentialKind": credential_kind,
                "CreatedUtc": created_utc,
            }
        )
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if name is not UNSET:
            field_dict["Name"] = name
        if code is not UNSET:
            field_dict["Code"] = code
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if used_utc is not UNSET:
            field_dict["UsedUtc"] = used_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        user_id = d.pop("UserId")

        kind = OneTimeCodeKindEnum(d.pop("Kind"))

        credential_kind = CredentialKindEnum(d.pop("CredentialKind"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_scope(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        code = _parse_code(d.pop("Code", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        def _parse_expires_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                expires_utc_type_0 = datetime.datetime.fromisoformat(data)

                return expires_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        expires_utc = _parse_expires_utc(d.pop("ExpiresUtc", UNSET))

        def _parse_used_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                used_utc_type_0 = datetime.datetime.fromisoformat(data)

                return used_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        used_utc = _parse_used_utc(d.pop("UsedUtc", UNSET))

        one_time_code = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            kind=kind,
            credential_kind=credential_kind,
            created_utc=created_utc,
            scope=scope,
            name=name,
            code=code,
            created_by_user_id=created_by_user_id,
            expires_utc=expires_utc,
            used_utc=used_utc,
        )

        one_time_code.additional_properties = d
        return one_time_code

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
