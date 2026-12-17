from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxWorkspace")

_WIRE_NAMES = camel_names(
    "DirtyPaths",
    "DirtyPathTotal",
    "DockId",
    "DockState",
    "WorktreePath",
    "WorktreeExists",
    "CheckoutPath",
    "BranchName",
    "BranchTip",
    "MissionCommit",
    "StartCommit",
    "StartCommitSource",
    "TargetBranch",
    "TargetTipAtStart",
    "TargetTipAtFailure",
    "CommitsBehindTarget",
    "CommitsAheadOfStart",
    "CheckoutDirty",
    "HarborLinkState",
    "HarborLastSeenUtc",
    "BranchExists",
    "CommitsAheadOfTarget",
    "InspectedHost",
    "InspectionNote",
    "TargetMovementNote",
)


@_attrs_define
class BlackBoxWorkspace:
    """
    Attributes:
        dirty_paths (list[str]):
        dirty_path_total (int):
        dock_id (None | str | Unset):
        dock_state (None | str | Unset):
        worktree_path (None | str | Unset):
        worktree_exists (bool | None | Unset):
        checkout_path (None | str | Unset):
        branch_name (None | str | Unset):
        branch_tip (None | str | Unset):
        mission_commit (None | str | Unset):
        start_commit (None | str | Unset):
        start_commit_source (None | str | Unset):
        target_branch (None | str | Unset):
        target_tip_at_start (None | str | Unset):
        target_tip_at_failure (None | str | Unset):
        commits_behind_target (int | None | Unset):
        commits_ahead_of_start (int | None | Unset):
        checkout_dirty (bool | None | Unset):
        harbor_link_state (None | str | Unset):
        harbor_last_seen_utc (datetime.datetime | None | Unset):
        branch_exists (bool | None | Unset):
        commits_ahead_of_target (int | None | Unset):
        inspected_host (None | str | Unset):
        inspection_note (None | str | Unset):
        target_movement_note (None | str | Unset):
    """

    dirty_paths: list[str]
    dirty_path_total: int
    dock_id: None | str | Unset = UNSET
    dock_state: None | str | Unset = UNSET
    worktree_path: None | str | Unset = UNSET
    worktree_exists: bool | None | Unset = UNSET
    checkout_path: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    branch_tip: None | str | Unset = UNSET
    mission_commit: None | str | Unset = UNSET
    start_commit: None | str | Unset = UNSET
    start_commit_source: None | str | Unset = UNSET
    target_branch: None | str | Unset = UNSET
    target_tip_at_start: None | str | Unset = UNSET
    target_tip_at_failure: None | str | Unset = UNSET
    commits_behind_target: int | None | Unset = UNSET
    commits_ahead_of_start: int | None | Unset = UNSET
    checkout_dirty: bool | None | Unset = UNSET
    harbor_link_state: None | str | Unset = UNSET
    harbor_last_seen_utc: datetime.datetime | None | Unset = UNSET
    branch_exists: bool | None | Unset = UNSET
    commits_ahead_of_target: int | None | Unset = UNSET
    inspected_host: None | str | Unset = UNSET
    inspection_note: None | str | Unset = UNSET
    target_movement_note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        dirty_paths = self.dirty_paths

        dirty_path_total = self.dirty_path_total

        dock_id: None | str | Unset
        if isinstance(self.dock_id, Unset):
            dock_id = UNSET
        else:
            dock_id = self.dock_id

        dock_state: None | str | Unset
        if isinstance(self.dock_state, Unset):
            dock_state = UNSET
        else:
            dock_state = self.dock_state

        worktree_path: None | str | Unset
        if isinstance(self.worktree_path, Unset):
            worktree_path = UNSET
        else:
            worktree_path = self.worktree_path

        worktree_exists: bool | None | Unset
        if isinstance(self.worktree_exists, Unset):
            worktree_exists = UNSET
        else:
            worktree_exists = self.worktree_exists

        checkout_path: None | str | Unset
        if isinstance(self.checkout_path, Unset):
            checkout_path = UNSET
        else:
            checkout_path = self.checkout_path

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        branch_tip: None | str | Unset
        if isinstance(self.branch_tip, Unset):
            branch_tip = UNSET
        else:
            branch_tip = self.branch_tip

        mission_commit: None | str | Unset
        if isinstance(self.mission_commit, Unset):
            mission_commit = UNSET
        else:
            mission_commit = self.mission_commit

        start_commit: None | str | Unset
        if isinstance(self.start_commit, Unset):
            start_commit = UNSET
        else:
            start_commit = self.start_commit

        start_commit_source: None | str | Unset
        if isinstance(self.start_commit_source, Unset):
            start_commit_source = UNSET
        else:
            start_commit_source = self.start_commit_source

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

        commits_behind_target: int | None | Unset
        if isinstance(self.commits_behind_target, Unset):
            commits_behind_target = UNSET
        else:
            commits_behind_target = self.commits_behind_target

        commits_ahead_of_start: int | None | Unset
        if isinstance(self.commits_ahead_of_start, Unset):
            commits_ahead_of_start = UNSET
        else:
            commits_ahead_of_start = self.commits_ahead_of_start

        checkout_dirty: bool | None | Unset
        if isinstance(self.checkout_dirty, Unset):
            checkout_dirty = UNSET
        else:
            checkout_dirty = self.checkout_dirty

        harbor_link_state: None | str | Unset
        if isinstance(self.harbor_link_state, Unset):
            harbor_link_state = UNSET
        else:
            harbor_link_state = self.harbor_link_state

        harbor_last_seen_utc: None | str | Unset
        if isinstance(self.harbor_last_seen_utc, Unset):
            harbor_last_seen_utc = UNSET
        elif isinstance(self.harbor_last_seen_utc, datetime.datetime):
            harbor_last_seen_utc = utc_text(self.harbor_last_seen_utc)
        else:
            harbor_last_seen_utc = self.harbor_last_seen_utc

        branch_exists: bool | None | Unset
        if isinstance(self.branch_exists, Unset):
            branch_exists = UNSET
        else:
            branch_exists = self.branch_exists

        commits_ahead_of_target: int | None | Unset
        if isinstance(self.commits_ahead_of_target, Unset):
            commits_ahead_of_target = UNSET
        else:
            commits_ahead_of_target = self.commits_ahead_of_target

        inspected_host: None | str | Unset
        if isinstance(self.inspected_host, Unset):
            inspected_host = UNSET
        else:
            inspected_host = self.inspected_host

        inspection_note: None | str | Unset
        if isinstance(self.inspection_note, Unset):
            inspection_note = UNSET
        else:
            inspection_note = self.inspection_note

        target_movement_note: None | str | Unset
        if isinstance(self.target_movement_note, Unset):
            target_movement_note = UNSET
        else:
            target_movement_note = self.target_movement_note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "DirtyPaths": dirty_paths,
                "DirtyPathTotal": dirty_path_total,
            }
        )
        if dock_id is not UNSET:
            field_dict["DockId"] = dock_id
        if dock_state is not UNSET:
            field_dict["DockState"] = dock_state
        if worktree_path is not UNSET:
            field_dict["WorktreePath"] = worktree_path
        if worktree_exists is not UNSET:
            field_dict["WorktreeExists"] = worktree_exists
        if checkout_path is not UNSET:
            field_dict["CheckoutPath"] = checkout_path
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if branch_tip is not UNSET:
            field_dict["BranchTip"] = branch_tip
        if mission_commit is not UNSET:
            field_dict["MissionCommit"] = mission_commit
        if start_commit is not UNSET:
            field_dict["StartCommit"] = start_commit
        if start_commit_source is not UNSET:
            field_dict["StartCommitSource"] = start_commit_source
        if target_branch is not UNSET:
            field_dict["TargetBranch"] = target_branch
        if target_tip_at_start is not UNSET:
            field_dict["TargetTipAtStart"] = target_tip_at_start
        if target_tip_at_failure is not UNSET:
            field_dict["TargetTipAtFailure"] = target_tip_at_failure
        if commits_behind_target is not UNSET:
            field_dict["CommitsBehindTarget"] = commits_behind_target
        if commits_ahead_of_start is not UNSET:
            field_dict["CommitsAheadOfStart"] = commits_ahead_of_start
        if checkout_dirty is not UNSET:
            field_dict["CheckoutDirty"] = checkout_dirty
        if harbor_link_state is not UNSET:
            field_dict["HarborLinkState"] = harbor_link_state
        if harbor_last_seen_utc is not UNSET:
            field_dict["HarborLastSeenUtc"] = harbor_last_seen_utc
        if branch_exists is not UNSET:
            field_dict["BranchExists"] = branch_exists
        if commits_ahead_of_target is not UNSET:
            field_dict["CommitsAheadOfTarget"] = commits_ahead_of_target
        if inspected_host is not UNSET:
            field_dict["InspectedHost"] = inspected_host
        if inspection_note is not UNSET:
            field_dict["InspectionNote"] = inspection_note
        if target_movement_note is not UNSET:
            field_dict["TargetMovementNote"] = target_movement_note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        dirty_paths = cast(list[str], d.pop("DirtyPaths"))

        dirty_path_total = d.pop("DirtyPathTotal")

        def _parse_dock_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_id = _parse_dock_id(d.pop("DockId", UNSET))

        def _parse_dock_state(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dock_state = _parse_dock_state(d.pop("DockState", UNSET))

        def _parse_worktree_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        worktree_path = _parse_worktree_path(d.pop("WorktreePath", UNSET))

        def _parse_worktree_exists(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        worktree_exists = _parse_worktree_exists(d.pop("WorktreeExists", UNSET))

        def _parse_checkout_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        checkout_path = _parse_checkout_path(d.pop("CheckoutPath", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_branch_tip(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_tip = _parse_branch_tip(d.pop("BranchTip", UNSET))

        def _parse_mission_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        mission_commit = _parse_mission_commit(d.pop("MissionCommit", UNSET))

        def _parse_start_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        start_commit = _parse_start_commit(d.pop("StartCommit", UNSET))

        def _parse_start_commit_source(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        start_commit_source = _parse_start_commit_source(d.pop("StartCommitSource", UNSET))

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

        def _parse_commits_behind_target(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_behind_target = _parse_commits_behind_target(d.pop("CommitsBehindTarget", UNSET))

        def _parse_commits_ahead_of_start(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_ahead_of_start = _parse_commits_ahead_of_start(d.pop("CommitsAheadOfStart", UNSET))

        def _parse_checkout_dirty(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        checkout_dirty = _parse_checkout_dirty(d.pop("CheckoutDirty", UNSET))

        def _parse_harbor_link_state(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_link_state = _parse_harbor_link_state(d.pop("HarborLinkState", UNSET))

        def _parse_harbor_last_seen_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                harbor_last_seen_utc_type_0 = datetime.datetime.fromisoformat(data)

                return harbor_last_seen_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        harbor_last_seen_utc = _parse_harbor_last_seen_utc(d.pop("HarborLastSeenUtc", UNSET))

        def _parse_branch_exists(data: object) -> bool | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(bool | None | Unset, data)

        branch_exists = _parse_branch_exists(d.pop("BranchExists", UNSET))

        def _parse_commits_ahead_of_target(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_ahead_of_target = _parse_commits_ahead_of_target(d.pop("CommitsAheadOfTarget", UNSET))

        def _parse_inspected_host(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inspected_host = _parse_inspected_host(d.pop("InspectedHost", UNSET))

        def _parse_inspection_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        inspection_note = _parse_inspection_note(d.pop("InspectionNote", UNSET))

        def _parse_target_movement_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        target_movement_note = _parse_target_movement_note(d.pop("TargetMovementNote", UNSET))

        black_box_workspace = cls(
            dirty_paths=dirty_paths,
            dirty_path_total=dirty_path_total,
            dock_id=dock_id,
            dock_state=dock_state,
            worktree_path=worktree_path,
            worktree_exists=worktree_exists,
            checkout_path=checkout_path,
            branch_name=branch_name,
            branch_tip=branch_tip,
            mission_commit=mission_commit,
            start_commit=start_commit,
            start_commit_source=start_commit_source,
            target_branch=target_branch,
            target_tip_at_start=target_tip_at_start,
            target_tip_at_failure=target_tip_at_failure,
            commits_behind_target=commits_behind_target,
            commits_ahead_of_start=commits_ahead_of_start,
            checkout_dirty=checkout_dirty,
            harbor_link_state=harbor_link_state,
            harbor_last_seen_utc=harbor_last_seen_utc,
            branch_exists=branch_exists,
            commits_ahead_of_target=commits_ahead_of_target,
            inspected_host=inspected_host,
            inspection_note=inspection_note,
            target_movement_note=target_movement_note,
        )

        black_box_workspace.additional_properties = d
        return black_box_workspace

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
