from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_commit_ref import BlackBoxCommitRef
    from ..models.black_box_conflicting_mission import BlackBoxConflictingMission
    from ..models.black_box_directory_count import BlackBoxDirectoryCount


T = TypeVar("T", bound="BlackBoxConflict")

_WIRE_NAMES = camel_names(
    "IsConflict",
    "ConflictedFiles",
    "ConflictedFileTotal",
    "ConflictedFilesTruncated",
    "ConflictedDirectories",
    "ConflictingMissions",
    "TargetCommitsSinceStart",
    "TargetCommitTotal",
    "ConcurrentMissions",
    "ConflictedParentDirectories",
    "DeepestConflictedDirectory",
    "DeepestConflictedDirectoryFileCount",
)


@_attrs_define
class BlackBoxConflict:
    """
    Attributes:
        is_conflict (bool):
        conflicted_files (list[str]):
        conflicted_file_total (int):
        conflicted_files_truncated (bool):
        conflicted_directories (list[BlackBoxDirectoryCount]):
        conflicting_missions (list[BlackBoxConflictingMission]):
        target_commits_since_start (list[BlackBoxCommitRef]):
        target_commit_total (int):
        concurrent_missions (list[BlackBoxConflictingMission] | None | Unset):
        conflicted_parent_directories (list[BlackBoxDirectoryCount] | None | Unset):
        deepest_conflicted_directory (None | str | Unset):
        deepest_conflicted_directory_file_count (int | None | Unset):
    """

    is_conflict: bool
    conflicted_files: list[str]
    conflicted_file_total: int
    conflicted_files_truncated: bool
    conflicted_directories: list[BlackBoxDirectoryCount]
    conflicting_missions: list[BlackBoxConflictingMission]
    target_commits_since_start: list[BlackBoxCommitRef]
    target_commit_total: int
    concurrent_missions: list[BlackBoxConflictingMission] | None | Unset = UNSET
    conflicted_parent_directories: list[BlackBoxDirectoryCount] | None | Unset = UNSET
    deepest_conflicted_directory: None | str | Unset = UNSET
    deepest_conflicted_directory_file_count: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        is_conflict = self.is_conflict

        conflicted_files = self.conflicted_files

        conflicted_file_total = self.conflicted_file_total

        conflicted_files_truncated = self.conflicted_files_truncated

        conflicted_directories = []
        for conflicted_directories_item_data in self.conflicted_directories:
            conflicted_directories_item = conflicted_directories_item_data.to_dict()
            conflicted_directories.append(conflicted_directories_item)

        conflicting_missions = []
        for conflicting_missions_item_data in self.conflicting_missions:
            conflicting_missions_item = conflicting_missions_item_data.to_dict()
            conflicting_missions.append(conflicting_missions_item)

        target_commits_since_start = []
        for target_commits_since_start_item_data in self.target_commits_since_start:
            target_commits_since_start_item = target_commits_since_start_item_data.to_dict()
            target_commits_since_start.append(target_commits_since_start_item)

        target_commit_total = self.target_commit_total

        concurrent_missions: list[dict[str, Any]] | None | Unset
        if isinstance(self.concurrent_missions, Unset):
            concurrent_missions = UNSET
        elif isinstance(self.concurrent_missions, list):
            concurrent_missions = []
            for concurrent_missions_type_0_item_data in self.concurrent_missions:
                concurrent_missions_type_0_item = concurrent_missions_type_0_item_data.to_dict()
                concurrent_missions.append(concurrent_missions_type_0_item)

        else:
            concurrent_missions = self.concurrent_missions

        conflicted_parent_directories: list[dict[str, Any]] | None | Unset
        if isinstance(self.conflicted_parent_directories, Unset):
            conflicted_parent_directories = UNSET
        elif isinstance(self.conflicted_parent_directories, list):
            conflicted_parent_directories = []
            for conflicted_parent_directories_type_0_item_data in self.conflicted_parent_directories:
                conflicted_parent_directories_type_0_item = conflicted_parent_directories_type_0_item_data.to_dict()
                conflicted_parent_directories.append(conflicted_parent_directories_type_0_item)

        else:
            conflicted_parent_directories = self.conflicted_parent_directories

        deepest_conflicted_directory: None | str | Unset
        if isinstance(self.deepest_conflicted_directory, Unset):
            deepest_conflicted_directory = UNSET
        else:
            deepest_conflicted_directory = self.deepest_conflicted_directory

        deepest_conflicted_directory_file_count: int | None | Unset
        if isinstance(self.deepest_conflicted_directory_file_count, Unset):
            deepest_conflicted_directory_file_count = UNSET
        else:
            deepest_conflicted_directory_file_count = self.deepest_conflicted_directory_file_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "IsConflict": is_conflict,
                "ConflictedFiles": conflicted_files,
                "ConflictedFileTotal": conflicted_file_total,
                "ConflictedFilesTruncated": conflicted_files_truncated,
                "ConflictedDirectories": conflicted_directories,
                "ConflictingMissions": conflicting_missions,
                "TargetCommitsSinceStart": target_commits_since_start,
                "TargetCommitTotal": target_commit_total,
            }
        )
        if concurrent_missions is not UNSET:
            field_dict["ConcurrentMissions"] = concurrent_missions
        if conflicted_parent_directories is not UNSET:
            field_dict["ConflictedParentDirectories"] = conflicted_parent_directories
        if deepest_conflicted_directory is not UNSET:
            field_dict["DeepestConflictedDirectory"] = deepest_conflicted_directory
        if deepest_conflicted_directory_file_count is not UNSET:
            field_dict["DeepestConflictedDirectoryFileCount"] = deepest_conflicted_directory_file_count

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_commit_ref import BlackBoxCommitRef  # noqa: PLC0415
        from ..models.black_box_conflicting_mission import BlackBoxConflictingMission  # noqa: PLC0415
        from ..models.black_box_directory_count import BlackBoxDirectoryCount  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        is_conflict = d.pop("IsConflict")

        conflicted_files = cast(list[str], d.pop("ConflictedFiles"))

        conflicted_file_total = d.pop("ConflictedFileTotal")

        conflicted_files_truncated = d.pop("ConflictedFilesTruncated")

        conflicted_directories = []
        _conflicted_directories = d.pop("ConflictedDirectories")
        for conflicted_directories_item_data in _conflicted_directories:
            conflicted_directories_item = BlackBoxDirectoryCount.from_dict(conflicted_directories_item_data)

            conflicted_directories.append(conflicted_directories_item)

        conflicting_missions = []
        _conflicting_missions = d.pop("ConflictingMissions")
        for conflicting_missions_item_data in _conflicting_missions:
            conflicting_missions_item = BlackBoxConflictingMission.from_dict(conflicting_missions_item_data)

            conflicting_missions.append(conflicting_missions_item)

        target_commits_since_start = []
        _target_commits_since_start = d.pop("TargetCommitsSinceStart")
        for target_commits_since_start_item_data in _target_commits_since_start:
            target_commits_since_start_item = BlackBoxCommitRef.from_dict(target_commits_since_start_item_data)

            target_commits_since_start.append(target_commits_since_start_item)

        target_commit_total = d.pop("TargetCommitTotal")

        def _parse_concurrent_missions(data: object) -> list[BlackBoxConflictingMission] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                concurrent_missions_type_0 = []
                _concurrent_missions_type_0 = data
                for concurrent_missions_type_0_item_data in _concurrent_missions_type_0:
                    concurrent_missions_type_0_item = BlackBoxConflictingMission.from_dict(
                        concurrent_missions_type_0_item_data
                    )

                    concurrent_missions_type_0.append(concurrent_missions_type_0_item)

                return concurrent_missions_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[BlackBoxConflictingMission] | None | Unset, data)

        concurrent_missions = _parse_concurrent_missions(d.pop("ConcurrentMissions", UNSET))

        def _parse_conflicted_parent_directories(data: object) -> list[BlackBoxDirectoryCount] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                conflicted_parent_directories_type_0 = []
                _conflicted_parent_directories_type_0 = data
                for conflicted_parent_directories_type_0_item_data in _conflicted_parent_directories_type_0:
                    conflicted_parent_directories_type_0_item = BlackBoxDirectoryCount.from_dict(
                        conflicted_parent_directories_type_0_item_data
                    )

                    conflicted_parent_directories_type_0.append(conflicted_parent_directories_type_0_item)

                return conflicted_parent_directories_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[BlackBoxDirectoryCount] | None | Unset, data)

        conflicted_parent_directories = _parse_conflicted_parent_directories(
            d.pop("ConflictedParentDirectories", UNSET)
        )

        def _parse_deepest_conflicted_directory(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        deepest_conflicted_directory = _parse_deepest_conflicted_directory(d.pop("DeepestConflictedDirectory", UNSET))

        def _parse_deepest_conflicted_directory_file_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        deepest_conflicted_directory_file_count = _parse_deepest_conflicted_directory_file_count(
            d.pop("DeepestConflictedDirectoryFileCount", UNSET)
        )

        black_box_conflict = cls(
            is_conflict=is_conflict,
            conflicted_files=conflicted_files,
            conflicted_file_total=conflicted_file_total,
            conflicted_files_truncated=conflicted_files_truncated,
            conflicted_directories=conflicted_directories,
            conflicting_missions=conflicting_missions,
            target_commits_since_start=target_commits_since_start,
            target_commit_total=target_commit_total,
            concurrent_missions=concurrent_missions,
            conflicted_parent_directories=conflicted_parent_directories,
            deepest_conflicted_directory=deepest_conflicted_directory,
            deepest_conflicted_directory_file_count=deepest_conflicted_directory_file_count,
        )

        black_box_conflict.additional_properties = d
        return black_box_conflict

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
