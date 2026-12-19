from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.chat_provider_enum import ChatProviderEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ChatMessageSource")

_WIRE_NAMES = camel_names(
    "Provider",
    "ConnectionId",
    "IsDirect",
    "ConnectionName",
    "LinkId",
    "ChannelName",
    "EditedUtc",
    "DeletedUtc",
)


@_attrs_define
class ChatMessageSource:
    """
    Attributes:
        provider (ChatProviderEnum):
        connection_id (str):
        is_direct (bool):
        connection_name (None | str | Unset):
        link_id (None | str | Unset):
        channel_name (None | str | Unset):
        edited_utc (datetime.datetime | None | Unset):
        deleted_utc (datetime.datetime | None | Unset):
    """

    provider: ChatProviderEnum
    connection_id: str
    is_direct: bool
    connection_name: None | str | Unset = UNSET
    link_id: None | str | Unset = UNSET
    channel_name: None | str | Unset = UNSET
    edited_utc: datetime.datetime | None | Unset = UNSET
    deleted_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        provider = self.provider.value

        connection_id = self.connection_id

        is_direct = self.is_direct

        connection_name: None | str | Unset
        if isinstance(self.connection_name, Unset):
            connection_name = UNSET
        else:
            connection_name = self.connection_name

        link_id: None | str | Unset
        if isinstance(self.link_id, Unset):
            link_id = UNSET
        else:
            link_id = self.link_id

        channel_name: None | str | Unset
        if isinstance(self.channel_name, Unset):
            channel_name = UNSET
        else:
            channel_name = self.channel_name

        edited_utc: None | str | Unset
        if isinstance(self.edited_utc, Unset):
            edited_utc = UNSET
        elif isinstance(self.edited_utc, datetime.datetime):
            edited_utc = utc_text(self.edited_utc)
        else:
            edited_utc = self.edited_utc

        deleted_utc: None | str | Unset
        if isinstance(self.deleted_utc, Unset):
            deleted_utc = UNSET
        elif isinstance(self.deleted_utc, datetime.datetime):
            deleted_utc = utc_text(self.deleted_utc)
        else:
            deleted_utc = self.deleted_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Provider": provider,
                "ConnectionId": connection_id,
                "IsDirect": is_direct,
            }
        )
        if connection_name is not UNSET:
            field_dict["ConnectionName"] = connection_name
        if link_id is not UNSET:
            field_dict["LinkId"] = link_id
        if channel_name is not UNSET:
            field_dict["ChannelName"] = channel_name
        if edited_utc is not UNSET:
            field_dict["EditedUtc"] = edited_utc
        if deleted_utc is not UNSET:
            field_dict["DeletedUtc"] = deleted_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        provider = ChatProviderEnum(d.pop("Provider"))

        connection_id = d.pop("ConnectionId")

        is_direct = d.pop("IsDirect")

        def _parse_connection_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        connection_name = _parse_connection_name(d.pop("ConnectionName", UNSET))

        def _parse_link_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        link_id = _parse_link_id(d.pop("LinkId", UNSET))

        def _parse_channel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        channel_name = _parse_channel_name(d.pop("ChannelName", UNSET))

        def _parse_edited_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                edited_utc_type_0 = datetime.datetime.fromisoformat(data)

                return edited_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        edited_utc = _parse_edited_utc(d.pop("EditedUtc", UNSET))

        def _parse_deleted_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                deleted_utc_type_0 = datetime.datetime.fromisoformat(data)

                return deleted_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        deleted_utc = _parse_deleted_utc(d.pop("DeletedUtc", UNSET))

        chat_message_source = cls(
            provider=provider,
            connection_id=connection_id,
            is_direct=is_direct,
            connection_name=connection_name,
            link_id=link_id,
            channel_name=channel_name,
            edited_utc=edited_utc,
            deleted_utc=deleted_utc,
        )

        chat_message_source.additional_properties = d
        return chat_message_source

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
