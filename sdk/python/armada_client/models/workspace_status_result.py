from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="WorkspaceStatusResult")

_WIRE_NAMES = camel_names(
    "VesselId",
    "HasWorkingDirectory",
    "IsDirty",
    "ActiveMissionCount",
    "Host",
    "RootPath",
    "BranchName",
    "CommitsAhead",
    "CommitsBehind",
    "Error",
    "HarborId",
)


@_attrs_define
class WorkspaceStatusResult:
    """
    Attributes:
        vessel_id (str):
        has_working_directory (bool):
        is_dirty (bool):
        active_mission_count (int):
        host (str):
        root_path (None | str | Unset):
        branch_name (None | str | Unset):
        commits_ahead (int | None | Unset):
        commits_behind (int | None | Unset):
        error (None | str | Unset):
        harbor_id (None | str | Unset):
    """

    vessel_id: str
    has_working_directory: bool
    is_dirty: bool
    active_mission_count: int
    host: str
    root_path: None | str | Unset = UNSET
    branch_name: None | str | Unset = UNSET
    commits_ahead: int | None | Unset = UNSET
    commits_behind: int | None | Unset = UNSET
    error: None | str | Unset = UNSET
    harbor_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        has_working_directory = self.has_working_directory

        is_dirty = self.is_dirty

        active_mission_count = self.active_mission_count

        host = self.host

        root_path: None | str | Unset
        if isinstance(self.root_path, Unset):
            root_path = UNSET
        else:
            root_path = self.root_path

        branch_name: None | str | Unset
        if isinstance(self.branch_name, Unset):
            branch_name = UNSET
        else:
            branch_name = self.branch_name

        commits_ahead: int | None | Unset
        if isinstance(self.commits_ahead, Unset):
            commits_ahead = UNSET
        else:
            commits_ahead = self.commits_ahead

        commits_behind: int | None | Unset
        if isinstance(self.commits_behind, Unset):
            commits_behind = UNSET
        else:
            commits_behind = self.commits_behind

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        harbor_id: None | str | Unset
        if isinstance(self.harbor_id, Unset):
            harbor_id = UNSET
        else:
            harbor_id = self.harbor_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "HasWorkingDirectory": has_working_directory,
                "IsDirty": is_dirty,
                "ActiveMissionCount": active_mission_count,
                "Host": host,
            }
        )
        if root_path is not UNSET:
            field_dict["RootPath"] = root_path
        if branch_name is not UNSET:
            field_dict["BranchName"] = branch_name
        if commits_ahead is not UNSET:
            field_dict["CommitsAhead"] = commits_ahead
        if commits_behind is not UNSET:
            field_dict["CommitsBehind"] = commits_behind
        if error is not UNSET:
            field_dict["Error"] = error
        if harbor_id is not UNSET:
            field_dict["HarborId"] = harbor_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        has_working_directory = d.pop("HasWorkingDirectory")

        is_dirty = d.pop("IsDirty")

        active_mission_count = d.pop("ActiveMissionCount")

        host = d.pop("Host")

        def _parse_root_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        root_path = _parse_root_path(d.pop("RootPath", UNSET))

        def _parse_branch_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        branch_name = _parse_branch_name(d.pop("BranchName", UNSET))

        def _parse_commits_ahead(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_ahead = _parse_commits_ahead(d.pop("CommitsAhead", UNSET))

        def _parse_commits_behind(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        commits_behind = _parse_commits_behind(d.pop("CommitsBehind", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        def _parse_harbor_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        harbor_id = _parse_harbor_id(d.pop("HarborId", UNSET))

        workspace_status_result = cls(
            vessel_id=vessel_id,
            has_working_directory=has_working_directory,
            is_dirty=is_dirty,
            active_mission_count=active_mission_count,
            host=host,
            root_path=root_path,
            branch_name=branch_name,
            commits_ahead=commits_ahead,
            commits_behind=commits_behind,
            error=error,
            harbor_id=harbor_id,
        )

        workspace_status_result.additional_properties = d
        return workspace_status_result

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
