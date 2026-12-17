from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="AskSettings")

_WIRE_NAMES = camel_names(
    "HistoryTurns",
    "ProposalExpiryMinutes",
    "TrackerIntervalSeconds",
    "NarrateMilestones",
    "ReportResultsOnCompletion",
    "CaptainAutoApprove",
    "NarrationTimeoutSeconds",
    "TurnTimeoutMinutes",
)


@_attrs_define
class AskSettings:
    """
    Attributes:
        history_turns (int):
        proposal_expiry_minutes (int):
        tracker_interval_seconds (int):
        narrate_milestones (bool):
        report_results_on_completion (bool):
        captain_auto_approve (bool):
        narration_timeout_seconds (int):
        turn_timeout_minutes (int):
    """

    history_turns: int
    proposal_expiry_minutes: int
    tracker_interval_seconds: int
    narrate_milestones: bool
    report_results_on_completion: bool
    captain_auto_approve: bool
    narration_timeout_seconds: int
    turn_timeout_minutes: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        history_turns = self.history_turns

        proposal_expiry_minutes = self.proposal_expiry_minutes

        tracker_interval_seconds = self.tracker_interval_seconds

        narrate_milestones = self.narrate_milestones

        report_results_on_completion = self.report_results_on_completion

        captain_auto_approve = self.captain_auto_approve

        narration_timeout_seconds = self.narration_timeout_seconds

        turn_timeout_minutes = self.turn_timeout_minutes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "HistoryTurns": history_turns,
                "ProposalExpiryMinutes": proposal_expiry_minutes,
                "TrackerIntervalSeconds": tracker_interval_seconds,
                "NarrateMilestones": narrate_milestones,
                "ReportResultsOnCompletion": report_results_on_completion,
                "CaptainAutoApprove": captain_auto_approve,
                "NarrationTimeoutSeconds": narration_timeout_seconds,
                "TurnTimeoutMinutes": turn_timeout_minutes,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        history_turns = d.pop("HistoryTurns")

        proposal_expiry_minutes = d.pop("ProposalExpiryMinutes")

        tracker_interval_seconds = d.pop("TrackerIntervalSeconds")

        narrate_milestones = d.pop("NarrateMilestones")

        report_results_on_completion = d.pop("ReportResultsOnCompletion")

        captain_auto_approve = d.pop("CaptainAutoApprove")

        narration_timeout_seconds = d.pop("NarrationTimeoutSeconds")

        turn_timeout_minutes = d.pop("TurnTimeoutMinutes")

        ask_settings = cls(
            history_turns=history_turns,
            proposal_expiry_minutes=proposal_expiry_minutes,
            tracker_interval_seconds=tracker_interval_seconds,
            narrate_milestones=narrate_milestones,
            report_results_on_completion=report_results_on_completion,
            captain_auto_approve=captain_auto_approve,
            narration_timeout_seconds=narration_timeout_seconds,
            turn_timeout_minutes=turn_timeout_minutes,
        )

        ask_settings.additional_properties = d
        return ask_settings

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
