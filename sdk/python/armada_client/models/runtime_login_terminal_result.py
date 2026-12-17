from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.host_platform_enum import HostPlatformEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginTerminalResult")

_WIRE_NAMES = camel_names(
    "LoginId",
    "HostPlatform",
    "Opened",
    "HarborId",
    "Message",
    "Command",
    "WorkingDirectory",
)


@_attrs_define
class RuntimeLoginTerminalResult:
    """
    Attributes:
        login_id (str):
        host_platform (HostPlatformEnum):
        opened (bool):
        harbor_id (None | str | Unset):
        message (None | str | Unset):
        command (None | str | Unset):
        working_directory (None | str | Unset):
    """

    login_id: str
    host_platform: HostPlatformEnum
    opened: bool
    harbor_id: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    command: None | str | Unset = UNSET
    working_directory: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login_id = self.login_id

        host_platform = self.host_platform.value

        opened = self.opened

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        command: None | str | Unset
        if isinstance(self.command, Unset):
            command = UNSET
        else:
            command = self.command

        working_directory: None | str | Unset
        if isinstance(self.working_directory, Unset):
            working_directory = UNSET
        else:
            working_directory = self.working_directory

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "LoginId": login_id,
                "HostPlatform": host_platform,
                "Opened": opened,
            }
        )
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id
        if message is not UNSET:
            field_dict["Message"] = message
        if command is not UNSET:
            field_dict["Command"] = command
        if working_directory is not UNSET:
            field_dict["WorkingDirectory"] = working_directory

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login_id = d.pop("LoginId")

        host_platform = HostPlatformEnum(d.pop("HostPlatform"))

        opened = d.pop("Opened")

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        def _parse_command(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        command = _parse_command(d.pop("Command", UNSET))

        def _parse_working_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        working_directory = _parse_working_directory(d.pop("WorkingDirectory", UNSET))

        runtime_login_terminal_result = cls(
            login_id=login_id,
            host_platform=host_platform,
            opened=opened,
            harbor_id=harbor_id,
            message=message,
            command=command,
            working_directory=working_directory,
        )

        runtime_login_terminal_result.additional_properties = d
        return runtime_login_terminal_result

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
