from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="BlackBoxObjectSummary")

_WIRE_NAMES = camel_names(
    "Name",
    "ContentType",
    "ContentEncoding",
    "SizeBytes",
    "UncompressedBytes",
    "IsMissing",
    "CreatedUtc",
    "Sha256",
)


@_attrs_define
class BlackBoxObjectSummary:
    """
    Attributes:
        name (str):
        content_type (str):
        content_encoding (str):
        size_bytes (int):
        uncompressed_bytes (int):
        is_missing (bool):
        created_utc (datetime.datetime):
        sha_256 (None | str | Unset):
    """

    name: str
    content_type: str
    content_encoding: str
    size_bytes: int
    uncompressed_bytes: int
    is_missing: bool
    created_utc: datetime.datetime
    sha_256: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        content_type = self.content_type

        content_encoding = self.content_encoding

        size_bytes = self.size_bytes

        uncompressed_bytes = self.uncompressed_bytes

        is_missing = self.is_missing

        created_utc = utc_text(self.created_utc)

        sha_256: None | str | Unset
        if isinstance(self.sha_256, Unset):
            sha_256 = UNSET
        else:
            sha_256 = self.sha_256

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "ContentType": content_type,
                "ContentEncoding": content_encoding,
                "SizeBytes": size_bytes,
                "UncompressedBytes": uncompressed_bytes,
                "IsMissing": is_missing,
                "CreatedUtc": created_utc,
            }
        )
        if sha_256 is not UNSET:
            field_dict["Sha256"] = sha_256

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        content_type = d.pop("ContentType")

        content_encoding = d.pop("ContentEncoding")

        size_bytes = d.pop("SizeBytes")

        uncompressed_bytes = d.pop("UncompressedBytes")

        is_missing = d.pop("IsMissing")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_sha_256(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        sha_256 = _parse_sha_256(d.pop("Sha256", UNSET))

        black_box_object_summary = cls(
            name=name,
            content_type=content_type,
            content_encoding=content_encoding,
            size_bytes=size_bytes,
            uncompressed_bytes=uncompressed_bytes,
            is_missing=is_missing,
            created_utc=created_utc,
            sha_256=sha_256,
        )

        black_box_object_summary.additional_properties = d
        return black_box_object_summary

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
