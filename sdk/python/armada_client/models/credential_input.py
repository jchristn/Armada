from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="CredentialInput")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "Name",
    "BearerToken",
    "Active",
    "IsProtected",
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
        bearer_token (str | Unset):
        active (bool | Unset):
        is_protected (bool | Unset):
        created_utc (datetime.datetime | Unset):
        last_update_utc (datetime.datetime | Unset):
    """

    id: str | Unset = UNSET
    tenant_id: str | Unset = UNSET
    user_id: str | Unset = UNSET
    name: None | str | Unset = UNSET
    bearer_token: str | Unset = UNSET
    active: bool | Unset = UNSET
    is_protected: bool | Unset = UNSET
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

        bearer_token = self.bearer_token

        active = self.active

        is_protected = self.is_protected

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
        if bearer_token is not UNSET:
            field_dict["BearerToken"] = bearer_token
        if active is not UNSET:
            field_dict["Active"] = active
        if is_protected is not UNSET:
            field_dict["IsProtected"] = is_protected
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

        bearer_token = d.pop("BearerToken", UNSET)

        active = d.pop("Active", UNSET)

        is_protected = d.pop("IsProtected", UNSET)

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
            bearer_token=bearer_token,
            active=active,
            is_protected=is_protected,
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
