from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BatteryCommandOutcome")

_WIRE_NAMES = camel_names(
    "CommandLine",
    "ExitCode",
    "TimedOut",
    "Passed",
    "OutputExcerpt",
)


@_attrs_define
class BatteryCommandOutcome:
    """
    Attributes:
        command_line (str):
        exit_code (int):
        timed_out (bool):
        passed (bool):
        output_excerpt (None | str | Unset):
    """

    command_line: str
    exit_code: int
    timed_out: bool
    passed: bool
    output_excerpt: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        command_line = self.command_line

        exit_code = self.exit_code

        timed_out = self.timed_out

        passed = self.passed

        output_excerpt: None | str | Unset
        if isinstance(self.output_excerpt, Unset):
            output_excerpt = UNSET
        else:
            output_excerpt = self.output_excerpt

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CommandLine": command_line,
                "ExitCode": exit_code,
                "TimedOut": timed_out,
                "Passed": passed,
            }
        )
        if output_excerpt is not UNSET:
            field_dict["OutputExcerpt"] = output_excerpt

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        command_line = d.pop("CommandLine")

        exit_code = d.pop("ExitCode")

        timed_out = d.pop("TimedOut")

        passed = d.pop("Passed")

        def _parse_output_excerpt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        output_excerpt = _parse_output_excerpt(d.pop("OutputExcerpt", UNSET))

        battery_command_outcome = cls(
            command_line=command_line,
            exit_code=exit_code,
            timed_out=timed_out,
            passed=passed,
            output_excerpt=output_excerpt,
        )

        battery_command_outcome.additional_properties = d
        return battery_command_outcome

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
