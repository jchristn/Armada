from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_confidence_enum import BlackBoxConfidenceEnum
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxFinding")

_WIRE_NAMES = camel_names(
    "RuleId",
    "Statement",
    "Confidence",
    "EvidenceRefs",
)


@_attrs_define
class BlackBoxFinding:
    """
    Attributes:
        rule_id (str):
        statement (str):
        confidence (BlackBoxConfidenceEnum):
        evidence_refs (list[str]):
    """

    rule_id: str
    statement: str
    confidence: BlackBoxConfidenceEnum
    evidence_refs: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rule_id = self.rule_id

        statement = self.statement

        confidence = self.confidence.value

        evidence_refs = self.evidence_refs

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RuleId": rule_id,
                "Statement": statement,
                "Confidence": confidence,
                "EvidenceRefs": evidence_refs,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rule_id = d.pop("RuleId")

        statement = d.pop("Statement")

        confidence = BlackBoxConfidenceEnum(d.pop("Confidence"))

        evidence_refs = cast(list[str], d.pop("EvidenceRefs"))

        black_box_finding = cls(
            rule_id=rule_id,
            statement=statement,
            confidence=confidence,
            evidence_refs=evidence_refs,
        )

        black_box_finding.additional_properties = d
        return black_box_finding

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
