from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ExecutiveTurnSettingsInput")

_WIRE_NAMES = camel_names(
    "HistoryTurns",
    "TurnTimeoutMinutes",
    "NarrateMilestones",
    "NarrationTimeoutSeconds",
    "ReportResultsOnCompletion",
)


@_attrs_define
class ExecutiveTurnSettingsInput:
    """
    Attributes:
        history_turns (int | None | Unset):
        turn_timeout_minutes (int | None | Unset):
        narrate_milestones (bool | None | Unset):
        narration_timeout_seconds (int | None | Unset):
        report_results_on_completion (bool | None | Unset):
    """

    history_turns: int | None | Unset = UNSET
    turn_timeout_minutes: int | None | Unset = UNSET
    narrate_milestones: bool | None | Unset = UNSET
    narration_timeout_seconds: int | None | Unset = UNSET
    report_results_on_completion: bool | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        history_turns: int | None | Unset
        if isinstance(self.history_turns, Unset):
            history_turns = UNSET
        else:
            history_turns = self.history_turns

        turn_timeout_minutes: int | None | Unset
        if isinstance(self.turn_timeout_minutes, Unset):
            turn_timeout_minutes = UNSET
        else:
            turn_timeout_minutes = self.turn_timeout_minutes

        narrate_milestones: bool | None | Unset
        if isinstance(self.narrate_milestones, Unset):
            narrate_milestones = UNSET
        else:
            narrate_milestones = self.narrate_milestones

        narration_timeout_seconds: int | None | Unset
        if isinstance(self.narration_timeout_seconds, Unset):
            narration_timeout_seconds = UNSET
        else:
            narration_timeout_seconds = self.narration_timeout_seconds

        report_results_on_completion: bool | None | Unset
        if isinstance(self.report_results_on_completion, Unset):
            report_results_on_completion = UNSET
        else:
            report_results_on_completion = self.report_results_on_completion

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if history_turns is not UNSET:
            field_dict["HistoryTurns"] = history_turns
        if turn_timeout_minutes is not UNSET:
            field_dict["TurnTimeoutMinutes"] = turn_timeout_minutes
        if narrate_milestones is not UNSET:
            field_dict["NarrateMilestones"] = narrate_milestones
        if narration_timeout_seconds is not UNSET:
            field_dict["NarrationTimeoutSeconds"] = narration_timeout_seconds
        if report_results_on_completion is not UNSET:
            field_dict["ReportResultsOnCompletion"] = report_results_on_completion

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_history_turns(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        history_turns = _parse_history_turns(d.pop("HistoryTurns", UNSET))

        def _parse_turn_timeout_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        turn_timeout_minutes = _parse_turn_timeout_minutes(d.pop("TurnTimeoutMinutes", UNSET))

        def _parse_narrate_milestones(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        narrate_milestones = _parse_narrate_milestones(d.pop("NarrateMilestones", UNSET))

        def _parse_narration_timeout_seconds(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        narration_timeout_seconds = _parse_narration_timeout_seconds(d.pop("NarrationTimeoutSeconds", UNSET))

        def _parse_report_results_on_completion(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        report_results_on_completion = _parse_report_results_on_completion(d.pop("ReportResultsOnCompletion", UNSET))

        executive_turn_settings_input = cls(
            history_turns=history_turns,
            turn_timeout_minutes=turn_timeout_minutes,
            narrate_milestones=narrate_milestones,
            narration_timeout_seconds=narration_timeout_seconds,
            report_results_on_completion=report_results_on_completion,
        )

        executive_turn_settings_input.additional_properties = d
        return executive_turn_settings_input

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
