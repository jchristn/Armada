from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="WorkspaceTreeEntry")

_WIRE_NAMES = camel_names(
    "Name",
    "RelativePath",
    "IsDirectory",
    "IsEditable",
    "LastWriteUtc",
    "SizeBytes",
)


@_attrs_define
class WorkspaceTreeEntry:
    """
    Attributes:
        name (str):
        relative_path (str):
        is_directory (bool):
        is_editable (bool):
        last_write_utc (datetime.datetime):
        size_bytes (int | None | Unset):
    """

    name: str
    relative_path: str
    is_directory: bool
    is_editable: bool
    last_write_utc: datetime.datetime
    size_bytes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        relative_path = self.relative_path

        is_directory = self.is_directory

        is_editable = self.is_editable

        last_write_utc = utc_text(self.last_write_utc)

        size_bytes: int | None | Unset
        if isinstance(self.size_bytes, Unset):
            size_bytes = UNSET
        else:
            size_bytes = self.size_bytes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "RelativePath": relative_path,
                "IsDirectory": is_directory,
                "IsEditable": is_editable,
                "LastWriteUtc": last_write_utc,
            }
        )
        if size_bytes is not UNSET:
            field_dict["SizeBytes"] = size_bytes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        relative_path = d.pop("RelativePath")

        is_directory = d.pop("IsDirectory")

        is_editable = d.pop("IsEditable")

        last_write_utc = datetime.datetime.fromisoformat(d.pop("LastWriteUtc"))

        def _parse_size_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        size_bytes = _parse_size_bytes(d.pop("SizeBytes", UNSET))

        workspace_tree_entry = cls(
            name=name,
            relative_path=relative_path,
            is_directory=is_directory,
            is_editable=is_editable,
            last_write_utc=last_write_utc,
            size_bytes=size_bytes,
        )

        workspace_tree_entry.additional_properties = d
        return workspace_tree_entry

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
