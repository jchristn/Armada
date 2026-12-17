from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_severity_enum import BlackBoxSeverityEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxImprovement")

_WIRE_NAMES = camel_names(
    "Hypothesis",
    "SourcePointers",
    "Severity",
    "Area",
    "Evidence",
    "RuleId",
    "KnownIssue",
)


@_attrs_define
class BlackBoxImprovement:
    """
    Attributes:
        hypothesis (str):
        source_pointers (list[str]):
        severity (BlackBoxSeverityEnum):
        area (None | str | Unset):
        evidence (None | str | Unset):
        rule_id (None | str | Unset):
        known_issue (None | str | Unset):
    """

    hypothesis: str
    source_pointers: list[str]
    severity: BlackBoxSeverityEnum
    area: None | str | Unset = UNSET
    evidence: None | str | Unset = UNSET
    rule_id: None | str | Unset = UNSET
    known_issue: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        hypothesis = self.hypothesis

        source_pointers = self.source_pointers

        severity = self.severity.value

        area: None | str | Unset
        if isinstance(self.area, Unset):
            area = UNSET
        else:
            area = self.area

        evidence: None | str | Unset
        if isinstance(self.evidence, Unset):
            evidence = UNSET
        else:
            evidence = self.evidence

        rule_id: None | str | Unset
        if isinstance(self.rule_id, Unset):
            rule_id = UNSET
        else:
            rule_id = self.rule_id

        known_issue: None | str | Unset
        if isinstance(self.known_issue, Unset):
            known_issue = UNSET
        else:
            known_issue = self.known_issue

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Hypothesis": hypothesis,
                "SourcePointers": source_pointers,
                "Severity": severity,
            }
        )
        if area is not UNSET:
            field_dict["Area"] = area
        if evidence is not UNSET:
            field_dict["Evidence"] = evidence
        if rule_id is not UNSET:
            field_dict["RuleId"] = rule_id
        if known_issue is not UNSET:
            field_dict["KnownIssue"] = known_issue

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        hypothesis = d.pop("Hypothesis")

        source_pointers = cast(list[str], d.pop("SourcePointers"))

        severity = BlackBoxSeverityEnum(d.pop("Severity"))

        def _parse_area(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        area = _parse_area(d.pop("Area", UNSET))

        def _parse_evidence(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evidence = _parse_evidence(d.pop("Evidence", UNSET))

        def _parse_rule_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rule_id = _parse_rule_id(d.pop("RuleId", UNSET))

        def _parse_known_issue(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        known_issue = _parse_known_issue(d.pop("KnownIssue", UNSET))

        black_box_improvement = cls(
            hypothesis=hypothesis,
            source_pointers=source_pointers,
            severity=severity,
            area=area,
            evidence=evidence,
            rule_id=rule_id,
            known_issue=known_issue,
        )

        black_box_improvement.additional_properties = d
        return black_box_improvement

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
