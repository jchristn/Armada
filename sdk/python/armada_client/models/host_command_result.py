from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="HostCommandResult")

_WIRE_NAMES = camel_names(
    "ExitCode",
    "StandardOutput",
    "StandardError",
    "TimedOut",
    "Success",
)


@_attrs_define
class HostCommandResult:
    """
    Attributes:
        exit_code (int):
        standard_output (str):
        standard_error (str):
        timed_out (bool):
        success (bool):
    """

    exit_code: int
    standard_output: str
    standard_error: str
    timed_out: bool
    success: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        exit_code = self.exit_code

        standard_output = self.standard_output

        standard_error = self.standard_error

        timed_out = self.timed_out

        success = self.success

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ExitCode": exit_code,
                "StandardOutput": standard_output,
                "StandardError": standard_error,
                "TimedOut": timed_out,
                "Success": success,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        exit_code = d.pop("ExitCode")

        standard_output = d.pop("StandardOutput")

        standard_error = d.pop("StandardError")

        timed_out = d.pop("TimedOut")

        success = d.pop("Success")

        host_command_result = cls(
            exit_code=exit_code,
            standard_output=standard_output,
            standard_error=standard_error,
            timed_out=timed_out,
            success=success,
        )

        host_command_result.additional_properties = d
        return host_command_result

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
