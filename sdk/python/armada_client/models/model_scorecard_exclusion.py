from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ModelScorecardExclusion")

_WIRE_NAMES = camel_names(
    "Rule",
    "Description",
    "Removed",
)


@_attrs_define
class ModelScorecardExclusion:
    """
    Attributes:
        rule (str):
        description (str):
        removed (int):
    """

    rule: str
    description: str
    removed: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rule = self.rule

        description = self.description

        removed = self.removed

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Rule": rule,
                "Description": description,
                "Removed": removed,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rule = d.pop("Rule")

        description = d.pop("Description")

        removed = d.pop("Removed")

        model_scorecard_exclusion = cls(
            rule=rule,
            description=description,
            removed=removed,
        )

        model_scorecard_exclusion.additional_properties = d
        return model_scorecard_exclusion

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
