from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxEvidenceItem")

_WIRE_NAMES = camel_names(
    "Name",
    "SizeBytes",
    "UncompressedBytes",
    "Truncated",
    "ContentType",
    "Excerpt",
    "OriginalBytes",
)


@_attrs_define
class BlackBoxEvidenceItem:
    """
    Attributes:
        name (str):
        size_bytes (int):
        uncompressed_bytes (int):
        truncated (bool):
        content_type (None | str | Unset):
        excerpt (None | str | Unset):
        original_bytes (int | None | Unset):
    """

    name: str
    size_bytes: int
    uncompressed_bytes: int
    truncated: bool
    content_type: None | str | Unset = UNSET
    excerpt: None | str | Unset = UNSET
    original_bytes: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        name = self.name

        size_bytes = self.size_bytes

        uncompressed_bytes = self.uncompressed_bytes

        truncated = self.truncated

        content_type: None | str | Unset
        if isinstance(self.content_type, Unset):
            content_type = UNSET
        else:
            content_type = self.content_type

        excerpt: None | str | Unset
        if isinstance(self.excerpt, Unset):
            excerpt = UNSET
        else:
            excerpt = self.excerpt

        original_bytes: int | None | Unset
        if isinstance(self.original_bytes, Unset):
            original_bytes = UNSET
        else:
            original_bytes = self.original_bytes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Name": name,
                "SizeBytes": size_bytes,
                "UncompressedBytes": uncompressed_bytes,
                "Truncated": truncated,
            }
        )
        if content_type is not UNSET:
            field_dict["ContentType"] = content_type
        if excerpt is not UNSET:
            field_dict["Excerpt"] = excerpt
        if original_bytes is not UNSET:
            field_dict["OriginalBytes"] = original_bytes

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        name = d.pop("Name")

        size_bytes = d.pop("SizeBytes")

        uncompressed_bytes = d.pop("UncompressedBytes")

        truncated = d.pop("Truncated")

        def _parse_content_type(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        content_type = _parse_content_type(d.pop("ContentType", UNSET))

        def _parse_excerpt(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        excerpt = _parse_excerpt(d.pop("Excerpt", UNSET))

        def _parse_original_bytes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        original_bytes = _parse_original_bytes(d.pop("OriginalBytes", UNSET))

        black_box_evidence_item = cls(
            name=name,
            size_bytes=size_bytes,
            uncompressed_bytes=uncompressed_bytes,
            truncated=truncated,
            content_type=content_type,
            excerpt=excerpt,
            original_bytes=original_bytes,
        )

        black_box_evidence_item.additional_properties = d
        return black_box_evidence_item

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
