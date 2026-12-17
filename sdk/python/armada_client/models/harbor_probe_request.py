from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="HarborProbeRequest")

_WIRE_NAMES = camel_names(
    "Executable",
    "Arguments",
    "WorkingDirectory",
    "TimeoutMs",
)


@_attrs_define
class HarborProbeRequest:
    """
    Attributes:
        executable (str | Unset):
        arguments (list[str] | Unset):
        working_directory (str | Unset):
        timeout_ms (int | Unset):
    """

    executable: str | Unset = UNSET
    arguments: list[str] | Unset = UNSET
    working_directory: str | Unset = UNSET
    timeout_ms: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        executable = self.executable

        arguments: list[str] | Unset = UNSET
        if not isinstance(self.arguments, Unset):
            arguments = self.arguments

        working_directory = self.working_directory

        timeout_ms = self.timeout_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if executable is not UNSET:
            field_dict["Executable"] = executable
        if arguments is not UNSET:
            field_dict["Arguments"] = arguments
        if working_directory is not UNSET:
            field_dict["WorkingDirectory"] = working_directory
        if timeout_ms is not UNSET:
            field_dict["TimeoutMs"] = timeout_ms

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        executable = d.pop("Executable", UNSET)

        arguments = cast(list[str], d.pop("Arguments", UNSET))

        working_directory = d.pop("WorkingDirectory", UNSET)

        timeout_ms = d.pop("TimeoutMs", UNSET)

        harbor_probe_request = cls(
            executable=executable,
            arguments=arguments,
            working_directory=working_directory,
            timeout_ms=timeout_ms,
        )

        harbor_probe_request.additional_properties = d
        return harbor_probe_request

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
