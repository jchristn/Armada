from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

T = TypeVar("T", bound="ReleaseArtifact")

_WIRE_NAMES = camel_names(
    "SourceType",
    "Path",
    "SizeBytes",
    "SourceId",
    "LastWriteUtc",
)


@_attrs_define
class ReleaseArtifact:
    """
    Attributes:
        source_type (str):
        path (str):
        size_bytes (int):
        source_id (None | str | Unset):
        last_write_utc (datetime.datetime | None | Unset):
    """

    source_type: str
    path: str
    size_bytes: int
    source_id: None | str | Unset = UNSET
    last_write_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        source_type = self.source_type

        path = self.path

        size_bytes = self.size_bytes

        source_id: None | str | Unset
        if isinstance(self.source_id, Unset):
            source_id = UNSET
        else:
            source_id = self.source_id

        last_write_utc: None | str | Unset
        if isinstance(self.last_write_utc, Unset):
            last_write_utc = UNSET
        elif isinstance(self.last_write_utc, datetime.datetime):
            last_write_utc = utc_text(self.last_write_utc)
        else:
            last_write_utc = self.last_write_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "SourceType": source_type,
                "Path": path,
                "SizeBytes": size_bytes,
            }
        )
        if source_id is not UNSET:
            field_dict["SourceId"] = source_id
        if last_write_utc is not UNSET:
            field_dict["LastWriteUtc"] = last_write_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        source_type = d.pop("SourceType")

        path = d.pop("Path")

        size_bytes = d.pop("SizeBytes")

        def _parse_source_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_id = _parse_source_id(d.pop("SourceId", UNSET))

        def _parse_last_write_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                last_write_utc_type_0 = datetime.datetime.fromisoformat(data)

                return last_write_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        last_write_utc = _parse_last_write_utc(d.pop("LastWriteUtc", UNSET))

        release_artifact = cls(
            source_type=source_type,
            path=path,
            size_bytes=size_bytes,
            source_id=source_id,
            last_write_utc=last_write_utc,
        )

        release_artifact.additional_properties = d
        return release_artifact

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
