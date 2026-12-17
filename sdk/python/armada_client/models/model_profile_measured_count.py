from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ModelProfileMeasuredCount")

_WIRE_NAMES = camel_names(
    "Key",
    "Passed",
    "Failed",
    "CouldNotRun",
    "PendingEvaluation",
    "Attempted",
)


@_attrs_define
class ModelProfileMeasuredCount:
    """
    Attributes:
        key (str):
        passed (int):
        failed (int):
        could_not_run (int):
        pending_evaluation (int):
        attempted (int):
    """

    key: str
    passed: int
    failed: int
    could_not_run: int
    pending_evaluation: int
    attempted: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        passed = self.passed

        failed = self.failed

        could_not_run = self.could_not_run

        pending_evaluation = self.pending_evaluation

        attempted = self.attempted

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "Passed": passed,
                "Failed": failed,
                "CouldNotRun": could_not_run,
                "PendingEvaluation": pending_evaluation,
                "Attempted": attempted,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        passed = d.pop("Passed")

        failed = d.pop("Failed")

        could_not_run = d.pop("CouldNotRun")

        pending_evaluation = d.pop("PendingEvaluation")

        attempted = d.pop("Attempted")

        model_profile_measured_count = cls(
            key=key,
            passed=passed,
            failed=failed,
            could_not_run=could_not_run,
            pending_evaluation=pending_evaluation,
            attempted=attempted,
        )

        model_profile_measured_count.additional_properties = d
        return model_profile_measured_count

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
