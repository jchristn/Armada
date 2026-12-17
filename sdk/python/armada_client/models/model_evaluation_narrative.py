from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_evaluation_narrative_status_enum import ModelEvaluationNarrativeStatusEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_evaluation_finding import ModelEvaluationFinding
    from ..models.model_evaluation_subjective_grade import ModelEvaluationSubjectiveGrade


T = TypeVar("T", bound="ModelEvaluationNarrative")

_WIRE_NAMES = camel_names(
    "Status",
    "Strengths",
    "Weaknesses",
    "ObservedProblems",
    "SubjectiveGrades",
    "Reason",
    "HowToWork",
    "RejectedOutput",
)


@_attrs_define
class ModelEvaluationNarrative:
    """
    Attributes:
        status (ModelEvaluationNarrativeStatusEnum):
        strengths (list[ModelEvaluationFinding]):
        weaknesses (list[ModelEvaluationFinding]):
        observed_problems (list[str]):
        subjective_grades (list[ModelEvaluationSubjectiveGrade]):
        reason (None | str | Unset):
        how_to_work (None | str | Unset):
        rejected_output (None | str | Unset):
    """

    status: ModelEvaluationNarrativeStatusEnum
    strengths: list[ModelEvaluationFinding]
    weaknesses: list[ModelEvaluationFinding]
    observed_problems: list[str]
    subjective_grades: list[ModelEvaluationSubjectiveGrade]
    reason: None | str | Unset = UNSET
    how_to_work: None | str | Unset = UNSET
    rejected_output: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        status = self.status.value

        strengths = []
        for strengths_item_data in self.strengths:
            strengths_item = strengths_item_data.to_dict()
            strengths.append(strengths_item)

        weaknesses = []
        for weaknesses_item_data in self.weaknesses:
            weaknesses_item = weaknesses_item_data.to_dict()
            weaknesses.append(weaknesses_item)

        observed_problems = self.observed_problems

        subjective_grades = []
        for subjective_grades_item_data in self.subjective_grades:
            subjective_grades_item = subjective_grades_item_data.to_dict()
            subjective_grades.append(subjective_grades_item)

        reason: None | str | Unset
        if isinstance(self.reason, Unset):
            reason = UNSET
        else:
            reason = self.reason

        how_to_work: None | str | Unset
        if isinstance(self.how_to_work, Unset):
            how_to_work = UNSET
        else:
            how_to_work = self.how_to_work

        rejected_output: None | str | Unset
        if isinstance(self.rejected_output, Unset):
            rejected_output = UNSET
        else:
            rejected_output = self.rejected_output

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Status": status,
                "Strengths": strengths,
                "Weaknesses": weaknesses,
                "ObservedProblems": observed_problems,
                "SubjectiveGrades": subjective_grades,
            }
        )
        if reason is not UNSET:
            field_dict["Reason"] = reason
        if how_to_work is not UNSET:
            field_dict["HowToWork"] = how_to_work
        if rejected_output is not UNSET:
            field_dict["RejectedOutput"] = rejected_output

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_evaluation_finding import ModelEvaluationFinding  # noqa: PLC0415
        from ..models.model_evaluation_subjective_grade import ModelEvaluationSubjectiveGrade  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        status = ModelEvaluationNarrativeStatusEnum(d.pop("Status"))

        strengths = []
        _strengths = d.pop("Strengths")
        for strengths_item_data in _strengths:
            strengths_item = ModelEvaluationFinding.from_dict(strengths_item_data)

            strengths.append(strengths_item)

        weaknesses = []
        _weaknesses = d.pop("Weaknesses")
        for weaknesses_item_data in _weaknesses:
            weaknesses_item = ModelEvaluationFinding.from_dict(weaknesses_item_data)

            weaknesses.append(weaknesses_item)

        observed_problems = cast(list[str], d.pop("ObservedProblems"))

        subjective_grades = []
        _subjective_grades = d.pop("SubjectiveGrades")
        for subjective_grades_item_data in _subjective_grades:
            subjective_grades_item = ModelEvaluationSubjectiveGrade.from_dict(subjective_grades_item_data)

            subjective_grades.append(subjective_grades_item)

        def _parse_reason(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        reason = _parse_reason(d.pop("Reason", UNSET))

        def _parse_how_to_work(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        how_to_work = _parse_how_to_work(d.pop("HowToWork", UNSET))

        def _parse_rejected_output(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        rejected_output = _parse_rejected_output(d.pop("RejectedOutput", UNSET))

        model_evaluation_narrative = cls(
            status=status,
            strengths=strengths,
            weaknesses=weaknesses,
            observed_problems=observed_problems,
            subjective_grades=subjective_grades,
            reason=reason,
            how_to_work=how_to_work,
            rejected_output=rejected_output,
        )

        model_evaluation_narrative.additional_properties = d
        return model_evaluation_narrative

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
