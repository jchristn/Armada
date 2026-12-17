from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceExecRequest")

_WIRE_NAMES = camel_names(
    "Command",
    "TimeoutSeconds",
)


@_attrs_define
class WorkspaceExecRequest:
    """
    Attributes:
        command (str | Unset):
        timeout_seconds (int | Unset):
    """

    command: str | Unset = UNSET
    timeout_seconds: int | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        command = self.command

        timeout_seconds = self.timeout_seconds

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if command is not UNSET:
            field_dict["Command"] = command
        if timeout_seconds is not UNSET:
            field_dict["TimeoutSeconds"] = timeout_seconds

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        command = d.pop("Command", UNSET)

        timeout_seconds = d.pop("TimeoutSeconds", UNSET)

        workspace_exec_request = cls(
            command=command,
            timeout_seconds=timeout_seconds,
        )

        workspace_exec_request.additional_properties = d
        return workspace_exec_request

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
