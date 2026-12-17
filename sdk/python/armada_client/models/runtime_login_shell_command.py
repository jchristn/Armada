from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.host_shell_enum import HostShellEnum
from ..wire import camel_names

T = TypeVar("T", bound="RuntimeLoginShellCommand")

_WIRE_NAMES = camel_names(
    "Shell",
    "Command",
)


@_attrs_define
class RuntimeLoginShellCommand:
    """
    Attributes:
        shell (HostShellEnum):
        command (str):
    """

    shell: HostShellEnum
    command: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        shell = self.shell.value

        command = self.command

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Shell": shell,
                "Command": command,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        shell = HostShellEnum(d.pop("Shell"))

        command = d.pop("Command")

        runtime_login_shell_command = cls(
            shell=shell,
            command=command,
        )

        runtime_login_shell_command.additional_properties = d
        return runtime_login_shell_command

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
