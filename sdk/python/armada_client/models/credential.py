from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.credential_client_enum import CredentialClientEnum
from ..models.credential_kind_enum import CredentialKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Credential")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Kind",
    "IssuedBeforeUpgrade",
    "Active",
    "IsProtected",
    "CreatedUtc",
    "LastUpdateUtc",
    "Name",
    "Scope",
    "ExpiresUtc",
    "Client",
    "BearerToken",
    "LastUsedUtc",
)


@_attrs_define
class Credential:
    """
    Attributes:
        id (str):
        tenant_id (str):
        user_id (str):
        kind (CredentialKindEnum):
        issued_before_upgrade (bool):
        active (bool):
        is_protected (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        name (None | str | Unset):
        scope (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        client (CredentialClientEnum | None | Unset):
        bearer_token (None | str | Unset):
        last_used_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    user_id: str
    kind: CredentialKindEnum
    issued_before_upgrade: bool
    active: bool
    is_protected: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    name: None | str | Unset = UNSET
    scope: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    client: CredentialClientEnum | None | Unset = UNSET
    bearer_token: None | str | Unset = UNSET
    last_used_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        user_id = self.user_id

        kind = self.kind.value

        issued_before_upgrade = self.issued_before_upgrade

        active = self.active

        is_protected = self.is_protected

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        scope: None | str | Unset
        if isinstance(self.scope, Unset):
            scope = UNSET
        else:
            scope = self.scope

        expires_utc: None | str | Unset
        if isinstance(self.expires_utc, Unset):
            expires_utc = UNSET
        elif isinstance(self.expires_utc, datetime.datetime):
            expires_utc = utc_text(self.expires_utc)
        else:
            expires_utc = self.expires_utc

        client: None | str | Unset
        if isinstance(self.client, Unset):
            client = UNSET
        elif isinstance(self.client, CredentialClientEnum):
            client = self.client.value
        else:
            client = self.client

        bearer_token: None | str | Unset
        if isinstance(self.bearer_token, Unset):
            bearer_token = UNSET
        else:
            bearer_token = self.bearer_token

        last_used_utc: None | str | Unset
        if isinstance(self.last_used_utc, Unset):
            last_used_utc = UNSET
        elif isinstance(self.last_used_utc, datetime.datetime):
            last_used_utc = utc_text(self.last_used_utc)
        else:
            last_used_utc = self.last_used_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "UserId": user_id,
                "Kind": kind,
                "IssuedBeforeUpgrade": issued_before_upgrade,
                "Active": active,
                "IsProtected": is_protected,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if name is not UNSET:
            field_dict["Name"] = name
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if client is not UNSET:
            field_dict["Client"] = client
        if bearer_token is not UNSET:
            field_dict["BearerToken"] = bearer_token
        if last_used_utc is not UNSET:
            field_dict["LastUsedUtc"] = last_used_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        user_id = d.pop("UserId")

        kind = CredentialKindEnum(d.pop("Kind"))

        issued_before_upgrade = d.pop("IssuedBeforeUpgrade")

        active = d.pop("Active")

        is_protected = d.pop("IsProtected")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_scope(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        scope = _parse_scope(d.pop("Scope", UNSET))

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

        def _parse_bearer_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        bearer_token = _parse_bearer_token(d.pop("BearerToken", UNSET))

        def _parse_last_used_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_used_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_used_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_used_utc = _parse_last_used_utc(d.pop("LastUsedUtc", UNSET))

        credential = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            kind=kind,
            issued_before_upgrade=issued_before_upgrade,
            active=active,
            is_protected=is_protected,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            name=name,
            scope=scope,
            expires_utc=expires_utc,
            client=client,
            bearer_token=bearer_token,
            last_used_utc=last_used_utc,
        )

        credential.additional_properties = d
        return credential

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
