from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_redaction_rule_count import BlackBoxRedactionRuleCount


T = TypeVar("T", bound="BlackBoxRedaction")

_WIRE_NAMES = camel_names(
    "RulesApplied",
    "RedactedCount",
)


@_attrs_define
class BlackBoxRedaction:
    """
    Attributes:
        rules_applied (list[BlackBoxRedactionRuleCount]):
        redacted_count (int):
    """

    rules_applied: list[BlackBoxRedactionRuleCount]
    redacted_count: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rules_applied = []
        for rules_applied_item_data in self.rules_applied:
            rules_applied_item = rules_applied_item_data.to_dict()
            rules_applied.append(rules_applied_item)

        redacted_count = self.redacted_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RulesApplied": rules_applied,
                "RedactedCount": redacted_count,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_redaction_rule_count import BlackBoxRedactionRuleCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rules_applied = []
        _rules_applied = d.pop("RulesApplied")
        for rules_applied_item_data in _rules_applied:
            rules_applied_item = BlackBoxRedactionRuleCount.from_dict(rules_applied_item_data)

            rules_applied.append(rules_applied_item)

        redacted_count = d.pop("RedactedCount")

        black_box_redaction = cls(
            rules_applied=rules_applied,
            redacted_count=redacted_count,
        )

        black_box_redaction.additional_properties = d
        return black_box_redaction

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
