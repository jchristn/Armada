from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="ExecutiveSettings")

_WIRE_NAMES = camel_names(
    "HistoryTurns",
    "TrackerIntervalSeconds",
    "NarrateMilestones",
    "ReportResultsOnCompletion",
    "NarrationTimeoutSeconds",
    "TurnTimeoutMinutes",
    "ResumeSessions",
)


@_attrs_define
class ExecutiveSettings:
    """
    Attributes:
        history_turns (int):
        tracker_interval_seconds (int):
        narrate_milestones (bool):
        report_results_on_completion (bool):
        narration_timeout_seconds (int):
        turn_timeout_minutes (int):
        resume_sessions (bool):
    """

    history_turns: int
    tracker_interval_seconds: int
    narrate_milestones: bool
    report_results_on_completion: bool
    narration_timeout_seconds: int
    turn_timeout_minutes: int
    resume_sessions: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        history_turns = self.history_turns

        tracker_interval_seconds = self.tracker_interval_seconds

        narrate_milestones = self.narrate_milestones

        report_results_on_completion = self.report_results_on_completion

        narration_timeout_seconds = self.narration_timeout_seconds

        turn_timeout_minutes = self.turn_timeout_minutes

        resume_sessions = self.resume_sessions

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "HistoryTurns": history_turns,
                "TrackerIntervalSeconds": tracker_interval_seconds,
                "NarrateMilestones": narrate_milestones,
                "ReportResultsOnCompletion": report_results_on_completion,
                "NarrationTimeoutSeconds": narration_timeout_seconds,
                "TurnTimeoutMinutes": turn_timeout_minutes,
                "ResumeSessions": resume_sessions,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        history_turns = d.pop("HistoryTurns")

        tracker_interval_seconds = d.pop("TrackerIntervalSeconds")

        narrate_milestones = d.pop("NarrateMilestones")

        report_results_on_completion = d.pop("ReportResultsOnCompletion")

        narration_timeout_seconds = d.pop("NarrationTimeoutSeconds")

        turn_timeout_minutes = d.pop("TurnTimeoutMinutes")

        resume_sessions = d.pop("ResumeSessions")

        executive_settings = cls(
            history_turns=history_turns,
            tracker_interval_seconds=tracker_interval_seconds,
            narrate_milestones=narrate_milestones,
            report_results_on_completion=report_results_on_completion,
            narration_timeout_seconds=narration_timeout_seconds,
            turn_timeout_minutes=turn_timeout_minutes,
            resume_sessions=resume_sessions,
        )

        executive_settings.additional_properties = d
        return executive_settings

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
