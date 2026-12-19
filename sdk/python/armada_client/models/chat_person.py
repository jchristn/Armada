from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ChatPerson")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "ConnectionId",
    "AccountId",
    "UserId",
    "CreatedUtc",
    "AccountName",
    "LastSeenUtc",
)


@_attrs_define
class ChatPerson:
    """
    Attributes:
        id (str):
        tenant_id (str):
        connection_id (str):
        account_id (str):
        user_id (str):
        created_utc (datetime.datetime):
        account_name (None | str | Unset):
        last_seen_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    connection_id: str
    account_id: str
    user_id: str
    created_utc: datetime.datetime
    account_name: None | str | Unset = UNSET
    last_seen_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        connection_id = self.connection_id

        account_id = self.account_id

        user_id = self.user_id

        created_utc = utc_text(self.created_utc)

        account_name: None | str | Unset
        if isinstance(self.account_name, Unset):
            account_name = UNSET
        else:
            account_name = self.account_name

        last_seen_utc: None | str | Unset
        if isinstance(self.last_seen_utc, Unset):
            last_seen_utc = UNSET
        elif isinstance(self.last_seen_utc, datetime.datetime):
            last_seen_utc = utc_text(self.last_seen_utc)
        else:
            last_seen_utc = self.last_seen_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "ConnectionId": connection_id,
                "AccountId": account_id,
                "UserId": user_id,
                "CreatedUtc": created_utc,
            }
        )
        if account_name is not UNSET:
            field_dict["AccountName"] = account_name
        if last_seen_utc is not UNSET:
            field_dict["LastSeenUtc"] = last_seen_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        connection_id = d.pop("ConnectionId")

        account_id = d.pop("AccountId")

        user_id = d.pop("UserId")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_account_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        account_name = _parse_account_name(d.pop("AccountName", UNSET))

        def _parse_last_seen_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_seen_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_seen_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_seen_utc = _parse_last_seen_utc(d.pop("LastSeenUtc", UNSET))

        chat_person = cls(
            id=id,
            tenant_id=tenant_id,
            connection_id=connection_id,
            account_id=account_id,
            user_id=user_id,
            created_utc=created_utc,
            account_name=account_name,
            last_seen_utc=last_seen_utc,
        )

        chat_person.additional_properties = d
        return chat_person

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
