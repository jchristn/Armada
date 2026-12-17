from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.readiness_severity_enum import ReadinessSeverityEnum
from ..wire import camel_names

T = TypeVar("T", bound="LandingPreviewIssue")

_WIRE_NAMES = camel_names(
    "Code",
    "Severity",
    "Title",
    "Message",
)


@_attrs_define
class LandingPreviewIssue:
    """
    Attributes:
        code (str):
        severity (ReadinessSeverityEnum):
        title (str):
        message (str):
    """

    code: str
    severity: ReadinessSeverityEnum
    title: str
    message: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        code = self.code

        severity = self.severity.value

        title = self.title

        message = self.message

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Code": code,
                "Severity": severity,
                "Title": title,
                "Message": message,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        code = d.pop("Code")

        severity = ReadinessSeverityEnum(d.pop("Severity"))

        title = d.pop("Title")

        message = d.pop("Message")

        landing_preview_issue = cls(
            code=code,
            severity=severity,
            title=title,
            message=message,
        )

        landing_preview_issue.additional_properties = d
        return landing_preview_issue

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
