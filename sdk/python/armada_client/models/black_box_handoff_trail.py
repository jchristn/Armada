from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_auto_recovery import BlackBoxAutoRecovery
    from ..models.black_box_handoff_step import BlackBoxHandoffStep


T = TypeVar("T", bound="BlackBoxHandoffTrail")

_WIRE_NAMES = camel_names(
    "Steps",
    "StepTotal",
    "Truncated",
    "AutoRecoveries",
    "DockTransitions",
    "LandingAttempts",
    "DockStateAtFailure",
    "TargetBranch",
    "TargetTipAtStart",
    "TargetTipAtFailure",
    "TargetMoved",
    "TargetCommitsDuringRun",
    "Note",
)


@_attrs_define
class BlackBoxHandoffTrail:
    """
    Attributes:
        steps (list[BlackBoxHandoffStep]):
        step_total (int):
        truncated (bool):
        auto_recoveries (list[BlackBoxAutoRecovery]):
        dock_transitions (list[BlackBoxHandoffStep]):
        landing_attempts (int):
        dock_state_at_failure (None | str | Unset):
        target_branch (None | str | Unset):
        target_tip_at_start (None | str | Unset):
        target_tip_at_failure (None | str | Unset):
        target_moved (bool | None | Unset):
        target_commits_during_run (int | None | Unset):
        note (None | str | Unset):
    """

    steps: list[BlackBoxHandoffStep]
    step_total: int
    truncated: bool
    auto_recoveries: list[BlackBoxAutoRecovery]
    dock_transitions: list[BlackBoxHandoffStep]
    landing_attempts: int
    dock_state_at_failure: None | str | Unset = UNSET
    target_branch: None | str | Unset = UNSET
    target_tip_at_start: None | str | Unset = UNSET
    target_tip_at_failure: None | str | Unset = UNSET
    target_moved: bool | None | Unset = UNSET
    target_commits_during_run: int | None | Unset = UNSET
    note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        steps = []
        for steps_item_data in self.steps:
            steps_item = steps_item_data.to_dict()
            steps.append(steps_item)

        step_total = self.step_total

        truncated = self.truncated

        auto_recoveries = []
        for auto_recoveries_item_data in self.auto_recoveries:
            auto_recoveries_item = auto_recoveries_item_data.to_dict()
            auto_recoveries.append(auto_recoveries_item)

        dock_transitions = []
        for dock_transitions_item_data in self.dock_transitions:
            dock_transitions_item = dock_transitions_item_data.to_dict()
            dock_transitions.append(dock_transitions_item)

        landing_attempts = self.landing_attempts

        dock_state_at_failure: None | str | Unset
        if isinstance(self.dock_state_at_failure, Unset):
            dock_state_at_failure = UNSET
        else:
            dock_state_at_failure = self.dock_state_at_failure

        target_branch: None | str | Unset
        if isinstance(self.target_branch, Unset):
            target_branch = UNSET
        else:
            target_branch = self.target_branch

        target_tip_at_start: None | str | Unset
        if isinstance(self.target_tip_at_start, Unset):
            target_tip_at_start = UNSET
        else:
            target_tip_at_start = self.target_tip_at_start

        target_tip_at_failure: None | str | Unset
        if isinstance(self.target_tip_at_failure, Unset):
            target_tip_at_failure = UNSET
        else:
            target_tip_at_failure = self.target_tip_at_failure

        target_moved: bool | None | Unset
        if isinstance(self.target_moved, Unset):
            target_moved = UNSET
        else:
            target_moved = self.target_moved

        target_commits_during_run: int | None | Unset
        if isinstance(self.target_commits_during_run, Unset):
            target_commits_during_run = UNSET
        else:
            target_commits_during_run = self.target_commits_during_run

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Steps": steps,
                "StepTotal": step_total,
                "Truncated": truncated,
                "AutoRecoveries": auto_recoveries,
                "DockTransitions": dock_transitions,
                "LandingAttempts": landing_attempts,
            }
        )
        if dock_state_at_failure is not UNSET:
            field_dict["DockStateAtFailure"] = dock_state_at_failure
        if target_branch is not UNSET:
            field_dict["TargetBranch"] = target_branch
        if target_tip_at_start is not UNSET:
            field_dict["TargetTipAtStart"] = target_tip_at_start
        if target_tip_at_failure is not UNSET:
            field_dict["TargetTipAtFailure"] = target_tip_at_failure
        if target_moved is not UNSET:
            field_dict["TargetMoved"] = target_moved
        if target_commits_during_run is not UNSET:
            field_dict["TargetCommitsDuringRun"] = target_commits_during_run
        if note is not UNSET:
            field_dict["Note"] = note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_auto_recovery import BlackBoxAutoRecovery  # noqa: PLC0415
        from ..models.black_box_handoff_step import BlackBoxHandoffStep  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        steps = []
        _steps = d.pop("Steps")
        for steps_item_data in _steps:
            steps_item = BlackBoxHandoffStep.from_dict(steps_item_data)

            steps.append(steps_item)

        step_total = d.pop("StepTotal")

        truncated = d.pop("Truncated")

        auto_recoveries = []
        _auto_recoveries = d.pop("AutoRecoveries")
        for auto_recoveries_item_data in _auto_recoveries:
            auto_recoveries_item = BlackBoxAutoRecovery.from_dict(auto_recoveries_item_data)

            auto_recoveries.append(auto_recoveries_item)

        dock_transitions = []
        _dock_transitions = d.pop("DockTransitions")
        for dock_transitions_item_data in _dock_transitions:
            dock_transitions_item = BlackBoxHandoffStep.from_dict(dock_transitions_item_data)

            dock_transitions.append(dock_transitions_item)

        landing_attempts = d.pop("LandingAttempts")

        def _parse_dock_state_at_failure(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_state_at_failure = _parse_dock_state_at_failure(d.pop("DockStateAtFailure", UNSET))

        def _parse_target_branch(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_branch = _parse_target_branch(d.pop("TargetBranch", UNSET))

        def _parse_target_tip_at_start(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_tip_at_start = _parse_target_tip_at_start(d.pop("TargetTipAtStart", UNSET))

        def _parse_target_tip_at_failure(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_tip_at_failure = _parse_target_tip_at_failure(d.pop("TargetTipAtFailure", UNSET))

        def _parse_target_moved(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        target_moved = _parse_target_moved(d.pop("TargetMoved", UNSET))

        def _parse_target_commits_during_run(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        target_commits_during_run = _parse_target_commits_during_run(d.pop("TargetCommitsDuringRun", UNSET))

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        black_box_handoff_trail = cls(
            steps=steps,
            step_total=step_total,
            truncated=truncated,
            auto_recoveries=auto_recoveries,
            dock_transitions=dock_transitions,
            landing_attempts=landing_attempts,
            dock_state_at_failure=dock_state_at_failure,
            target_branch=target_branch,
            target_tip_at_start=target_tip_at_start,
            target_tip_at_failure=target_tip_at_failure,
            target_moved=target_moved,
            target_commits_during_run=target_commits_during_run,
            note=note,
        )

        black_box_handoff_trail.additional_properties = d
        return black_box_handoff_trail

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
