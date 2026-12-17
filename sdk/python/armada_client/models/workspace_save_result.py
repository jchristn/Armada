from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="WorkspaceSaveResult")

_WIRE_NAMES = camel_names(
    "Path",
    "ContentHash",
    "SizeBytes",
    "LastWriteUtc",
    "Created",
)


@_attrs_define
class WorkspaceSaveResult:
    """
    Attributes:
        path (str):
        content_hash (str):
        size_bytes (int):
        last_write_utc (datetime.datetime):
        created (bool):
    """

    path: str
    content_hash: str
    size_bytes: int
    last_write_utc: datetime.datetime
    created: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        path = self.path

        content_hash = self.content_hash

        size_bytes = self.size_bytes

        last_write_utc = utc_text(self.last_write_utc)

        created = self.created

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Path": path,
                "ContentHash": content_hash,
                "SizeBytes": size_bytes,
                "LastWriteUtc": last_write_utc,
                "Created": created,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        path = d.pop("Path")

        content_hash = d.pop("ContentHash")

        size_bytes = d.pop("SizeBytes")

        last_write_utc = datetime.datetime.fromisoformat(d.pop("LastWriteUtc"))

        created = d.pop("Created")

        workspace_save_result = cls(
            path=path,
            content_hash=content_hash,
            size_bytes=size_bytes,
            last_write_utc=last_write_utc,
            created=created,
        )

        workspace_save_result.additional_properties = d
        return workspace_save_result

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
