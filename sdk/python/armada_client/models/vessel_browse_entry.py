from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

T = TypeVar("T", bound="VesselBrowseEntry")

_WIRE_NAMES = camel_names(
    "Name",
    "Path",
    "IsGitRepository",
    "IsWorktree",
    "HasSubdirectories",
)


@_attrs_define
class VesselBrowseEntry:
    """
    Attributes:
        name (str):
        path (str):
        is_git_repository (bool):
        is_worktree (bool):
        has_subdirectories (bool):
    """

    name: str
    path: str
    is_git_repository: bool
    is_worktree: bool
    has_subdirectories: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        path = self.path

        is_git_repository = self.is_git_repository

        is_worktree = self.is_worktree

        has_subdirectories = self.has_subdirectories

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "Path": path,
                "IsGitRepository": is_git_repository,
                "IsWorktree": is_worktree,
                "HasSubdirectories": has_subdirectories,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        path = d.pop("Path")

        is_git_repository = d.pop("IsGitRepository")

        is_worktree = d.pop("IsWorktree")

        has_subdirectories = d.pop("HasSubdirectories")

        vessel_browse_entry = cls(
            name=name,
            path=path,
            is_git_repository=is_git_repository,
            is_worktree=is_worktree,
            has_subdirectories=has_subdirectories,
        )

        vessel_browse_entry.additional_properties = d
        return vessel_browse_entry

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
