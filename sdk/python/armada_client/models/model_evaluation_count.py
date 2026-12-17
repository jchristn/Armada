from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelEvaluationCount")

_WIRE_NAMES = camel_names(
    "Key",
    "Label",
    "Passed",
    "Failed",
    "CouldNotRun",
    "PendingEvaluation",
    "Graded",
    "EmployeeName",
)


@_attrs_define
class ModelEvaluationCount:
    """
    Attributes:
        key (str):
        label (str):
        passed (int):
        failed (int):
        could_not_run (int):
        pending_evaluation (int):
        graded (int):
        employee_name (None | str | Unset):
    """

    key: str
    label: str
    passed: int
    failed: int
    could_not_run: int
    pending_evaluation: int
    graded: int
    employee_name: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        key = self.key

        label = self.label

        passed = self.passed

        failed = self.failed

        could_not_run = self.could_not_run

        pending_evaluation = self.pending_evaluation

        graded = self.graded

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Key": key,
                "Label": label,
                "Passed": passed,
                "Failed": failed,
                "CouldNotRun": could_not_run,
                "PendingEvaluation": pending_evaluation,
                "Graded": graded,
            }
        )
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        key = d.pop("Key")

        label = d.pop("Label")

        passed = d.pop("Passed")

        failed = d.pop("Failed")

        could_not_run = d.pop("CouldNotRun")

        pending_evaluation = d.pop("PendingEvaluation")

        graded = d.pop("Graded")

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        model_evaluation_count = cls(
            key=key,
            label=label,
            passed=passed,
            failed=failed,
            could_not_run=could_not_run,
            pending_evaluation=pending_evaluation,
            graded=graded,
            employee_name=employee_name,
        )

        model_evaluation_count.additional_properties = d
        return model_evaluation_count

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
