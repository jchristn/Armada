from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.workspace_terminal_location_enum import WorkspaceTerminalLocationEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceOpenTerminalResult")

_WIRE_NAMES = camel_names(
    "Opened",
    "Location",
    "Path",
    "HostName",
    "Message",
)


@_attrs_define
class WorkspaceOpenTerminalResult:
    """
    Attributes:
        opened (bool):
        location (WorkspaceTerminalLocationEnum):
        path (None | str | Unset):
        host_name (None | str | Unset):
        message (None | str | Unset):
    """

    opened: bool
    location: WorkspaceTerminalLocationEnum
    path: None | str | Unset = UNSET
    host_name: None | str | Unset = UNSET
    message: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        opened = self.opened

        location = self.location.value

        path: None | str | Unset
        if isinstance(self.path, Unset):
            path = UNSET
        else:
            path = self.path

        host_name: None | str | Unset
        if isinstance(self.host_name, Unset):
            host_name = UNSET
        else:
            host_name = self.host_name

        message: None | str | Unset
        if isinstance(self.message, Unset):
            message = UNSET
        else:
            message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Opened": opened,
                "Location": location,
            }
        )
        if path is not UNSET:
            field_dict["Path"] = path
        if host_name is not UNSET:
            field_dict["HostName"] = host_name
        if message is not UNSET:
            field_dict["Message"] = message

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        opened = d.pop("Opened")

        location = WorkspaceTerminalLocationEnum(d.pop("Location"))

        def _parse_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        path = _parse_path(d.pop("Path", UNSET))

        def _parse_host_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host_name = _parse_host_name(d.pop("HostName", UNSET))

        def _parse_message(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message = _parse_message(d.pop("Message", UNSET))

        workspace_open_terminal_result = cls(
            opened=opened,
            location=location,
            path=path,
            host_name=host_name,
            message=message,
        )

        workspace_open_terminal_result.additional_properties = d
        return workspace_open_terminal_result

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
