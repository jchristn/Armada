from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelEvaluationSubjectiveGrade")

_WIRE_NAMES = camel_names(
    "ResultId",
    "Passed",
    "TaskKey",
    "Note",
)


@_attrs_define
class ModelEvaluationSubjectiveGrade:
    """
    Attributes:
        result_id (str):
        passed (bool):
        task_key (None | str | Unset):
        note (None | str | Unset):
    """

    result_id: str
    passed: bool
    task_key: None | str | Unset = UNSET
    note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        result_id = self.result_id

        passed = self.passed

        task_key: None | str | Unset
        if isinstance(self.task_key, Unset):
            task_key = UNSET
        else:
            task_key = self.task_key

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "ResultId": result_id,
                "Passed": passed,
            }
        )
        if task_key is not UNSET:
            field_dict["TaskKey"] = task_key
        if note is not UNSET:
            field_dict["Note"] = note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        result_id = d.pop("ResultId")

        passed = d.pop("Passed")

        def _parse_task_key(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        task_key = _parse_task_key(d.pop("TaskKey", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        model_evaluation_subjective_grade = cls(
            result_id=result_id,
            passed=passed,
            task_key=task_key,
            note=note,
        )

        model_evaluation_subjective_grade.additional_properties = d
        return model_evaluation_subjective_grade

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
