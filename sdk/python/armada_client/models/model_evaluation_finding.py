from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ModelEvaluationFinding")

_WIRE_NAMES = camel_names(
    "Text",
    "Key",
    "Passed",
    "Total",
)


@_attrs_define
class ModelEvaluationFinding:
    """
    Attributes:
        text (str):
        key (str):
        passed (int):
        total (int):
    """

    text: str
    key: str
    passed: int
    total: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        text = self.text

        key = self.key

        passed = self.passed

        total = self.total

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Text": text,
                "Key": key,
                "Passed": passed,
                "Total": total,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        text = d.pop("Text")

        key = d.pop("Key")

        passed = d.pop("Passed")

        total = d.pop("Total")

        model_evaluation_finding = cls(
            text=text,
            key=key,
            passed=passed,
            total=total,
        )

        model_evaluation_finding.additional_properties = d
        return model_evaluation_finding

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
