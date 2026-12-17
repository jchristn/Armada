from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="StageFinding")

_WIRE_NAMES = camel_names(
    "severity",
    "scenario",
    "file",
    "line",
    "requiredFix",
)


@_attrs_define
class StageFinding:
    """
    Attributes:
        severity (str):
        scenario (str):
        file (None | str | Unset):
        line (int | None | Unset):
        required_fix (None | str | Unset):
    """

    severity: str
    scenario: str
    file: None | str | Unset = UNSET
    line: int | None | Unset = UNSET
    required_fix: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        severity = self.severity

        scenario = self.scenario

        file: None | str | Unset
        if isinstance(self.file, Unset):
            file = UNSET
        else:
            file = self.file

        line: int | None | Unset
        if isinstance(self.line, Unset):
            line = UNSET
        else:
            line = self.line

        required_fix: None | str | Unset
        if isinstance(self.required_fix, Unset):
            required_fix = UNSET
        else:
            required_fix = self.required_fix

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "severity": severity,
                "scenario": scenario,
            }
        )
        if file is not UNSET:
            field_dict["file"] = file
        if line is not UNSET:
            field_dict["line"] = line
        if required_fix is not UNSET:
            field_dict["requiredFix"] = required_fix

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        severity = d.pop("severity")

        scenario = d.pop("scenario")

        def _parse_file(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        file = _parse_file(d.pop("file", UNSET))

        def _parse_line(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        line = _parse_line(d.pop("line", UNSET))

        def _parse_required_fix(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        required_fix = _parse_required_fix(d.pop("requiredFix", UNSET))

        stage_finding = cls(
            severity=severity,
            scenario=scenario,
            file=file,
            line=line,
            required_fix=required_fix,
        )

        stage_finding.additional_properties = d
        return stage_finding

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
