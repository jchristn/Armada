from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="PipelineSuggestion")

_WIRE_NAMES = camel_names(
    "PipelineId",
    "PipelineName",
    "Score",
    "SimilarVoyages",
    "SimilarCompleted",
    "Voyages",
    "Completed",
    "Reason",
)


@_attrs_define
class PipelineSuggestion:
    """
    Attributes:
        pipeline_id (str):
        pipeline_name (str):
        score (float):
        similar_voyages (int):
        similar_completed (int):
        voyages (int):
        completed (int):
        reason (str):
    """

    pipeline_id: str
    pipeline_name: str
    score: float
    similar_voyages: int
    similar_completed: int
    voyages: int
    completed: int
    reason: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        pipeline_id = self.pipeline_id

        pipeline_name = self.pipeline_name

        score = self.score

        similar_voyages = self.similar_voyages

        similar_completed = self.similar_completed

        voyages = self.voyages

        completed = self.completed

        reason = self.reason

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PipelineId": pipeline_id,
                "PipelineName": pipeline_name,
                "Score": score,
                "SimilarVoyages": similar_voyages,
                "SimilarCompleted": similar_completed,
                "Voyages": voyages,
                "Completed": completed,
                "Reason": reason,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        pipeline_id = d.pop("PipelineId")

        pipeline_name = d.pop("PipelineName")

        score = d.pop("Score")

        similar_voyages = d.pop("SimilarVoyages")

        similar_completed = d.pop("SimilarCompleted")

        voyages = d.pop("Voyages")

        completed = d.pop("Completed")

        reason = d.pop("Reason")

        pipeline_suggestion = cls(
            pipeline_id=pipeline_id,
            pipeline_name=pipeline_name,
            score=score,
            similar_voyages=similar_voyages,
            similar_completed=similar_completed,
            voyages=voyages,
            completed=completed,
            reason=reason,
        )

        pipeline_suggestion.additional_properties = d
        return pipeline_suggestion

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
