from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceExecResult")

_WIRE_NAMES = camel_names(
    "Command",
    "WorkingDirectory",
    "Host",
    "ExitCode",
    "Stdout",
    "Stderr",
    "TimedOut",
    "DurationMs",
)


@_attrs_define
class WorkspaceExecResult:
    """
    Attributes:
        command (str):
        working_directory (str):
        host (str):
        exit_code (int):
        stdout (str):
        stderr (str):
        timed_out (bool):
        duration_ms (float):
    """

    command: str
    working_directory: str
    host: str
    exit_code: int
    stdout: str
    stderr: str
    timed_out: bool
    duration_ms: float
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        command = self.command

        working_directory = self.working_directory

        host = self.host

        exit_code = self.exit_code

        stdout = self.stdout

        stderr = self.stderr

        timed_out = self.timed_out

        duration_ms = self.duration_ms

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Command": command,
                "WorkingDirectory": working_directory,
                "Host": host,
                "ExitCode": exit_code,
                "Stdout": stdout,
                "Stderr": stderr,
                "TimedOut": timed_out,
                "DurationMs": duration_ms,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        command = d.pop("Command")

        working_directory = d.pop("WorkingDirectory")

        host = d.pop("Host")

        exit_code = d.pop("ExitCode")

        stdout = d.pop("Stdout")

        stderr = d.pop("Stderr")

        timed_out = d.pop("TimedOut")

        duration_ms = d.pop("DurationMs")

        workspace_exec_result = cls(
            command=command,
            working_directory=working_directory,
            host=host,
            exit_code=exit_code,
            stdout=stdout,
            stderr=stderr,
            timed_out=timed_out,
            duration_ms=duration_ms,
        )

        workspace_exec_result.additional_properties = d
        return workspace_exec_result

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
