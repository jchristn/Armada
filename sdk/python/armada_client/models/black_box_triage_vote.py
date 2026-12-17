from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_triage_enum import BlackBoxTriageEnum
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxTriageVote")

_WIRE_NAMES = camel_names(
    "RuleId",
    "Verdict",
    "Weight",
)


@_attrs_define
class BlackBoxTriageVote:
    """
    Attributes:
        rule_id (str):
        verdict (BlackBoxTriageEnum):
        weight (int):
    """

    rule_id: str
    verdict: BlackBoxTriageEnum
    weight: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rule_id = self.rule_id

        verdict = self.verdict.value

        weight = self.weight

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RuleId": rule_id,
                "Verdict": verdict,
                "Weight": weight,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rule_id = d.pop("RuleId")

        verdict = BlackBoxTriageEnum(d.pop("Verdict"))

        weight = d.pop("Weight")

        black_box_triage_vote = cls(
            rule_id=rule_id,
            verdict=verdict,
            weight=weight,
        )

        black_box_triage_vote.additional_properties = d
        return black_box_triage_vote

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
