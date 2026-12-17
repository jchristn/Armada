from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.brief_lint_severity_enum import BriefLintSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BriefLintFindingInput")

_WIRE_NAMES = camel_names(
    "RuleId",
    "Severity",
    "Message",
    "Excerpt",
    "Path",
    "Suggestion",
)


@_attrs_define
class BriefLintFindingInput:
    """
    Attributes:
        rule_id (str | Unset):
        severity (BriefLintSeverityEnum | Unset):
        message (str | Unset):
        excerpt (None | str | Unset):
        path (None | str | Unset):
        suggestion (None | str | Unset):
    """

    rule_id: str | Unset = UNSET
    severity: BriefLintSeverityEnum | Unset = UNSET
    message: str | Unset = UNSET
    excerpt: None | str | Unset = UNSET
    path: None | str | Unset = UNSET
    suggestion: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rule_id = self.rule_id

        severity: str | Unset = UNSET
        if not isinstance(self.severity, Unset):
            severity = self.severity.value

        message = self.message

        excerpt: None | str | Unset
        if isinstance(self.excerpt, Unset):
            excerpt = UNSET
        else:
            excerpt = self.excerpt

        path: None | str | Unset
        if isinstance(self.path, Unset):
            path = UNSET
        else:
            path = self.path

        suggestion: None | str | Unset
        if isinstance(self.suggestion, Unset):
            suggestion = UNSET
        else:
            suggestion = self.suggestion

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if severity is not UNSET:
            field_dict["Severity"] = severity
        if message is not UNSET:
            field_dict["Message"] = message
        if excerpt is not UNSET:
            field_dict["Excerpt"] = excerpt
        if path is not UNSET:
            field_dict["Path"] = path
        if suggestion is not UNSET:
            field_dict["Suggestion"] = suggestion

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rule_id = d.pop("RuleId", UNSET)

        _severity = d.pop("Severity", UNSET)
        severity: BriefLintSeverityEnum | Unset
        if isinstance(_severity, Unset):
            severity = UNSET
        else:
            severity = BriefLintSeverityEnum(_severity)

        message = d.pop("Message", UNSET)

        def _parse_excerpt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        excerpt = _parse_excerpt(d.pop("Excerpt", UNSET))

        def _parse_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        path = _parse_path(d.pop("Path", UNSET))

        def _parse_suggestion(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggestion = _parse_suggestion(d.pop("Suggestion", UNSET))

        brief_lint_finding_input = cls(
            rule_id=rule_id,
            severity=severity,
            message=message,
            excerpt=excerpt,
            path=path,
            suggestion=suggestion,
        )

        brief_lint_finding_input.additional_properties = d
        return brief_lint_finding_input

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
