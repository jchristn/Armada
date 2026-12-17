from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="AskSettingsInput")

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
class AskSettingsInput:
    """
    Attributes:
        history_turns (int | Unset):
        proposal_expiry_minutes (int | Unset):
        tracker_interval_seconds (int | Unset):
        narrate_milestones (bool | Unset):
        report_results_on_completion (bool | Unset):
        captain_auto_approve (bool | Unset):
        narration_timeout_seconds (int | Unset):
        turn_timeout_minutes (int | Unset):
    """

    history_turns: int | Unset = UNSET
    proposal_expiry_minutes: int | Unset = UNSET
    tracker_interval_seconds: int | Unset = UNSET
    narrate_milestones: bool | Unset = UNSET
    report_results_on_completion: bool | Unset = UNSET
    captain_auto_approve: bool | Unset = UNSET
    narration_timeout_seconds: int | Unset = UNSET
    turn_timeout_minutes: int | Unset = UNSET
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
        field_dict.update({})
        if history_turns is not UNSET:
            field_dict["HistoryTurns"] = history_turns
        if proposal_expiry_minutes is not UNSET:
            field_dict["ProposalExpiryMinutes"] = proposal_expiry_minutes
        if tracker_interval_seconds is not UNSET:
            field_dict["TrackerIntervalSeconds"] = tracker_interval_seconds
        if narrate_milestones is not UNSET:
            field_dict["NarrateMilestones"] = narrate_milestones
        if report_results_on_completion is not UNSET:
            field_dict["ReportResultsOnCompletion"] = report_results_on_completion
        if captain_auto_approve is not UNSET:
            field_dict["CaptainAutoApprove"] = captain_auto_approve
        if narration_timeout_seconds is not UNSET:
            field_dict["NarrationTimeoutSeconds"] = narration_timeout_seconds
        if turn_timeout_minutes is not UNSET:
            field_dict["TurnTimeoutMinutes"] = turn_timeout_minutes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        history_turns = d.pop("HistoryTurns", UNSET)

        proposal_expiry_minutes = d.pop("ProposalExpiryMinutes", UNSET)

        tracker_interval_seconds = d.pop("TrackerIntervalSeconds", UNSET)

        narrate_milestones = d.pop("NarrateMilestones", UNSET)

        report_results_on_completion = d.pop("ReportResultsOnCompletion", UNSET)

        captain_auto_approve = d.pop("CaptainAutoApprove", UNSET)

        narration_timeout_seconds = d.pop("NarrationTimeoutSeconds", UNSET)

        turn_timeout_minutes = d.pop("TurnTimeoutMinutes", UNSET)

        ask_settings_input = cls(
            history_turns=history_turns,
            proposal_expiry_minutes=proposal_expiry_minutes,
            tracker_interval_seconds=tracker_interval_seconds,
            narrate_milestones=narrate_milestones,
            report_results_on_completion=report_results_on_completion,
            captain_auto_approve=captain_auto_approve,
            narration_timeout_seconds=narration_timeout_seconds,
            turn_timeout_minutes=turn_timeout_minutes,
        )

        ask_settings_input.additional_properties = d
        return ask_settings_input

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
