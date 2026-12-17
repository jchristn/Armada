from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.brief_lint_finding import BriefLintFinding


T = TypeVar("T", bound="BriefLintResult")

_WIRE_NAMES = camel_names(
    "Findings",
    "FindingCount",
    "Clean",
    "PathsChecked",
)


@_attrs_define
class BriefLintResult:
    """
    Attributes:
        findings (list[BriefLintFinding]):
        finding_count (int):
        clean (bool):
        paths_checked (bool):
    """

    findings: list[BriefLintFinding]
    finding_count: int
    clean: bool
    paths_checked: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        finding_count = self.finding_count

        clean = self.clean

        paths_checked = self.paths_checked

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Findings": findings,
                "FindingCount": finding_count,
                "Clean": clean,
                "PathsChecked": paths_checked,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.brief_lint_finding import BriefLintFinding  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        findings = []
        _findings = d.pop("Findings")
        for findings_item_data in _findings:
            findings_item = BriefLintFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        finding_count = d.pop("FindingCount")

        clean = d.pop("Clean")

        paths_checked = d.pop("PathsChecked")

        brief_lint_result = cls(
            findings=findings,
            finding_count=finding_count,
            clean=clean,
            paths_checked=paths_checked,
        )

        brief_lint_result.additional_properties = d
        return brief_lint_result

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
