from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.host_platform_enum import HostPlatformEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.runtime_login_shell_command import RuntimeLoginShellCommand
    from ..models.runtime_login_sign_in_note import RuntimeLoginSignInNote


T = TypeVar("T", bound="RuntimeLoginSignIn")

_WIRE_NAMES = camel_names(
    "LoginId",
    "HostPlatform",
    "Commands",
    "Notes",
    "NoteDetails",
    "CanOpenTerminal",
    "ConfigDirectory",
)


@_attrs_define
class RuntimeLoginSignIn:
    """
    Attributes:
        login_id (str):
        host_platform (HostPlatformEnum):
        commands (list[RuntimeLoginShellCommand]):
        notes (list[str]):
        note_details (list[RuntimeLoginSignInNote]):
        can_open_terminal (bool):
        config_directory (None | str | Unset):
    """

    login_id: str
    host_platform: HostPlatformEnum
    commands: list[RuntimeLoginShellCommand]
    notes: list[str]
    note_details: list[RuntimeLoginSignInNote]
    can_open_terminal: bool
    config_directory: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        login_id = self.login_id

        host_platform = self.host_platform.value

        commands = []
        for commands_item_data in self.commands:
            commands_item = commands_item_data.to_dict()
            commands.append(commands_item)

        notes = self.notes

        note_details = []
        for note_details_item_data in self.note_details:
            note_details_item = note_details_item_data.to_dict()
            note_details.append(note_details_item)

        can_open_terminal = self.can_open_terminal

        config_directory: None | str | Unset
        if isinstance(self.config_directory, Unset):
            config_directory = UNSET
        else:
            config_directory = self.config_directory

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "LoginId": login_id,
                "HostPlatform": host_platform,
                "Commands": commands,
                "Notes": notes,
                "NoteDetails": note_details,
                "CanOpenTerminal": can_open_terminal,
            }
        )
        if config_directory is not UNSET:
            field_dict["ConfigDirectory"] = config_directory

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.runtime_login_shell_command import RuntimeLoginShellCommand  # noqa: PLC0415
        from ..models.runtime_login_sign_in_note import RuntimeLoginSignInNote  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        login_id = d.pop("LoginId")

        host_platform = HostPlatformEnum(d.pop("HostPlatform"))

        commands = []
        _commands = d.pop("Commands")
        for commands_item_data in _commands:
            commands_item = RuntimeLoginShellCommand.from_dict(commands_item_data)

            commands.append(commands_item)

        notes = cast(list[str], d.pop("Notes"))

        note_details = []
        _note_details = d.pop("NoteDetails")
        for note_details_item_data in _note_details:
            note_details_item = RuntimeLoginSignInNote.from_dict(note_details_item_data)

            note_details.append(note_details_item)

        can_open_terminal = d.pop("CanOpenTerminal")

        def _parse_config_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        config_directory = _parse_config_directory(d.pop("ConfigDirectory", UNSET))

        runtime_login_sign_in = cls(
            login_id=login_id,
            host_platform=host_platform,
            commands=commands,
            notes=notes,
            note_details=note_details,
            can_open_terminal=can_open_terminal,
            config_directory=config_directory,
        )

        runtime_login_sign_in.additional_properties = d
        return runtime_login_sign_in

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
