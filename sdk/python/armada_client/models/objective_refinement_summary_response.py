from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.objective_suggested_slice import ObjectiveSuggestedSlice


T = TypeVar("T", bound="ObjectiveRefinementSummaryResponse")

_WIRE_NAMES = camel_names(
    "SessionId",
    "Summary",
    "AcceptanceCriteria",
    "NonGoals",
    "RolloutConstraints",
    "SuggestedSlices",
    "Method",
    "MessageId",
    "SuggestedPipelineId",
)


@_attrs_define
class ObjectiveRefinementSummaryResponse:
    """
    Attributes:
        session_id (str):
        summary (str):
        acceptance_criteria (list[str]):
        non_goals (list[str]):
        rollout_constraints (list[str]):
        suggested_slices (list[ObjectiveSuggestedSlice]):
        method (str):
        message_id (None | str | Unset):
        suggested_pipeline_id (None | str | Unset):
    """

    session_id: str
    summary: str
    acceptance_criteria: list[str]
    non_goals: list[str]
    rollout_constraints: list[str]
    suggested_slices: list[ObjectiveSuggestedSlice]
    method: str
    message_id: None | str | Unset = UNSET
    suggested_pipeline_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        session_id = self.session_id

        summary = self.summary

        acceptance_criteria = self.acceptance_criteria

        non_goals = self.non_goals

        rollout_constraints = self.rollout_constraints

        suggested_slices = []
        for suggested_slices_item_data in self.suggested_slices:
            suggested_slices_item = suggested_slices_item_data.to_dict()
            suggested_slices.append(suggested_slices_item)

        method = self.method

        message_id: None | str | Unset
        if isinstance(self.message_id, Unset):
            message_id = UNSET
        else:
            message_id = self.message_id

        suggested_pipeline_id: None | str | Unset
        if isinstance(self.suggested_pipeline_id, Unset):
            suggested_pipeline_id = UNSET
        else:
            suggested_pipeline_id = self.suggested_pipeline_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SessionId": session_id,
                "Summary": summary,
                "AcceptanceCriteria": acceptance_criteria,
                "NonGoals": non_goals,
                "RolloutConstraints": rollout_constraints,
                "SuggestedSlices": suggested_slices,
                "Method": method,
            }
        )
        if message_id is not UNSET:
            field_dict["MessageId"] = message_id
        if suggested_pipeline_id is not UNSET:
            field_dict["SuggestedPipelineId"] = suggested_pipeline_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.objective_suggested_slice import ObjectiveSuggestedSlice  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        session_id = d.pop("SessionId")

        summary = d.pop("Summary")

        acceptance_criteria = cast(list[str], d.pop("AcceptanceCriteria"))

        non_goals = cast(list[str], d.pop("NonGoals"))

        rollout_constraints = cast(list[str], d.pop("RolloutConstraints"))

        suggested_slices = []
        _suggested_slices = d.pop("SuggestedSlices")
        for suggested_slices_item_data in _suggested_slices:
            suggested_slices_item = ObjectiveSuggestedSlice.from_dict(suggested_slices_item_data)

            suggested_slices.append(suggested_slices_item)

        method = d.pop("Method")

        def _parse_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        message_id = _parse_message_id(d.pop("MessageId", UNSET))

        def _parse_suggested_pipeline_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        suggested_pipeline_id = _parse_suggested_pipeline_id(d.pop("SuggestedPipelineId", UNSET))

        objective_refinement_summary_response = cls(
            session_id=session_id,
            summary=summary,
            acceptance_criteria=acceptance_criteria,
            non_goals=non_goals,
            rollout_constraints=rollout_constraints,
            suggested_slices=suggested_slices,
            method=method,
            message_id=message_id,
            suggested_pipeline_id=suggested_pipeline_id,
        )

        objective_refinement_summary_response.additional_properties = d
        return objective_refinement_summary_response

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
