from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ChatChannelCheck")

_WIRE_NAMES = camel_names(
    "ChannelId",
    "Ready",
    "Message",
    "Exists",
    "AppIsIn",
    "Name",
    "HasOutsidePeople",
    "LinkId",
    "Code",
)


@_attrs_define
class ChatChannelCheck:
    """
    Attributes:
        channel_id (str):
        ready (bool):
        message (str):
        exists (bool | None | Unset):
        app_is_in (bool | None | Unset):
        name (None | str | Unset):
        has_outside_people (bool | None | Unset):
        link_id (None | str | Unset):
        code (None | str | Unset):
    """

    channel_id: str
    ready: bool
    message: str
    exists: bool | None | Unset = UNSET
    app_is_in: bool | None | Unset = UNSET
    name: None | str | Unset = UNSET
    has_outside_people: bool | None | Unset = UNSET
    link_id: None | str | Unset = UNSET
    code: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        channel_id = self.channel_id

        ready = self.ready

        message = self.message

        exists: bool | None | Unset
        if isinstance(self.exists, Unset):
            exists = UNSET
        else:
            exists = self.exists

        app_is_in: bool | None | Unset
        if isinstance(self.app_is_in, Unset):
            app_is_in = UNSET
        else:
            app_is_in = self.app_is_in

        name: None | str | Unset
        if isinstance(self.name, Unset):
            name = UNSET
        else:
            name = self.name

        has_outside_people: bool | None | Unset
        if isinstance(self.has_outside_people, Unset):
            has_outside_people = UNSET
        else:
            has_outside_people = self.has_outside_people

        link_id: None | str | Unset
        if isinstance(self.link_id, Unset):
            link_id = UNSET
        else:
            link_id = self.link_id

        code: None | str | Unset
        if isinstance(self.code, Unset):
            code = UNSET
        else:
            code = self.code

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ChannelId": channel_id,
                "Ready": ready,
                "Message": message,
            }
        )
        if exists is not UNSET:
            field_dict["Exists"] = exists
        if app_is_in is not UNSET:
            field_dict["AppIsIn"] = app_is_in
        if name is not UNSET:
            field_dict["Name"] = name
        if has_outside_people is not UNSET:
            field_dict["HasOutsidePeople"] = has_outside_people
        if link_id is not UNSET:
            field_dict["LinkId"] = link_id
        if code is not UNSET:
            field_dict["Code"] = code

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        channel_id = d.pop("ChannelId")

        ready = d.pop("Ready")

        message = d.pop("Message")

        def _parse_exists(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        exists = _parse_exists(d.pop("Exists", UNSET))

        def _parse_app_is_in(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        app_is_in = _parse_app_is_in(d.pop("AppIsIn", UNSET))

        def _parse_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        name = _parse_name(d.pop("Name", UNSET))

        def _parse_has_outside_people(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        has_outside_people = _parse_has_outside_people(d.pop("HasOutsidePeople", UNSET))

        def _parse_link_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        link_id = _parse_link_id(d.pop("LinkId", UNSET))

        def _parse_code(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        code = _parse_code(d.pop("Code", UNSET))

        chat_channel_check = cls(
            channel_id=channel_id,
            ready=ready,
            message=message,
            exists=exists,
            app_is_in=app_is_in,
            name=name,
            has_outside_people=has_outside_people,
            link_id=link_id,
            code=code,
        )

        chat_channel_check.additional_properties = d
        return chat_channel_check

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
