from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names, utc_text

T = TypeVar("T", bound="WorkspaceFileResponse")

_WIRE_NAMES = camel_names(
    "VesselId",
    "Path",
    "Name",
    "Content",
    "ContentHash",
    "IsEditable",
    "IsBinary",
    "IsLarge",
    "PreviewTruncated",
    "SizeBytes",
    "LastWriteUtc",
    "Language",
)


@_attrs_define
class WorkspaceFileResponse:
    """
    Attributes:
        vessel_id (str):
        path (str):
        name (str):
        content (str):
        content_hash (str):
        is_editable (bool):
        is_binary (bool):
        is_large (bool):
        preview_truncated (bool):
        size_bytes (int):
        last_write_utc (datetime.datetime):
        language (str):
    """

    vessel_id: str
    path: str
    name: str
    content: str
    content_hash: str
    is_editable: bool
    is_binary: bool
    is_large: bool
    preview_truncated: bool
    size_bytes: int
    last_write_utc: datetime.datetime
    language: str
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        vessel_id = self.vessel_id

        path = self.path

        name = self.name

        content = self.content

        content_hash = self.content_hash

        is_editable = self.is_editable

        is_binary = self.is_binary

        is_large = self.is_large

        preview_truncated = self.preview_truncated

        size_bytes = self.size_bytes

        last_write_utc = utc_text(self.last_write_utc)

        language = self.language

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "VesselId": vessel_id,
                "Path": path,
                "Name": name,
                "Content": content,
                "ContentHash": content_hash,
                "IsEditable": is_editable,
                "IsBinary": is_binary,
                "IsLarge": is_large,
                "PreviewTruncated": preview_truncated,
                "SizeBytes": size_bytes,
                "LastWriteUtc": last_write_utc,
                "Language": language,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        vessel_id = d.pop("VesselId")

        path = d.pop("Path")

        name = d.pop("Name")

        content = d.pop("Content")

        content_hash = d.pop("ContentHash")

        is_editable = d.pop("IsEditable")

        is_binary = d.pop("IsBinary")

        is_large = d.pop("IsLarge")

        preview_truncated = d.pop("PreviewTruncated")

        size_bytes = d.pop("SizeBytes")

        last_write_utc = datetime.datetime.fromisoformat(d.pop("LastWriteUtc"))

        language = d.pop("Language")

        workspace_file_response = cls(
            vessel_id=vessel_id,
            path=path,
            name=name,
            content=content,
            content_hash=content_hash,
            is_editable=is_editable,
            is_binary=is_binary,
            is_large=is_large,
            preview_truncated=preview_truncated,
            size_bytes=size_bytes,
            last_write_utc=last_write_utc,
            language=language,
        )

        workspace_file_response.additional_properties = d
        return workspace_file_response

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
