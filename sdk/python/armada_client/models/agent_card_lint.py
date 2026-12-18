from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.agent_card_lint_finding import AgentCardLintFinding


T = TypeVar("T", bound="AgentCardLint")

_WIRE_NAMES = camel_names(
    "Passed",
    "SizeBytes",
    "LimitBytes",
    "Findings",
)


@_attrs_define
class AgentCardLint:
    """
    Attributes:
        passed (bool):
        size_bytes (int):
        limit_bytes (int):
        findings (list[AgentCardLintFinding]):
    """

    passed: bool
    size_bytes: int
    limit_bytes: int
    findings: list[AgentCardLintFinding]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        passed = self.passed

        size_bytes = self.size_bytes

        limit_bytes = self.limit_bytes

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Passed": passed,
                "SizeBytes": size_bytes,
                "LimitBytes": limit_bytes,
                "Findings": findings,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.agent_card_lint_finding import AgentCardLintFinding  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        passed = d.pop("Passed")

        size_bytes = d.pop("SizeBytes")

        limit_bytes = d.pop("LimitBytes")

        findings = []
        _findings = d.pop("Findings")
        for findings_item_data in _findings:
            findings_item = AgentCardLintFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        agent_card_lint = cls(
            passed=passed,
            size_bytes=size_bytes,
            limit_bytes=limit_bytes,
            findings=findings,
        )

        agent_card_lint.additional_properties = d
        return agent_card_lint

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
