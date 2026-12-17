from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="Credential")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "BearerToken",
    "Active",
    "IsProtected",
    "CreatedUtc",
    "LastUpdateUtc",
    "Name",
)


@_attrs_define
class Credential:
    """
    Attributes:
        id (str):
        tenant_id (str):
        user_id (str):
        bearer_token (str):
        active (bool):
        is_protected (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        name (None | str | Unset):
    """

    id: str
    tenant_id: str
    user_id: str
    bearer_token: str
    active: bool
    is_protected: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        user_id = self.user_id

        bearer_token = self.bearer_token

        active = self.active

        is_protected = self.is_protected

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "UserId": user_id,
                "BearerToken": bearer_token,
                "Active": active,
                "IsProtected": is_protected,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if name is not UNSET:
            field_dict["Name"] = name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        user_id = d.pop("UserId")

        bearer_token = d.pop("BearerToken")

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

        credential = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            bearer_token=bearer_token,
            active=active,
            is_protected=is_protected,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            name=name,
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
