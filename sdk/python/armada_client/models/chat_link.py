from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.chat_link_kind_enum import ChatLinkKindEnum
from ..models.chat_listen_enum import ChatListenEnum
from ..models.chat_posters_enum import ChatPostersEnum
from ..models.chat_show_enum import ChatShowEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ChatLink")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "ConnectionId",
    "ChannelId",
    "Kind",
    "Posters",
    "UserIds",
    "Listen",
    "Show",
    "HasOutsidePeople",
    "OutsidersMayWake",
    "Enabled",
    "AnswerKinds",
    "CreatedUtc",
    "LastUpdateUtc",
    "ChannelName",
    "EmployeeId",
    "LineageId",
    "CreatedByUserId",
)


@_attrs_define
class ChatLink:
    """
    Attributes:
        id (str):
        tenant_id (str):
        connection_id (str):
        channel_id (str):
        kind (ChatLinkKindEnum):
        posters (ChatPostersEnum):
        user_ids (list[str]):
        listen (ChatListenEnum):
        show (ChatShowEnum):
        has_outside_people (bool):
        outsiders_may_wake (bool):
        enabled (bool):
        answer_kinds (list[str]):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        channel_name (None | str | Unset):
        employee_id (None | str | Unset):
        lineage_id (None | str | Unset):
        created_by_user_id (None | str | Unset):
    """

    id: str
    tenant_id: str
    connection_id: str
    channel_id: str
    kind: ChatLinkKindEnum
    posters: ChatPostersEnum
    user_ids: list[str]
    listen: ChatListenEnum
    show: ChatShowEnum
    has_outside_people: bool
    outsiders_may_wake: bool
    enabled: bool
    answer_kinds: list[str]
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    channel_name: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    created_by_user_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        connection_id = self.connection_id

        channel_id = self.channel_id

        kind = self.kind.value

        posters = self.posters.value

        user_ids = self.user_ids

        listen = self.listen.value

        show = self.show.value

        has_outside_people = self.has_outside_people

        outsiders_may_wake = self.outsiders_may_wake

        enabled = self.enabled

        answer_kinds = self.answer_kinds

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        channel_name: None | str | Unset
        if isinstance(self.channel_name, Unset):
            channel_name = UNSET
        else:
            channel_name = self.channel_name

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        created_by_user_id: None | str | Unset
        if isinstance(self.created_by_user_id, Unset):
            created_by_user_id = UNSET
        else:
            created_by_user_id = self.created_by_user_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "ConnectionId": connection_id,
                "ChannelId": channel_id,
                "Kind": kind,
                "Posters": posters,
                "UserIds": user_ids,
                "Listen": listen,
                "Show": show,
                "HasOutsidePeople": has_outside_people,
                "OutsidersMayWake": outsiders_may_wake,
                "Enabled": enabled,
                "AnswerKinds": answer_kinds,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if channel_name is not UNSET:
            field_dict["ChannelName"] = channel_name
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if created_by_user_id is not UNSET:
            field_dict["CreatedByUserId"] = created_by_user_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        connection_id = d.pop("ConnectionId")

        channel_id = d.pop("ChannelId")

        kind = ChatLinkKindEnum(d.pop("Kind"))

        posters = ChatPostersEnum(d.pop("Posters"))

        user_ids = cast(list[str], d.pop("UserIds"))

        listen = ChatListenEnum(d.pop("Listen"))

        show = ChatShowEnum(d.pop("Show"))

        has_outside_people = d.pop("HasOutsidePeople")

        outsiders_may_wake = d.pop("OutsidersMayWake")

        enabled = d.pop("Enabled")

        answer_kinds = cast(list[str], d.pop("AnswerKinds"))

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_channel_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        channel_name = _parse_channel_name(d.pop("ChannelName", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_created_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        created_by_user_id = _parse_created_by_user_id(d.pop("CreatedByUserId", UNSET))

        chat_link = cls(
            id=id,
            tenant_id=tenant_id,
            connection_id=connection_id,
            channel_id=channel_id,
            kind=kind,
            posters=posters,
            user_ids=user_ids,
            listen=listen,
            show=show,
            has_outside_people=has_outside_people,
            outsiders_may_wake=outsiders_may_wake,
            enabled=enabled,
            answer_kinds=answer_kinds,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            channel_name=channel_name,
            employee_id=employee_id,
            lineage_id=lineage_id,
            created_by_user_id=created_by_user_id,
        )

        chat_link.additional_properties = d
        return chat_link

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
