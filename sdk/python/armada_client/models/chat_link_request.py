from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.chat_link_kind_enum import ChatLinkKindEnum
from ..models.chat_listen_enum import ChatListenEnum
from ..models.chat_posters_enum import ChatPostersEnum
from ..models.chat_show_enum import ChatShowEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ChatLinkRequest")

_WIRE_NAMES = camel_names(
    "ConnectionId",
    "ChannelId",
    "Kind",
    "Employee",
    "LineageId",
    "Posters",
    "UserIds",
    "Listen",
    "Show",
    "HasOutsidePeople",
    "OutsidersMayWake",
    "Enabled",
    "AnswerKinds",
)


@_attrs_define
class ChatLinkRequest:
    """
    Attributes:
        connection_id (None | str | Unset):
        channel_id (None | str | Unset):
        kind (ChatLinkKindEnum | None | Unset):
        employee (None | str | Unset):
        lineage_id (None | str | Unset):
        posters (ChatPostersEnum | None | Unset):
        user_ids (list[str] | None | Unset):
        listen (ChatListenEnum | None | Unset):
        show (ChatShowEnum | None | Unset):
        has_outside_people (bool | None | Unset):
        outsiders_may_wake (bool | None | Unset):
        enabled (bool | None | Unset):
        answer_kinds (list[str] | None | Unset):
    """

    connection_id: None | str | Unset = UNSET
    channel_id: None | str | Unset = UNSET
    kind: ChatLinkKindEnum | None | Unset = UNSET
    employee: None | str | Unset = UNSET
    lineage_id: None | str | Unset = UNSET
    posters: ChatPostersEnum | None | Unset = UNSET
    user_ids: list[str] | None | Unset = UNSET
    listen: ChatListenEnum | None | Unset = UNSET
    show: ChatShowEnum | None | Unset = UNSET
    has_outside_people: bool | None | Unset = UNSET
    outsiders_may_wake: bool | None | Unset = UNSET
    enabled: bool | None | Unset = UNSET
    answer_kinds: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        connection_id: None | str | Unset
        if isinstance(self.connection_id, Unset):
            connection_id = UNSET
        else:
            connection_id = self.connection_id

        channel_id: None | str | Unset
        if isinstance(self.channel_id, Unset):
            channel_id = UNSET
        else:
            channel_id = self.channel_id

        kind: None | str | Unset
        if isinstance(self.kind, Unset):
            kind = UNSET
        elif isinstance(self.kind, ChatLinkKindEnum):
            kind = self.kind.value
        else:
            kind = self.kind

        employee: None | str | Unset
        if isinstance(self.employee, Unset):
            employee = UNSET
        else:
            employee = self.employee

        lineage_id: None | str | Unset
        if isinstance(self.lineage_id, Unset):
            lineage_id = UNSET
        else:
            lineage_id = self.lineage_id

        posters: None | str | Unset
        if isinstance(self.posters, Unset):
            posters = UNSET
        elif isinstance(self.posters, ChatPostersEnum):
            posters = self.posters.value
        else:
            posters = self.posters

        user_ids: list[str] | None | Unset
        if isinstance(self.user_ids, Unset):
            user_ids = UNSET
        elif isinstance(self.user_ids, list):
            user_ids = self.user_ids

        else:
            user_ids = self.user_ids

        listen: None | str | Unset
        if isinstance(self.listen, Unset):
            listen = UNSET
        elif isinstance(self.listen, ChatListenEnum):
            listen = self.listen.value
        else:
            listen = self.listen

        show: None | str | Unset
        if isinstance(self.show, Unset):
            show = UNSET
        elif isinstance(self.show, ChatShowEnum):
            show = self.show.value
        else:
            show = self.show

        has_outside_people: bool | None | Unset
        if isinstance(self.has_outside_people, Unset):
            has_outside_people = UNSET
        else:
            has_outside_people = self.has_outside_people

        outsiders_may_wake: bool | None | Unset
        if isinstance(self.outsiders_may_wake, Unset):
            outsiders_may_wake = UNSET
        else:
            outsiders_may_wake = self.outsiders_may_wake

        enabled: bool | None | Unset
        if isinstance(self.enabled, Unset):
            enabled = UNSET
        else:
            enabled = self.enabled

        answer_kinds: list[str] | None | Unset
        if isinstance(self.answer_kinds, Unset):
            answer_kinds = UNSET
        elif isinstance(self.answer_kinds, list):
            answer_kinds = self.answer_kinds

        else:
            answer_kinds = self.answer_kinds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if connection_id is not UNSET:
            field_dict["ConnectionId"] = connection_id
        if channel_id is not UNSET:
            field_dict["ChannelId"] = channel_id
        if kind is not UNSET:
            field_dict["Kind"] = kind
        if employee is not UNSET:
            field_dict["Employee"] = employee
        if lineage_id is not UNSET:
            field_dict["LineageId"] = lineage_id
        if posters is not UNSET:
            field_dict["Posters"] = posters
        if user_ids is not UNSET:
            field_dict["UserIds"] = user_ids
        if listen is not UNSET:
            field_dict["Listen"] = listen
        if show is not UNSET:
            field_dict["Show"] = show
        if has_outside_people is not UNSET:
            field_dict["HasOutsidePeople"] = has_outside_people
        if outsiders_may_wake is not UNSET:
            field_dict["OutsidersMayWake"] = outsiders_may_wake
        if enabled is not UNSET:
            field_dict["Enabled"] = enabled
        if answer_kinds is not UNSET:
            field_dict["AnswerKinds"] = answer_kinds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_connection_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        connection_id = _parse_connection_id(d.pop("ConnectionId", UNSET))

        def _parse_channel_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        channel_id = _parse_channel_id(d.pop("ChannelId", UNSET))

        def _parse_kind(data: object) -> ChatLinkKindEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                kind_type_0 = ChatLinkKindEnum(data)

                return kind_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatLinkKindEnum | None | Unset, data)

        kind = _parse_kind(d.pop("Kind", UNSET))

        def _parse_employee(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee = _parse_employee(d.pop("Employee", UNSET))

        def _parse_lineage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        lineage_id = _parse_lineage_id(d.pop("LineageId", UNSET))

        def _parse_posters(data: object) -> ChatPostersEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                posters_type_0 = ChatPostersEnum(data)

                return posters_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatPostersEnum | None | Unset, data)

        posters = _parse_posters(d.pop("Posters", UNSET))

        def _parse_user_ids(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                user_ids_type_0 = cast(list[str], data)

                return user_ids_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        user_ids = _parse_user_ids(d.pop("UserIds", UNSET))

        def _parse_listen(data: object) -> ChatListenEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                listen_type_0 = ChatListenEnum(data)

                return listen_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatListenEnum | None | Unset, data)

        listen = _parse_listen(d.pop("Listen", UNSET))

        def _parse_show(data: object) -> ChatShowEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                show_type_0 = ChatShowEnum(data)

                return show_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(ChatShowEnum | None | Unset, data)

        show = _parse_show(d.pop("Show", UNSET))

        def _parse_has_outside_people(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        has_outside_people = _parse_has_outside_people(d.pop("HasOutsidePeople", UNSET))

        def _parse_outsiders_may_wake(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        outsiders_may_wake = _parse_outsiders_may_wake(d.pop("OutsidersMayWake", UNSET))

        def _parse_enabled(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        enabled = _parse_enabled(d.pop("Enabled", UNSET))

        def _parse_answer_kinds(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                answer_kinds_type_0 = cast(list[str], data)

                return answer_kinds_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        answer_kinds = _parse_answer_kinds(d.pop("AnswerKinds", UNSET))

        chat_link_request = cls(
            connection_id=connection_id,
            channel_id=channel_id,
            kind=kind,
            employee=employee,
            lineage_id=lineage_id,
            posters=posters,
            user_ids=user_ids,
            listen=listen,
            show=show,
            has_outside_people=has_outside_people,
            outsiders_may_wake=outsiders_may_wake,
            enabled=enabled,
            answer_kinds=answer_kinds,
        )

        chat_link_request.additional_properties = d
        return chat_link_request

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
