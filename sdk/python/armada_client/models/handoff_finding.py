from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.handoff_finding_severity_enum import HandoffFindingSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="HandoffFinding")

_WIRE_NAMES = camel_names(
    "Number",
    "Severity",
    "Summary",
    "File",
    "Line",
    "RequiredFix",
    "FindingId",
)


@_attrs_define
class HandoffFinding:
    """
    Attributes:
        number (int):
        severity (HandoffFindingSeverityEnum):
        summary (str):
        file (None | str | Unset):
        line (int | None | Unset):
        required_fix (None | str | Unset):
        finding_id (None | str | Unset):
    """

    number: int
    severity: HandoffFindingSeverityEnum
    summary: str
    file: None | str | Unset = UNSET
    line: int | None | Unset = UNSET
    required_fix: None | str | Unset = UNSET
    finding_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        number = self.number

        severity = self.severity.value

        summary = self.summary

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

        finding_id: None | str | Unset
        if isinstance(self.finding_id, Unset):
            finding_id = UNSET
        else:
            finding_id = self.finding_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Number": number,
                "Severity": severity,
                "Summary": summary,
            }
        )
        if file is not UNSET:
            field_dict["File"] = file
        if line is not UNSET:
            field_dict["Line"] = line
        if required_fix is not UNSET:
            field_dict["RequiredFix"] = required_fix
        if finding_id is not UNSET:
            field_dict["FindingId"] = finding_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        number = d.pop("Number")

        severity = HandoffFindingSeverityEnum(d.pop("Severity"))

        summary = d.pop("Summary")

        def _parse_file(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        file = _parse_file(d.pop("File", UNSET))

        def _parse_line(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        line = _parse_line(d.pop("Line", UNSET))

        def _parse_required_fix(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        required_fix = _parse_required_fix(d.pop("RequiredFix", UNSET))

        def _parse_finding_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        finding_id = _parse_finding_id(d.pop("FindingId", UNSET))

        handoff_finding = cls(
            number=number,
            severity=severity,
            summary=summary,
            file=file,
            line=line,
            required_fix=required_fix,
            finding_id=finding_id,
        )

        handoff_finding.additional_properties = d
        return handoff_finding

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
