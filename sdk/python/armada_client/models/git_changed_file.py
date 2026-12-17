from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.git_change_kind_enum import GitChangeKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="GitChangedFile")

_WIRE_NAMES = camel_names(
    "Kind",
    "Path",
    "IsBinary",
    "OldPath",
    "AddedLines",
    "DeletedLines",
)


@_attrs_define
class GitChangedFile:
    """
    Attributes:
        kind (GitChangeKindEnum):
        path (str):
        is_binary (bool):
        old_path (None | str | Unset):
        added_lines (int | None | Unset):
        deleted_lines (int | None | Unset):
    """

    kind: GitChangeKindEnum
    path: str
    is_binary: bool
    old_path: None | str | Unset = UNSET
    added_lines: int | None | Unset = UNSET
    deleted_lines: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        path = self.path

        is_binary = self.is_binary

        old_path: None | str | Unset
        if isinstance(self.old_path, Unset):
            old_path = UNSET
        else:
            old_path = self.old_path

        added_lines: int | None | Unset
        if isinstance(self.added_lines, Unset):
            added_lines = UNSET
        else:
            added_lines = self.added_lines

        deleted_lines: int | None | Unset
        if isinstance(self.deleted_lines, Unset):
            deleted_lines = UNSET
        else:
            deleted_lines = self.deleted_lines

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "Path": path,
                "IsBinary": is_binary,
            }
        )
        if old_path is not UNSET:
            field_dict["OldPath"] = old_path
        if added_lines is not UNSET:
            field_dict["AddedLines"] = added_lines
        if deleted_lines is not UNSET:
            field_dict["DeletedLines"] = deleted_lines

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = GitChangeKindEnum(d.pop("Kind"))

        path = d.pop("Path")

        is_binary = d.pop("IsBinary")

        def _parse_old_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        old_path = _parse_old_path(d.pop("OldPath", UNSET))

        def _parse_added_lines(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        added_lines = _parse_added_lines(d.pop("AddedLines", UNSET))

        def _parse_deleted_lines(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        deleted_lines = _parse_deleted_lines(d.pop("DeletedLines", UNSET))

        git_changed_file = cls(
            kind=kind,
            path=path,
            is_binary=is_binary,
            old_path=old_path,
            added_lines=added_lines,
            deleted_lines=deleted_lines,
        )

        git_changed_file.additional_properties = d
        return git_changed_file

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
