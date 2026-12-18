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

T = TypeVar("T", bound="CredentialInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Name",
    "Kind",
    "Scope",
    "ExpiresUtc",
    "Client",
    "BearerToken",
    "IssuedBeforeUpgrade",
    "Active",
    "IsProtected",
    "LastUsedUtc",
    "CreatedUtc",
    "LastUpdateUtc",
)


@_attrs_define
class CredentialInput:
    """
    Attributes:
        id (str | Unset):
        tenant_id (str | Unset):
        user_id (str | Unset):
        name (None | str | Unset):
        kind (CredentialKindEnum | Unset):
        scope (None | str | Unset):
        expires_utc (datetime.datetime | None | Unset):
        client (CredentialClientEnum | None | Unset):
        bearer_token (None | str | Unset):
        issued_before_upgrade (bool | Unset):
        active (bool | Unset):
        is_protected (bool | Unset):
        last_used_utc (datetime.datetime | None | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: str | Unset = UNSET
    user_id: str | Unset = UNSET
    name: None | str | Unset = UNSET
    kind: CredentialKindEnum | Unset = UNSET
    scope: None | str | Unset = UNSET
    expires_utc: datetime.datetime | None | Unset = UNSET
    client: CredentialClientEnum | None | Unset = UNSET
    bearer_token: None | str | Unset = UNSET
    issued_before_upgrade: bool | Unset = UNSET
    active: bool | Unset = UNSET
    is_protected: bool | Unset = UNSET
    last_used_utc: datetime.datetime | None | Unset = UNSET
    created_utc: datetime.datetime | Unset = UNSET
    last_update_utc: datetime.datetime | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        user_id = self.user_id

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        kind: str | Unset = UNSET
        if not isinstance(self.kind, Unset):
            kind = self.kind.value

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

        issued_before_upgrade = self.issued_before_upgrade

        active = self.active

        is_protected = self.is_protected

        last_used_utc: None | str | Unset
        if isinstance(self.last_used_utc, Unset):
            last_used_utc = UNSET
        elif isinstance(self.last_used_utc, datetime.datetime):
            last_used_utc = utc_text(self.last_used_utc)
        else:
            last_used_utc = self.last_used_utc

        created_utc: str | Unset = UNSET
        if not isinstance(self.created_utc, Unset):
            created_utc = utc_text(self.created_utc)

        last_update_utc: str | Unset = UNSET
        if not isinstance(self.last_update_utc, Unset):
            last_update_utc = utc_text(self.last_update_utc)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if id is not UNSET:
            field_dict["Id"] = id
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if name is not UNSET:
            field_dict["Name"] = name
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if scope is not UNSET:
            field_dict["Scope"] = scope
        if expires_utc is not UNSET:
            field_dict["ExpiresUtc"] = expires_utc
        if client is not UNSET:
            field_dict["Client"] = client
        if bearer_token is not UNSET:
            field_dict["BearerToken"] = bearer_token
        if issued_before_upgrade is not UNSET:
            field_dict["IssuedBeforeUpgrade"] = issued_before_upgrade
        if active is not UNSET:
            field_dict["Active"] = active
        if is_protected is not UNSET:
            field_dict["IsProtected"] = is_protected
        if last_used_utc is not UNSET:
            field_dict["LastUsedUtc"] = last_used_utc
        if created_utc is not UNSET:
            field_dict["CreatedUtc"] = created_utc
        if last_update_utc is not UNSET:
            field_dict["LastUpdateUtc"] = last_update_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id", UNSET)

        tenant_id = d.pop("TenantId", UNSET)

        user_id = d.pop("UserId", UNSET)

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        _kind = d.pop("Kind", UNSET)
        kind: CredentialKindEnum | Unset
        if isinstance(_kind, Unset):
            kind = UNSET
        else:
            kind = CredentialKindEnum(_kind)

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

        issued_before_upgrade = d.pop("IssuedBeforeUpgrade", UNSET)

        active = d.pop("Active", UNSET)

        is_protected = d.pop("IsProtected", UNSET)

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

        _created_utc = d.pop("CreatedUtc", UNSET)
        created_utc: datetime.datetime | Unset
        if isinstance(_created_utc, Unset):
            created_utc = UNSET
        else:
            created_utc = datetime.datetime.fromisoformat(_created_utc)

        _last_update_utc = d.pop("LastUpdateUtc", UNSET)
        last_update_utc: datetime.datetime | Unset
        if isinstance(_last_update_utc, Unset):
            last_update_utc = UNSET
        else:
            last_update_utc = datetime.datetime.fromisoformat(_last_update_utc)

        credential_input = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            name=name,
            kind=kind,
            scope=scope,
            expires_utc=expires_utc,
            client=client,
            bearer_token=bearer_token,
            issued_before_upgrade=issued_before_upgrade,
            active=active,
            is_protected=is_protected,
            last_used_utc=last_used_utc,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
        )

        credential_input.additional_properties = d
        return credential_input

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
