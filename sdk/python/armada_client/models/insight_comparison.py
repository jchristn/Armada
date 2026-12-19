from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.insight_verdict_enum import InsightVerdictEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.insight_value import InsightValue


T = TypeVar("T", bound="InsightComparison")

_WIRE_NAMES = camel_names(
    "Key",
    "DefinitionId",
    "Before",
    "After",
    "Verdict",
    "Text",
)


@_attrs_define
class InsightComparison:
    """
    Attributes:
        key (str):
        definition_id (str):
        before (InsightValue):
        after (InsightValue):
        verdict (InsightVerdictEnum):
        text (str):
    """

    key: str
    definition_id: str
    before: InsightValue
    after: InsightValue
    verdict: InsightVerdictEnum
    text: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        definition_id = self.definition_id

        before = self.before.to_dict()

        after = self.after.to_dict()

        verdict = self.verdict.value

        text = self.text

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "DefinitionId": definition_id,
                "Before": before,
                "After": after,
                "Verdict": verdict,
                "Text": text,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.insight_value import InsightValue  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        definition_id = d.pop("DefinitionId")

        before = InsightValue.from_dict(d.pop("Before"))

        after = InsightValue.from_dict(d.pop("After"))

        verdict = InsightVerdictEnum(d.pop("Verdict"))

        text = d.pop("Text")

        insight_comparison = cls(
            key=key,
            definition_id=definition_id,
            before=before,
            after=after,
            verdict=verdict,
            text=text,
        )

        insight_comparison.additional_properties = d
        return insight_comparison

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
