from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.workspace_change_entry import WorkspaceChangeEntry


T = TypeVar("T", bound="WorkspaceChangesResult")

_WIRE_NAMES = camel_names(
    "BranchName",
    "IsDirty",
    "CommitsAhead",
    "CommitsBehind",
    "Changes",
    "TotalRecords",
    "Error",
    "MaxResults",
    "Skip",
    "ContinuationToken",
)


@_attrs_define
class WorkspaceChangesResult:
    """
    Attributes:
        branch_name (str):
        is_dirty (bool):
        commits_ahead (int):
        commits_behind (int):
        changes (list[WorkspaceChangeEntry]):
        total_records (int):
        error (None | str | Unset):
        max_results (int | None | Unset):
        skip (int | None | Unset):
        continuation_token (None | str | Unset):
    """

    branch_name: str
    is_dirty: bool
    commits_ahead: int
    commits_behind: int
    changes: list[WorkspaceChangeEntry]
    total_records: int
    error: None | str | Unset = UNSET
    max_results: int | None | Unset = UNSET
    skip: int | None | Unset = UNSET
    continuation_token: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        branch_name = self.branch_name

        is_dirty = self.is_dirty

        commits_ahead = self.commits_ahead

        commits_behind = self.commits_behind

        changes = []
        for changes_item_data in self.changes:
            changes_item = changes_item_data.to_dict()
            changes.append(changes_item)

        total_records = self.total_records

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        max_results: int | None | Unset
        if isinstance(self.max_results, Unset):
            max_results = UNSET
        else:
            max_results = self.max_results

        skip: int | None | Unset
        if isinstance(self.skip, Unset):
            skip = UNSET
        else:
            skip = self.skip

        continuation_token: None | str | Unset
        if isinstance(self.continuation_token, Unset):
            continuation_token = UNSET
        else:
            continuation_token = self.continuation_token

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "BranchName": branch_name,
                "IsDirty": is_dirty,
                "CommitsAhead": commits_ahead,
                "CommitsBehind": commits_behind,
                "Changes": changes,
                "TotalRecords": total_records,
            }
        )
        if error is not UNSET:
            field_dict["Error"] = error
        if max_results is not UNSET:
            field_dict["MaxResults"] = max_results
        if skip is not UNSET:
            field_dict["Skip"] = skip
        if continuation_token is not UNSET:
            field_dict["ContinuationToken"] = continuation_token

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.workspace_change_entry import WorkspaceChangeEntry  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        branch_name = d.pop("BranchName")

        is_dirty = d.pop("IsDirty")

        commits_ahead = d.pop("CommitsAhead")

        commits_behind = d.pop("CommitsBehind")

        changes = []
        _changes = d.pop("Changes")
        for changes_item_data in _changes:
            changes_item = WorkspaceChangeEntry.from_dict(changes_item_data)

            changes.append(changes_item)

        total_records = d.pop("TotalRecords")

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        def _parse_max_results(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_results = _parse_max_results(d.pop("MaxResults", UNSET))

        def _parse_skip(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        skip = _parse_skip(d.pop("Skip", UNSET))

        def _parse_continuation_token(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        continuation_token = _parse_continuation_token(d.pop("ContinuationToken", UNSET))

        workspace_changes_result = cls(
            branch_name=branch_name,
            is_dirty=is_dirty,
            commits_ahead=commits_ahead,
            commits_behind=commits_behind,
            changes=changes,
            total_records=total_records,
            error=error,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        )

        workspace_changes_result.additional_properties = d
        return workspace_changes_result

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
