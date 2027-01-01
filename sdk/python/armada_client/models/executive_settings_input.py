from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.employee_priority_exhaustion_enum import EmployeePriorityExhaustionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput


T = TypeVar("T", bound="ExecutiveSettingsInput")

_WIRE_NAMES = camel_names(
    "HistoryTurns",
    "TrackerIntervalSeconds",
    "NarrateMilestones",
    "ReportResultsOnCompletion",
    "NarrationTimeoutSeconds",
    "TurnTimeoutMinutes",
    "ResumeSessions",
    "CaptainPriorities",
    "PriorityExhaustion",
)


@_attrs_define
class ExecutiveSettingsInput:
    """
    Attributes:
        history_turns (int | Unset):
        tracker_interval_seconds (int | Unset):
        narrate_milestones (bool | Unset):
        report_results_on_completion (bool | Unset):
        narration_timeout_seconds (int | Unset):
        turn_timeout_minutes (int | Unset):
        resume_sessions (bool | Unset):
        captain_priorities (list[EmployeeCaptainPriorityInput] | Unset):
        priority_exhaustion (EmployeePriorityExhaustionEnum | Unset):
    """

    history_turns: int | Unset = UNSET
    tracker_interval_seconds: int | Unset = UNSET
    narrate_milestones: bool | Unset = UNSET
    report_results_on_completion: bool | Unset = UNSET
    narration_timeout_seconds: int | Unset = UNSET
    turn_timeout_minutes: int | Unset = UNSET
    resume_sessions: bool | Unset = UNSET
    captain_priorities: list[EmployeeCaptainPriorityInput] | Unset = UNSET
    priority_exhaustion: EmployeePriorityExhaustionEnum | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        history_turns = self.history_turns

        tracker_interval_seconds = self.tracker_interval_seconds

        narrate_milestones = self.narrate_milestones

        report_results_on_completion = self.report_results_on_completion

        narration_timeout_seconds = self.narration_timeout_seconds

        turn_timeout_minutes = self.turn_timeout_minutes

        resume_sessions = self.resume_sessions

        captain_priorities: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.captain_priorities, Unset):
            captain_priorities = []
            for captain_priorities_item_data in self.captain_priorities:
                captain_priorities_item = captain_priorities_item_data.to_dict()
                captain_priorities.append(captain_priorities_item)

        priority_exhaustion: str | Unset = UNSET
        if not isinstance(self.priority_exhaustion, Unset):
            priority_exhaustion = self.priority_exhaustion.value

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if history_turns is not UNSET:
            field_dict["HistoryTurns"] = history_turns
        if tracker_interval_seconds is not UNSET:
            field_dict["TrackerIntervalSeconds"] = tracker_interval_seconds
        if narrate_milestones is not UNSET:
            field_dict["NarrateMilestones"] = narrate_milestones
        if report_results_on_completion is not UNSET:
            field_dict["ReportResultsOnCompletion"] = report_results_on_completion
        if narration_timeout_seconds is not UNSET:
            field_dict["NarrationTimeoutSeconds"] = narration_timeout_seconds
        if turn_timeout_minutes is not UNSET:
            field_dict["TurnTimeoutMinutes"] = turn_timeout_minutes
        if resume_sessions is not UNSET:
            field_dict["ResumeSessions"] = resume_sessions
        if captain_priorities is not UNSET:
            field_dict["CaptainPriorities"] = captain_priorities
        if priority_exhaustion is not UNSET:
            field_dict["PriorityExhaustion"] = priority_exhaustion

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.employee_captain_priority_input import EmployeeCaptainPriorityInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        history_turns = d.pop("HistoryTurns", UNSET)

        tracker_interval_seconds = d.pop("TrackerIntervalSeconds", UNSET)

        narrate_milestones = d.pop("NarrateMilestones", UNSET)

        report_results_on_completion = d.pop("ReportResultsOnCompletion", UNSET)

        narration_timeout_seconds = d.pop("NarrationTimeoutSeconds", UNSET)

        turn_timeout_minutes = d.pop("TurnTimeoutMinutes", UNSET)

        resume_sessions = d.pop("ResumeSessions", UNSET)

        _captain_priorities = d.pop("CaptainPriorities", UNSET)
        captain_priorities: list[EmployeeCaptainPriorityInput] | Unset = UNSET
        if _captain_priorities is not UNSET:
            captain_priorities = []
            for captain_priorities_item_data in _captain_priorities:
                captain_priorities_item = EmployeeCaptainPriorityInput.from_dict(captain_priorities_item_data)

                captain_priorities.append(captain_priorities_item)

        _priority_exhaustion = d.pop("PriorityExhaustion", UNSET)
        priority_exhaustion: EmployeePriorityExhaustionEnum | Unset
        if isinstance(_priority_exhaustion, Unset):
            priority_exhaustion = UNSET
        else:
            priority_exhaustion = EmployeePriorityExhaustionEnum(_priority_exhaustion)

        executive_settings_input = cls(
            history_turns=history_turns,
            tracker_interval_seconds=tracker_interval_seconds,
            narrate_milestones=narrate_milestones,
            report_results_on_completion=report_results_on_completion,
            narration_timeout_seconds=narration_timeout_seconds,
            turn_timeout_minutes=turn_timeout_minutes,
            resume_sessions=resume_sessions,
            captain_priorities=captain_priorities,
            priority_exhaustion=priority_exhaustion,
        )

        executive_settings_input.additional_properties = d
        return executive_settings_input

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
